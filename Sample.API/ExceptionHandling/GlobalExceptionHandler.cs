using Microsoft.AspNetCore.Diagnostics;
using Sample.Application.Exceptions;
using Sample.Domain.Exceptions;

namespace Sample.API.ExceptionHandling
{
    /// <summary>
    /// Point UNIQUE de traduction Exception → réponse HTTP au format ProblemDetails (RFC 9457).
    /// Les contrôleurs n'ont donc aucun try/catch.
    ///
    /// Règles appliquées :
    ///   - on classe l'erreur : faute du client (4xx) ou du serveur (5xx) ;
    ///   - 4xx : on explique (message écrit par nous) ; 5xx : on se tait (risque de fuite SQL, stack trace...) ;
    ///   - on journalise tout, mais pas au même niveau ;
    ///   - le traceId ajouté par ProblemDetails relie la réponse à la ligne de log.
    /// </summary>
    public sealed class GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken cancellationToken)
        {
            // ① Le client a fermé la connexion : personne ne lira la réponse, on ne répond pas.
            //    (Une annulation qui ne vient PAS du client, ex. un timeout interne, est une vraie erreur → 500.)
            if (exception is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
            {
                logger.LogInformation("Requête annulée par le client : {Method} {Path}", http.Request.Method, http.Request.Path);
                return true;
            }

            // ② Classer : à qui la faute ?
            var (status, title) = Classify(exception);

            // ③ Journaliser selon la gravité.
            //    Depuis .NET 10, le middleware ne journalise plus une exception traitée par un handler : c'est à nous de le faire.
            if (status >= 500)
                logger.LogError(exception, "Erreur serveur sur {Method} {Path}", http.Request.Method, http.Request.Path);
            else
                logger.LogWarning("Erreur client {Status} : {Message}", status, exception.Message);

            // ④ Répondre en ProblemDetails.
            //    Si des octets sont déjà partis vers le client, on ne peut plus changer le code HTTP :
            //    on rend la main au framework (false).
            if (http.Response.HasStarted)
                return false;

            http.Response.StatusCode = status;
            if (status == StatusCodes.Status503ServiceUnavailable)
                http.Response.Headers.RetryAfter = "5";

            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = http,
                Exception = exception,
                ProblemDetails =
                {
                    Status = status,
                    Title = title,
                    Detail = status < 500 ? exception.Message : null // 5xx : jamais le message interne
                }
            });
        }

        /// <summary>
        /// Toute la politique d'erreurs du projet tient dans ce tableau.
        /// Pour gérer un nouveau cas, on ajoute une ligne ici, nulle part ailleurs.
        /// </summary>
        internal static (int Status, string Title) Classify(Exception exception) => exception switch
        {
            DomainException               => (StatusCodes.Status400BadRequest, "Requête invalide"),
            ConflictException             => (StatusCodes.Status409Conflict, "Conflit"),
            DataStoreUnavailableException => (StatusCodes.Status503ServiceUnavailable, "Service indisponible"),
            _                             => (StatusCodes.Status500InternalServerError, "Erreur interne")
        };
    }
}

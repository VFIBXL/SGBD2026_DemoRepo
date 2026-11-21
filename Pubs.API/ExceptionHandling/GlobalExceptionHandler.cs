using Microsoft.AspNetCore.Diagnostics;
using Pubs.Application.Exceptions;
using Pubs.Domain.Exceptions;

namespace Pubs.API.ExceptionHandling;

/// <summary>
/// Point UNIQUE de traduction Exception → réponse HTTP au format ProblemDetails (RFC 9457).
/// Conséquence : les contrôleurs n'ont AUCUN try/catch.
///
///   - 4xx (faute du client) : on explique avec notre propre message ;
///   - 5xx (faute du serveur) : on ne dévoile rien (pas de message SQL, pas de stack trace) ;
///   - on journalise tout, mais pas au même niveau ;
///   - le traceId ajouté automatiquement relie la réponse à la ligne de log.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken cancellationToken)
    {
        // Le client a fermé la connexion : personne ne lira la réponse.
        if (exception is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Requête annulée par le client : {Method} {Path}", http.Request.Method, http.Request.Path);
            return true;
        }

        var (status, title) = Classify(exception);

        // Depuis .NET 10, le middleware ne journalise plus une exception gérée par un handler : on le fait ici.
        if (status >= 500)
            logger.LogError(exception, "Erreur serveur sur {Method} {Path}", http.Request.Method, http.Request.Path);
        else
            logger.LogWarning("Erreur client {Status} : {Message}", status, exception.Message);

        if (http.Response.HasStarted)
            return false; // trop tard pour changer le code HTTP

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
                Detail = status < 500 ? exception.Message : null
            }
        });
    }

    /// <summary>
    /// TOUTE la politique d'erreurs de l'API tient dans ce tableau.
    /// Nouveau cas = une ligne ici, nulle part ailleurs.
    /// </summary>
    internal static (int Status, string Title) Classify(Exception exception) => exception switch
    {
        DomainException               => (StatusCodes.Status400BadRequest,         "Requête invalide"),
        NotFoundException             => (StatusCodes.Status404NotFound,           "Ressource introuvable"),
        ConflictException             => (StatusCodes.Status409Conflict,           "Conflit"),
        DataStoreUnavailableException => (StatusCodes.Status503ServiceUnavailable, "Service indisponible"),
        _                             => (StatusCodes.Status500InternalServerError, "Erreur interne")
    };
}

using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Sample.API.ExceptionHandling;
using Sample.Application.Exceptions;
using Sample.Domain.Exceptions;

namespace Sample.API.Tests
{
    /// <summary>
    /// Tests UNITAIRES du handler : on l'appelle directement avec un HttpContext construit à la main.
    /// Permet de tester les cas difficiles à provoquer via HTTP (client parti, réponse déjà commencée)
    /// et de vérifier les niveaux de log.
    /// </summary>
    public class GlobalExceptionHandlerTests
    {
        private readonly Mock<ILogger<GlobalExceptionHandler>> _logger = new();
        private readonly GlobalExceptionHandler _handler;

        public GlobalExceptionHandlerTests()
        {
            // Le vrai IProblemDetailsService, tel qu'enregistré par AddProblemDetails() dans Program.cs
            // (AddOptions : dans l'API, le host l'enregistre déjà ; ici on part d'un conteneur vide)
            var problemDetailsService = new ServiceCollection()
                .AddOptions()
                .AddProblemDetails()
                .BuildServiceProvider()
                .GetRequiredService<IProblemDetailsService>();

            _handler = new GlobalExceptionHandler(problemDetailsService, _logger.Object);
        }

        // ---------- ② Classify : la politique d'erreurs ----------

        public static TheoryData<Exception, int, string> ClassificationCases => new()
        {
            { new ProductNameRequiredException(),                 400, "Requête invalide" },
            { new ConflictException("doublon"),                   409, "Conflit" },
            { new DataStoreUnavailableException("panne"),         503, "Service indisponible" },
            { new PersistenceException("autre erreur SQL"),       500, "Erreur interne" },
            { new InvalidOperationException("bug"),               500, "Erreur interne" },
            { new OperationCanceledException(),                   500, "Erreur interne" },
        };

        [Theory]
        [MemberData(nameof(ClassificationCases))]
        public void Classify_MapsExceptionToStatusAndTitle(Exception exception, int expectedStatus, string expectedTitle)
        {
            var (status, title) = GlobalExceptionHandler.Classify(exception);

            Assert.Equal(expectedStatus, status);
            Assert.Equal(expectedTitle, title);
        }

        // ---------- ① Annulation ----------

        [Fact]
        public async Task ClientCancelled_DoesNotWriteResponseAndLogsInformation()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var http = CreateHttpContext();
            http.RequestAborted = cts.Token; // le client a fermé la connexion

            bool handled = await _handler.TryHandleAsync(http, new OperationCanceledException(), CancellationToken.None);

            Assert.True(handled);
            Assert.Equal(0, http.Response.Body.Length);          // aucune réponse écrite
            Assert.Equal(StatusCodes.Status200OK, http.Response.StatusCode); // code non modifié
            VerifyLogged(LogLevel.Information);
        }

        [Fact]
        public async Task CancellationNotFromClient_IsAServerError()
        {
            // Ex. : un timeout interne. Le client attend toujours sa réponse → 500.
            var http = CreateHttpContext();

            await _handler.TryHandleAsync(http, new OperationCanceledException(), CancellationToken.None);

            Assert.Equal(StatusCodes.Status500InternalServerError, http.Response.StatusCode);
        }

        // ---------- ③ Journalisation ----------

        [Fact]
        public async Task ServerError_IsLoggedAsErrorWithException()
        {
            var exception = new InvalidOperationException("bug");

            await _handler.TryHandleAsync(CreateHttpContext(), exception, CancellationToken.None);

            VerifyLogged(LogLevel.Error, exception); // avec l'exception → stack trace dans les logs
        }

        [Fact]
        public async Task ClientError_IsLoggedAsWarning()
        {
            await _handler.TryHandleAsync(CreateHttpContext(), new ProductNameRequiredException(), CancellationToken.None);

            VerifyLogged(LogLevel.Warning);
        }

        // ---------- ④ Réponse ----------

        [Fact]
        public async Task ClientError_WritesProblemDetailsWithDetail()
        {
            var http = CreateHttpContext();

            bool handled = await _handler.TryHandleAsync(http, new ConflictException("Un produit existe déjà."), CancellationToken.None);

            Assert.True(handled);
            Assert.Equal(StatusCodes.Status409Conflict, http.Response.StatusCode);
            var body = await ReadBody(http);
            Assert.Equal("Conflit", body.GetProperty("title").GetString());
            Assert.Equal("Un produit existe déjà.", body.GetProperty("detail").GetString());
        }

        [Fact]
        public async Task ServerError_WritesProblemDetailsWithoutDetail()
        {
            var http = CreateHttpContext();

            await _handler.TryHandleAsync(http, new InvalidOperationException("SELECT * FROM table_secrete"), CancellationToken.None);

            var body = await ReadBody(http);
            Assert.Equal(500, body.GetProperty("status").GetInt32());
            Assert.False(body.TryGetProperty("detail", out _)); // le message interne n'est pas exposé
        }

        [Fact]
        public async Task Unavailable_AddsRetryAfterHeader()
        {
            var http = CreateHttpContext();

            await _handler.TryHandleAsync(http, new DataStoreUnavailableException("panne"), CancellationToken.None);

            Assert.Equal("5", http.Response.Headers.RetryAfter.ToString());
        }

        [Fact]
        public async Task ResponseAlreadyStarted_ReturnsFalseAndLeavesItToTheFramework()
        {
            var http = CreateHttpContext();
            http.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());

            bool handled = await _handler.TryHandleAsync(http, new ConflictException("x"), CancellationToken.None);

            Assert.False(handled);
            Assert.Equal(0, http.Response.Body.Length);
        }

        // ---------- Outils ----------

        private static DefaultHttpContext CreateHttpContext()
        {
            var http = new DefaultHttpContext();
            http.Request.Method = "GET";
            http.Request.Path = "/api/Products";
            http.Response.Body = new MemoryStream();
            return http;
        }

        private static async Task<JsonElement> ReadBody(HttpContext http)
        {
            http.Response.Body.Position = 0;
            return await JsonSerializer.DeserializeAsync<JsonElement>(http.Response.Body);
        }

        /// <summary>
        /// LogError/LogWarning sont des méthodes d'extension : Moq ne peut pas les vérifier directement.
        /// On vérifie donc l'appel à la méthode réelle de l'interface : ILogger.Log(...).
        /// </summary>
        private void VerifyLogged(LogLevel level, Exception? exception = null)
        {
            if (exception is null)
                _logger.Verify(l => l.Log(
                        level,
                        It.IsAny<EventId>(),
                        It.IsAny<It.IsAnyType>(),
                        It.IsAny<Exception?>(),
                        It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                    Times.Once);
            else
                _logger.Verify(l => l.Log(
                        level,
                        It.IsAny<EventId>(),
                        It.IsAny<It.IsAnyType>(),
                        exception, // la même instance : la stack trace part bien dans les logs
                        It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                    Times.Once);
        }

        /// <summary>Simule une réponse dont les en-têtes sont déjà partis vers le client.</summary>
        private sealed class StartedResponseFeature : HttpResponseFeature
        {
            public override bool HasStarted => true;
        }
    }
}

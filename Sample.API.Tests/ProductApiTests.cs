using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Sample.Application;
using Sample.Application.Exceptions;
using Sample.Domain;

namespace Sample.API.Tests
{
    /// <summary>
    /// Tests d'INTÉGRATION HTTP : WebApplicationFactory démarre l'API complète en mémoire
    /// (Program.cs, routing, sérialisation JSON, GlobalExceptionHandler) sans port réseau.
    /// Seul IProductRepository est remplacé par un mock Moq : pas de base de données.
    /// </summary>
    public class ProductApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly Mock<IProductRepository> _repo = new();
        private readonly HttpClient _client;

        public ProductApiTests(WebApplicationFactory<Program> factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services =>
                {
                    // Remplace l'enregistrement de Program.cs (AdoNetProductRepository) par le mock
                    services.AddScoped(_ => _repo.Object);
                }))
                .CreateClient();
        }

        // ---------- Cas nominaux ----------

        [Fact]
        public async Task Get_All_Returns200WithJson()
        {
            _repo.Setup(r => r.GetAllProductsAsync(It.IsAny<CancellationToken>()))
                 .ReturnsAsync([new Product(1, "A", 1m), new Product(2, "B", 2.5m)]);

            var response = await _client.GetAsync("/api/Products");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var dtos = await response.Content.ReadFromJsonAsync<List<ProductDto>>();
            Assert.Equal([new ProductDto(1, "A", 1m), new ProductDto(2, "B", 2.5m)], dtos);
        }

        [Fact]
        public async Task Get_ById_Unknown_Returns404()
        {
            _repo.Setup(r => r.GetProductByIdAsync(42, It.IsAny<CancellationToken>()))
                 .ReturnsAsync((Product?)null);

            var response = await _client.GetAsync("/api/Products/42");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task Get_ById_NonNumericId_Returns400()
        {
            // La route "{id}" n'a pas de contrainte : "abc" l'atteint, mais la conversion vers int échoue.
            // [ApiController] renvoie alors automatiquement un 400, sans appeler l'action ni le repository.
            // (Avec "{id:int}", ce serait un 404.)
            var response = await _client.GetAsync("/api/Products/abc");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            _repo.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Post_Valid_Returns201WithLocationHeader()
        {
            _repo.Setup(r => r.AddProductAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(12);

            var response = await _client.PostAsJsonAsync("/api/Products", new CreateProductDto("Souris", 19.90m));

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.EndsWith("/api/Products/12", response.Headers.Location!.ToString());
        }

        [Fact]
        public async Task Delete_Existing_Returns200()
        {
            _repo.Setup(r => r.DeleteProductAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var response = await _client.DeleteAsync("/api/Products/3");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Put_Unknown_Returns404()
        {
            _repo.Setup(r => r.UpdateProductAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(false);

            var response = await _client.PutAsJsonAsync("/api/Products/42", new UpdateProductDto(42, "X", 1m));

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        // ---------- Gestion d'erreurs : GlobalExceptionHandler → ProblemDetails ----------

        [Fact]
        public async Task Post_EmptyName_Returns400ProblemDetails()
        {
            var response = await _client.PostAsJsonAsync("/api/Products", new CreateProductDto("", 1m));

            var problem = await AssertProblemDetails(response, HttpStatusCode.BadRequest, "Requête invalide");
            Assert.Equal("Product name is required.", problem.Detail);
            _repo.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Post_Duplicate_Returns409ProblemDetails()
        {
            _repo.Setup(r => r.AddProductAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
                 .ThrowsAsync(new ConflictException("Un produit avec ces valeurs existe déjà."));

            var response = await _client.PostAsJsonAsync("/api/Products", new CreateProductDto("Souris", 1m));

            var problem = await AssertProblemDetails(response, HttpStatusCode.Conflict, "Conflit");
            Assert.Equal("Un produit avec ces valeurs existe déjà.", problem.Detail);
        }

        [Fact]
        public async Task DatabaseUnavailable_Returns503WithRetryAfterAndNoDetail()
        {
            _repo.Setup(r => r.GetAllProductsAsync(It.IsAny<CancellationToken>()))
                 .ThrowsAsync(new DataStoreUnavailableException("Serveur SQL injoignable"));

            var response = await _client.GetAsync("/api/Products");

            var problem = await AssertProblemDetails(response, HttpStatusCode.ServiceUnavailable, "Service indisponible");
            Assert.Null(problem.Detail); // le message interne n'est pas exposé
            Assert.True(response.Headers.Contains("Retry-After"));
        }

        [Fact]
        public async Task UnexpectedException_Returns500WithoutLeakingMessage()
        {
            _repo.Setup(r => r.GetAllProductsAsync(It.IsAny<CancellationToken>()))
                 .ThrowsAsync(new InvalidOperationException("SELECT * FROM table_secrete"));

            var response = await _client.GetAsync("/api/Products");

            var problem = await AssertProblemDetails(response, HttpStatusCode.InternalServerError, "Erreur interne");
            Assert.Null(problem.Detail);
            Assert.DoesNotContain("table_secrete", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task InternalCancellation_Returns500()
        {
            // Annulation qui ne vient pas du client (ex. timeout interne) : le client attend une réponse.
            // Ce n'est pas un 499 : c'est une erreur serveur.
            _repo.Setup(r => r.GetAllProductsAsync(It.IsAny<CancellationToken>()))
                 .ThrowsAsync(new OperationCanceledException());

            var response = await _client.GetAsync("/api/Products");

            await AssertProblemDetails(response, HttpStatusCode.InternalServerError, "Erreur interne");
        }

        private static async Task<ProblemDetails> AssertProblemDetails(HttpResponseMessage response, HttpStatusCode expectedStatus, string expectedTitle)
        {
            Assert.Equal(expectedStatus, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.NotNull(problem);
            Assert.Equal((int)expectedStatus, problem.Status);
            Assert.Equal(expectedTitle, problem.Title);
            return problem;
        }
    }
}

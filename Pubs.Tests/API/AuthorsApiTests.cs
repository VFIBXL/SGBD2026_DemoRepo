using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Pubs.Application.Authors;
using Pubs.Application.Exceptions;
using Pubs.Domain.Entities;

namespace Pubs.Tests.API;

/// <summary>
/// Tests HTTP de bout en bout, EN MÉMOIRE : WebApplicationFactory démarre la vraie API
/// (Program.cs, routing, JSON, use cases, GlobalExceptionHandler) sans port réseau.
/// Seul IAuthorRepository est remplacé par un mock : pas de base de données.
/// </summary>
public class AuthorsApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Url = "/api/authors";
    private readonly Mock<IAuthorRepository> _repo = new();
    private readonly HttpClient _client;

    public AuthorsApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services => services.AddScoped(_ => _repo.Object)))
            .CreateClient();
    }

    private static async Task<ProblemDetails> ReadProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadFromJsonAsync<ProblemDetails>())!;
    }

    // ---------- GET /api/authors ----------

    [Fact]
    public async Task GetAll_returns_200_with_authors()
    {
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([TestData.Green(), TestData.White()]);

        var response = await _client.GetAsync(Url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var authors = await response.Content.ReadFromJsonAsync<List<AuthorDto>>();
        Assert.Equal([TestData.GreenId, TestData.WhiteId], authors!.Select(a => a.Id));
    }

    // ---------- GET /api/authors/{id} ----------

    [Fact]
    public async Task GetById_returns_200_with_titles()
    {
        var green = TestData.Green();
        green.AddTitle(TestData.BusyExecutive());
        green.AddTitle(TestData.ComputerStress());
        _repo.Setup(r => r.GetByIdWithTitlesAsync(TestData.GreenId, It.IsAny<CancellationToken>())).ReturnsAsync(green);

        var response = await _client.GetAsync($"{Url}/{TestData.GreenId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<AuthorDetailsDto>();
        Assert.Equal("Marjorie Green", dto!.FullName);
        Assert.Equal(["BU1032", "BU2075"], dto.Titles.Select(t => t.Id));
    }

    [Fact]
    public async Task GetById_json_uses_camelCase_and_iso_dates()
    {
        var green = TestData.Green();
        green.AddTitle(TestData.BusyExecutive());
        _repo.Setup(r => r.GetByIdWithTitlesAsync(TestData.GreenId, It.IsAny<CancellationToken>())).ReturnsAsync(green);

        var json = await _client.GetStringAsync($"{Url}/{TestData.GreenId}");

        Assert.Contains("\"fullName\":\"Marjorie Green\"", json);
        Assert.Contains("\"publishedOn\":\"1991-06-12\"", json);
    }

    [Fact]
    public async Task GetById_unknown_returns_404_problem_details()
    {
        _repo.Setup(r => r.GetByIdWithTitlesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Author?)null);

        var response = await _client.GetAsync($"{Url}/{TestData.UnknownId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await ReadProblemAsync(response);
        Assert.Equal(404, problem.Status);
        Assert.Equal("Ressource introuvable", problem.Title);
        Assert.Equal($"Author '{TestData.UnknownId}' introuvable.", problem.Detail);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
    }

    // ---------- POST /api/authors ----------

    [Fact]
    public async Task Post_valid_returns_201_with_location()
    {
        _repo.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var response = await _client.PostAsJsonAsync(Url, TestData.ValidRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/api/Authors/111-22-3333", response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);
        var dto = await response.Content.ReadFromJsonAsync<AuthorDto>();
        Assert.Equal("Jane Doe", dto!.FullName);
        _repo.Verify(r => r.AddAsync(It.IsAny<Author>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Post_invalid_id_returns_400_problem_details()
    {
        var response = await _client.PostAsJsonAsync(Url, TestData.ValidRequest(id: "abc"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadProblemAsync(response);
        Assert.Equal("Requête invalide", problem.Title);
        Assert.Contains("au_id", problem.Detail);
    }

    [Fact]
    public async Task Post_without_last_name_returns_400_with_specific_message()
    {
        var request = TestData.ValidRequest() with { LastName = "" };

        var response = await _client.PostAsJsonAsync(Url, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Le nom de l'auteur est obligatoire.", (await ReadProblemAsync(response)).Detail);
        _repo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Post_duplicate_returns_409()
    {
        _repo.Setup(r => r.ExistsAsync(TestData.WhiteId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var response = await _client.PostAsJsonAsync(Url, TestData.ValidRequest(TestData.WhiteId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Conflit", (await ReadProblemAsync(response)).Title);
    }

    [Fact]
    public async Task Post_without_body_returns_400()
    {
        // Validation automatique de [ApiController] : avant même d'atteindre le use case
        var response = await _client.PostAsync(Url, JsonContent.Create<object?>(null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- DELETE /api/authors/{id} ----------

    [Fact]
    public async Task Delete_existing_returns_204()
    {
        _repo.Setup(r => r.DeleteAsync(TestData.WhiteId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var response = await _client.DeleteAsync($"{Url}/{TestData.WhiteId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Delete_unknown_returns_404()
    {
        _repo.Setup(r => r.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var response = await _client.DeleteAsync($"{Url}/{TestData.UnknownId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_author_with_titles_returns_409()
    {
        _repo.Setup(r => r.DeleteAsync(TestData.GreenId, It.IsAny<CancellationToken>()))
             .ThrowsAsync(new ConflictException("L'opération viole une contrainte d'intégrité."));

        var response = await _client.DeleteAsync($"{Url}/{TestData.GreenId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ---------- Erreurs serveur ----------

    [Fact]
    public async Task Database_unavailable_returns_503_with_retry_after()
    {
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ThrowsAsync(new DataStoreUnavailableException("La base de données est indisponible."));

        var response = await _client.GetAsync(Url);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("5", response.Headers.RetryAfter?.ToString());
        Assert.Null((await ReadProblemAsync(response)).Detail); // 5xx : on ne dévoile rien
    }

    [Fact]
    public async Task Unexpected_exception_returns_500_without_leaking_the_message()
    {
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ThrowsAsync(new InvalidOperationException("Invalid column name 'secret_column'"));

        var response = await _client.GetAsync(Url);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret_column", body);
        Assert.Equal("Erreur interne", (await ReadProblemAsync(response)).Title);
    }

    [Fact]
    public async Task Unknown_route_returns_404_problem_details()
    {
        var response = await _client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await ReadProblemAsync(response);
    }
}

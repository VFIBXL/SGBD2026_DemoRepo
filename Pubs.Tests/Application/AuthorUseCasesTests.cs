using Moq;
using Pubs.Application.Authors;
using Pubs.Application.Exceptions;
using Pubs.Domain.Entities;
using Pubs.Domain.Exceptions;

namespace Pubs.Tests.Application;

/// <summary>
/// Les use cases se testent SANS base de données : le repository est remplacé par un mock.
/// C'est le bénéfice direct de la Clean Architecture (dépendance vers une interface).
/// </summary>
public class AuthorUseCasesTests
{
    private readonly Mock<IAuthorRepository> _repo = new();

    // ---------- GetAllAuthorsUseCase ----------

    [Fact]
    public async Task GetAll_returns_every_author_as_dto()
    {
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync([TestData.Green(), TestData.White()]);

        var dtos = await new GetAllAuthorsUseCase(_repo.Object).ExecuteAsync();

        Assert.Equal(["Marjorie Green", "Johnson White"], dtos.Select(d => d.FullName));
    }

    [Fact]
    public async Task GetAll_with_no_author_returns_empty_list()
    {
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        Assert.Empty(await new GetAllAuthorsUseCase(_repo.Object).ExecuteAsync());
    }

    // ---------- GetAuthorByIdUseCase ----------

    [Fact]
    public async Task GetById_existing_author_returns_details_with_titles()
    {
        var green = TestData.Green();
        green.AddTitle(TestData.BusyExecutive());
        green.AddTitle(TestData.ComputerStress());
        _repo.Setup(r => r.GetByIdWithTitlesAsync(TestData.GreenId, It.IsAny<CancellationToken>())).ReturnsAsync(green);

        var dto = await new GetAuthorByIdUseCase(_repo.Object).ExecuteAsync(TestData.GreenId);

        Assert.Equal("Marjorie Green", dto.FullName);
        Assert.Equal(["The Busy Executive's Database Guide", "You Can Combat Computer Stress!"],
                     dto.Titles.Select(t => t.Title));
    }

    [Fact]
    public async Task GetById_author_without_titles_returns_empty_list()
    {
        _repo.Setup(r => r.GetByIdWithTitlesAsync(TestData.WhiteId, It.IsAny<CancellationToken>())).ReturnsAsync(TestData.White());

        var dto = await new GetAuthorByIdUseCase(_repo.Object).ExecuteAsync(TestData.WhiteId);

        Assert.Empty(dto.Titles);
    }

    [Fact]
    public async Task GetById_unknown_author_throws_NotFound()
    {
        _repo.Setup(r => r.GetByIdWithTitlesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Author?)null);

        var ex = await Assert.ThrowsAsync<NotFoundException>(
            () => new GetAuthorByIdUseCase(_repo.Object).ExecuteAsync(TestData.UnknownId));

        Assert.Equal($"Author '{TestData.UnknownId}' introuvable.", ex.Message);
    }

    [Fact]
    public async Task GetById_passes_the_cancellation_token_to_the_repository()
    {
        using var cts = new CancellationTokenSource();
        _repo.Setup(r => r.GetByIdWithTitlesAsync(TestData.WhiteId, cts.Token)).ReturnsAsync(TestData.White());

        await new GetAuthorByIdUseCase(_repo.Object).ExecuteAsync(TestData.WhiteId, cts.Token);

        _repo.Verify(r => r.GetByIdWithTitlesAsync(TestData.WhiteId, cts.Token), Times.Once);
    }

    // ---------- CreateAuthorUseCase ----------

    [Fact]
    public async Task Create_valid_author_is_persisted_and_returned()
    {
        _repo.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var dto = await new CreateAuthorUseCase(_repo.Object).ExecuteAsync(TestData.ValidRequest());

        Assert.Equal("111-22-3333", dto.Id);
        Assert.Equal("Jane Doe", dto.FullName);
        Assert.Equal("UNKNOWN", dto.Phone); // valeur par défaut, comme le DEFAULT de pubs
        _repo.Verify(r => r.AddAsync(It.Is<Author>(a => a.Id == "111-22-3333" && a.LastName == "Doe"),
                                     It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_with_bad_id_throws_DomainException_and_never_hits_repository()
    {
        await Assert.ThrowsAsync<DomainException>(
            () => new CreateAuthorUseCase(_repo.Object).ExecuteAsync(TestData.ValidRequest(id: "abc")));

        _repo.VerifyNoOtherCalls(); // la règle métier est vérifiée AVANT d'aller en base
    }

    [Fact]
    public async Task Create_duplicate_throws_Conflict_and_does_not_insert()
    {
        _repo.Setup(r => r.ExistsAsync(TestData.WhiteId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(
            () => new CreateAuthorUseCase(_repo.Object).ExecuteAsync(TestData.ValidRequest(TestData.WhiteId)));

        _repo.Verify(r => r.AddAsync(It.IsAny<Author>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_lets_infrastructure_exceptions_bubble_up()
    {
        // Ex. deux POST simultanés : ExistsAsync dit "non", mais la PK refuse l'INSERT.
        _repo.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _repo.Setup(r => r.AddAsync(It.IsAny<Author>(), It.IsAny<CancellationToken>()))
             .ThrowsAsync(new ConflictException("Cette ressource existe déjà."));

        await Assert.ThrowsAsync<ConflictException>(
            () => new CreateAuthorUseCase(_repo.Object).ExecuteAsync(TestData.ValidRequest()));
    }

    // ---------- DeleteAuthorUseCase ----------

    [Fact]
    public async Task Delete_existing_author_succeeds()
    {
        _repo.Setup(r => r.DeleteAsync(TestData.WhiteId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await new DeleteAuthorUseCase(_repo.Object).ExecuteAsync(TestData.WhiteId);

        _repo.Verify(r => r.DeleteAsync(TestData.WhiteId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Delete_unknown_author_throws_NotFound()
    {
        _repo.Setup(r => r.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(
            () => new DeleteAuthorUseCase(_repo.Object).ExecuteAsync(TestData.UnknownId));
    }
}

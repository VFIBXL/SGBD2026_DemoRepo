using Microsoft.Data.SqlClient;
using Pubs.Application.Exceptions;
using Pubs.Domain.Entities;
using Pubs.Infrastructure.Authors;
using Pubs.Infrastructure.Persistence;

namespace Pubs.Tests.Infrastructure;

/// <summary>
/// Tests d'INTÉGRATION du repository Dapper sur un vrai SQL Server (conteneur Docker).
/// On vérifie le SQL, le mapping Dapper ET la traduction des erreurs SQL en exceptions applicatives.
/// </summary>
[Collection("PubsSqlServer")]
public sealed class DapperAuthorRepositoryTests(SqlServerFixture sql) : IAsyncLifetime
{
    private PubsTestDatabase _db = null!;
    private DapperAuthorRepository _repo = null!;

    public async Task InitializeAsync()
    {
        _db = await sql.CreateDatabaseAsync();
        _repo = new DapperAuthorRepository(new SqlConnectionFactory(_db.ConnectionString));
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    // ---------- GetAllAsync ----------

    [Fact]
    public async Task GetAll_returns_authors_sorted_by_last_name()
    {
        var authors = await _repo.GetAllAsync();

        Assert.Equal(["Bennet", "Carson", "Dull", "Green", "O'Leary", "Smith", "Straight", "White"],
                     authors.Select(a => a.LastName));
    }

    [Fact]
    public async Task GetAll_maps_every_column()
    {
        var white = (await _repo.GetAllAsync()).Single(a => a.Id == "172-32-1176");

        Assert.Equal("White", white.LastName);
        Assert.Equal("Johnson", white.FirstName);
        Assert.Equal("408 496-7223", white.Phone);
        Assert.Equal("10932 Bigge Rd.", white.Address);
        Assert.Equal("Menlo Park", white.City);
        Assert.Equal("CA", white.State);
        Assert.Equal("94025", white.Zip);
        Assert.True(white.Contract);
    }

    // ---------- GetByIdWithTitlesAsync (multi-mapping) ----------

    [Fact]
    public async Task GetByIdWithTitles_returns_author_with_all_titles()
    {
        var green = await _repo.GetByIdWithTitlesAsync("213-46-8915");

        Assert.NotNull(green);
        Assert.Equal("Marjorie", green.FirstName);
        Assert.Equal(["BU1032", "BU2075"], green.Titles.Select(t => t.Id)); // triés par pubdate

        var busy = green.Titles[0];
        Assert.Equal("The Busy Executive's Database Guide", busy.Name);
        Assert.Equal("business", busy.Type); // char(12) → RTRIM
        Assert.Equal(19.99m, busy.Price);
        Assert.Equal(new DateTime(1991, 6, 12), busy.PublishedOn);
    }

    [Fact]
    public async Task GetByIdWithTitles_author_without_titles_returns_empty_list()
    {
        // LEFT JOIN : l'auteur est renvoyé même sans livre
        var white = await _repo.GetByIdWithTitlesAsync("172-32-1176");

        Assert.NotNull(white);
        Assert.Empty(white.Titles);
    }

    [Fact]
    public async Task GetByIdWithTitles_unknown_author_returns_null()
    {
        Assert.Null(await _repo.GetByIdWithTitlesAsync("999-99-9999"));
    }

    [Fact]
    public async Task GetByIdWithTitles_title_with_null_price_is_mapped()
    {
        await _db.ExecuteSqlAsync("""
            INSERT INTO dbo.titles (title_id, title, type, price, pubdate) VALUES ('PC9999', 'Net Etiquette', 'popular_comp', NULL, '1994-01-01');
            INSERT INTO dbo.titleauthor (au_id, title_id) VALUES ('172-32-1176', 'PC9999');
            """);

        var white = await _repo.GetByIdWithTitlesAsync("172-32-1176");

        Assert.Null(Assert.Single(white!.Titles).Price);
    }

    // ---------- ExistsAsync ----------

    [Theory]
    [InlineData("172-32-1176", true)]
    [InlineData("999-99-9999", false)]
    public async Task Exists_tells_whether_the_author_is_in_the_table(string id, bool expected)
    {
        Assert.Equal(expected, await _repo.ExistsAsync(id));
    }

    // ---------- AddAsync ----------

    [Fact]
    public async Task Add_inserts_the_author()
    {
        var author = Author.Create("111-22-3333", "Doe", "Jane", "02 123 45 67", "Rue de la Loi 1", "Brussels", "BX", "12000", false);

        await _repo.AddAsync(author);

        var saved = await _repo.GetByIdWithTitlesAsync("111-22-3333");
        Assert.NotNull(saved);
        Assert.Equal("Doe", saved.LastName);
        Assert.Equal("Jane", saved.FirstName);
        Assert.Equal("02 123 45 67", saved.Phone);
        Assert.Equal("Rue de la Loi 1", saved.Address);
        Assert.Equal("Brussels", saved.City);
        Assert.Equal("BX", saved.State);
        Assert.Equal("12000", saved.Zip);
        Assert.False(saved.Contract);
    }

    [Fact]
    public async Task Add_with_default_phone_reads_back_without_padding()
    {
        // phone est char(12) : sans RTRIM, on relirait "UNKNOWN     "
        await _repo.AddAsync(Author.Create("111-22-3333", "Doe", "Jane", null, null, null, null, null, true));

        var saved = await _repo.GetByIdWithTitlesAsync("111-22-3333");

        Assert.Equal("UNKNOWN", saved!.Phone);
    }

    [Fact]
    public async Task Add_duplicate_id_throws_Conflict_translated_from_sql_error_2627()
    {
        // On contourne volontairement le use case (qui teste ExistsAsync) : c'est la PK qui doit refuser.
        var duplicate = Author.Create("172-32-1176", "White", "Johnson", null, null, null, null, null, true);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _repo.AddAsync(duplicate));

        var sqlEx = Assert.IsType<SqlException>(ex.InnerException);
        Assert.Equal(2627, sqlEx.Number);
    }

    // ---------- DeleteAsync ----------

    [Fact]
    public async Task Delete_author_without_titles_removes_it()
    {
        Assert.True(await _repo.DeleteAsync("172-32-1176"));
        Assert.False(await _repo.ExistsAsync("172-32-1176"));
    }

    [Fact]
    public async Task Delete_unknown_author_returns_false()
    {
        Assert.False(await _repo.DeleteAsync("999-99-9999"));
    }

    [Fact]
    public async Task Delete_author_with_titles_throws_Conflict_translated_from_sql_error_547()
    {
        var ex = await Assert.ThrowsAsync<ConflictException>(() => _repo.DeleteAsync("213-46-8915"));

        Assert.Equal(547, Assert.IsType<SqlException>(ex.InnerException).Number);
        Assert.True(await _repo.ExistsAsync("213-46-8915")); // rien n'a été supprimé
    }

    // ---------- Base indisponible ----------

    [Fact]
    public async Task Unreachable_database_throws_DataStoreUnavailable()
    {
        // Base inexistante → erreur SQL 4060 "Cannot open database"
        var badConnectionString = new SqlConnectionStringBuilder(_db.ConnectionString) { InitialCatalog = "does_not_exist" }.ConnectionString;
        var repo = new DapperAuthorRepository(new SqlConnectionFactory(badConnectionString));

        await Assert.ThrowsAsync<DataStoreUnavailableException>(() => repo.GetAllAsync());
    }
}

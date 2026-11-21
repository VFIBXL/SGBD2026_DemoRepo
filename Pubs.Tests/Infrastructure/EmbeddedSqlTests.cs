using Pubs.Infrastructure.Persistence;

namespace Pubs.Tests.Infrastructure;

/// <summary>
/// Les fichiers .sql sont bien embarqués dans la DLL et lisibles.
/// Ces tests attrapent l'oubli classique : un nouveau .sql ajouté sans être en EmbeddedResource.
/// </summary>
public class EmbeddedSqlTests
{
    [Theory]
    [InlineData("Authors/GetAllAuthors.sql")]
    [InlineData("Authors/GetAuthorByIdWithTitles.sql")]
    [InlineData("Authors/AuthorExists.sql")]
    [InlineData("Authors/AddAuthor.sql")]
    [InlineData("Authors/DeleteAuthor.sql")]
    [InlineData("Schema/CreateTables.sql")]
    [InlineData("Schema/SeedData.sql")]
    public void Every_sql_file_used_by_the_code_is_embedded(string path)
    {
        Assert.False(string.IsNullOrWhiteSpace(EmbeddedSql.Load(path)));
    }

    [Fact]
    public void All_lists_the_embedded_files()
    {
        Assert.Contains("Authors.GetAllAuthors.sql", EmbeddedSql.All());
        Assert.Contains("Schema.CreateTables.sql", EmbeddedSql.All());
        Assert.DoesNotContain("create-pubs-demo.sql", EmbeddedSql.All()); // script sqlcmd : pas embarqué
    }

    [Fact]
    public void Load_accepts_backslashes_and_is_case_insensitive_on_the_cache()
    {
        Assert.Equal(EmbeddedSql.Load("Authors/AuthorExists.sql"), EmbeddedSql.Load(@"Authors\AuthorExists.sql"));
    }

    [Fact]
    public void Load_returns_the_cached_instance()
    {
        Assert.Same(EmbeddedSql.Load("Authors/GetAllAuthors.sql"), EmbeddedSql.Load("Authors/GetAllAuthors.sql"));
    }

    [Fact]
    public void Load_unknown_file_throws_with_the_list_of_available_files()
    {
        var ex = Assert.Throws<FileNotFoundException>(() => EmbeddedSql.Load("Authors/DoesNotExist.sql"));

        Assert.Contains("DoesNotExist.sql", ex.Message);
        Assert.Contains("Authors.GetAllAuthors.sql", ex.Message);
    }

    [Theory]
    [InlineData("Schema/CreateTables.sql")]
    [InlineData("Schema/SeedData.sql")]
    public void Embedded_scripts_have_no_GO_because_SqlCommand_cannot_run_it(string path)
    {
        var lines = EmbeddedSql.Load(path).Split('\n').Select(l => l.Trim());

        Assert.DoesNotContain(lines, l => l.Equals("GO", StringComparison.OrdinalIgnoreCase));
    }
}

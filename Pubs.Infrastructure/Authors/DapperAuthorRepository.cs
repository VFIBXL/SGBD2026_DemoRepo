using Dapper;
using Pubs.Application.Authors;
using Pubs.Domain.Entities;
using Pubs.Infrastructure.Persistence;

namespace Pubs.Infrastructure.Authors;

/// <summary>
/// ADAPTATEUR : implémente le port IAuthorRepository avec Dapper sur la base pubs.
///
/// À retenir :
///   - le SQL n'est PAS dans le C# : chaque requête est un fichier SQL\Authors\*.sql embarqué dans la DLL ;
///   - Dapper mappe les colonnes sur les propriétés PAR NOM → alias SQL (au_lname AS LastName) ;
///   - les valeurs passent TOUJOURS par des paramètres (@Id) → aucune injection SQL possible ;
///   - Dapper sait utiliser le constructeur privé et les setters privés de Author.
/// </summary>
public sealed class DapperAuthorRepository(IDbConnectionFactory connectionFactory) : IAuthorRepository
{
    private static string Sql(string fileName) => EmbeddedSql.Load($"Authors/{fileName}");

    public Task<IReadOnlyList<Author>> GetAllAsync(CancellationToken ct = default) =>
        SqlErrorTranslator.RunAsync<IReadOnlyList<Author>>(async () =>
        {
            using var cn = connectionFactory.Create();
            var rows = await cn.QueryAsync<Author>(new CommandDefinition(
                Sql("GetAllAuthors.sql"), cancellationToken: ct));
            return rows.ToList();
        });

    /// <summary>
    /// MULTI-MAPPING Dapper : une seule requête (JOIN) → deux objets (Author + Title) par ligne.
    /// splitOn: "Id" = la colonne où commence le Title (voir le commentaire dans GetAuthorByIdWithTitles.sql).
    /// L'auteur est répété sur chaque ligne (une par livre) : on le garde une seule fois
    /// et on lui ajoute chaque livre. Auteur sans livre → Dapper passe title = null.
    /// </summary>
    public Task<Author?> GetByIdWithTitlesAsync(string id, CancellationToken ct = default) =>
        SqlErrorTranslator.RunAsync(async () =>
        {
            using var cn = connectionFactory.Create();
            Author? author = null;

            await cn.QueryAsync<Author, Title?, Author>(
                new CommandDefinition(Sql("GetAuthorByIdWithTitles.sql"), new { Id = id }, cancellationToken: ct),
                (a, title) =>
                {
                    author ??= a;                 // 1re ligne : on garde cet objet Author
                    if (title is not null)
                        author.AddTitle(title);   // chaque ligne : un livre de plus
                    return author;
                },
                splitOn: "Id");

            return author; // null si aucune ligne → le use case lèvera NotFoundException
        });

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        SqlErrorTranslator.RunAsync(async () =>
        {
            using var cn = connectionFactory.Create();
            return await cn.ExecuteScalarAsync<bool>(new CommandDefinition(
                Sql("AuthorExists.sql"), new { Id = id }, cancellationToken: ct));
        });

    public Task AddAsync(Author author, CancellationToken ct = default) =>
        SqlErrorTranslator.RunAsync(async () =>
        {
            using var cn = connectionFactory.Create();
            // L'objet Author lui-même sert de paramètres : @Id ← author.Id, @LastName ← author.LastName...
            return await cn.ExecuteAsync(new CommandDefinition(
                Sql("AddAuthor.sql"), author, cancellationToken: ct));
        });

    public Task<bool> DeleteAsync(string id, CancellationToken ct = default) =>
        SqlErrorTranslator.RunAsync(async () =>
        {
            using var cn = connectionFactory.Create();
            var affected = await cn.ExecuteAsync(new CommandDefinition(
                Sql("DeleteAuthor.sql"), new { Id = id }, cancellationToken: ct));
            return affected > 0;
        });
}

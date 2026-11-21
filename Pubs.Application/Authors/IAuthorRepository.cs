using Pubs.Domain.Entities;

namespace Pubs.Application.Authors;

/// <summary>
/// PORT : l'Application dit DE QUOI elle a besoin.
/// L'Infrastructure (Dapper) dira COMMENT, en implémentant cette interface.
/// </summary>
public interface IAuthorRepository
{
    Task<IReadOnlyList<Author>> GetAllAsync(CancellationToken ct = default);
    /// <summary>L'auteur avec ses livres (Titles rempli), ou null s'il n'existe pas.</summary>
    Task<Author?> GetByIdWithTitlesAsync(string id, CancellationToken ct = default);
    Task<bool> ExistsAsync(string id, CancellationToken ct = default);
    Task AddAsync(Author author, CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);
}

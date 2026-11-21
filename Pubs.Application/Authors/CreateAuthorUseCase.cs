using Pubs.Application.Exceptions;
using Pubs.Domain.Entities;

namespace Pubs.Application.Authors;

/// <summary>Use case : créer un auteur.</summary>
public class CreateAuthorUseCase(IAuthorRepository repository)
{
    public async Task<AuthorDto> ExecuteAsync(CreateAuthorRequest r, CancellationToken ct = default)
    {
        // 1. Règles métier (format, longueurs...) → DomainException si invalide.
        var author = Author.Create(r.Id, r.LastName, r.FirstName, r.Phone,
                                   r.Address, r.City, r.State, r.Zip, r.Contract);

        // 2. Règle applicative : pas de doublon.
        //    (La PK en base reste le filet de sécurité en cas d'accès concurrent : voir AuthorRepository.)
        if (await repository.ExistsAsync(author.Id, ct))
            throw new ConflictException($"L'auteur '{author.Id}' existe déjà.");

        // 3. Persistance.
        await repository.AddAsync(author, ct);

        return author.ToDto();
    }
}

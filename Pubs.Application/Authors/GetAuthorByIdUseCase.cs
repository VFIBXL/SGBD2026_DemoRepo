using Pubs.Application.Exceptions;

namespace Pubs.Application.Authors;

/// <summary>Use case : obtenir un auteur par son identifiant, avec la liste de ses livres.</summary>
public class GetAuthorByIdUseCase(IAuthorRepository repository)
{
    public async Task<AuthorDetailsDto> ExecuteAsync(string id, CancellationToken ct = default)
    {
        // Pas de "return null" : on LANCE une exception applicative, l'API en fera un 404.
        var author = await repository.GetByIdWithTitlesAsync(id, ct)
                     ?? throw new NotFoundException("Author", id);

        return author.ToDetailsDto();
    }
}

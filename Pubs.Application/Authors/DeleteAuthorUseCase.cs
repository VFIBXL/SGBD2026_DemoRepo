using Pubs.Application.Exceptions;

namespace Pubs.Application.Authors;

/// <summary>
/// Use case : supprimer un auteur.
/// Si l'auteur a des livres (table titleauthor), la FK l'empêche → ConflictException (409),
/// levée par l'Infrastructure qui traduit l'erreur SQL 547.
/// </summary>
public class DeleteAuthorUseCase(IAuthorRepository repository)
{
    public async Task ExecuteAsync(string id, CancellationToken ct = default)
    {
        if (!await repository.DeleteAsync(id, ct))
            throw new NotFoundException("Author", id);
    }
}

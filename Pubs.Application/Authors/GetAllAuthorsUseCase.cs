namespace Pubs.Application.Authors;

/// <summary>Use case : lister tous les auteurs.</summary>
public class GetAllAuthorsUseCase(IAuthorRepository repository)
{
    public async Task<IReadOnlyList<AuthorDto>> ExecuteAsync(CancellationToken ct = default)
    {
        var authors = await repository.GetAllAsync(ct);
        return authors.Select(a => a.ToDto()).ToList();
    }
}

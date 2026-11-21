using Pubs.Domain.Entities;

namespace Pubs.Application.Authors;

// DTO = ce qui entre et sort de l'Application. L'entité Author ne "fuit" jamais vers l'API.

/// <summary>Vue "liste" : sans les livres (évite de charger toute la base pour GET /api/authors).</summary>
public record AuthorDto(
    string Id, string FullName, string Phone,
    string? Address, string? City, string? State, string? Zip, bool Contract);

/// <summary>Vue "détail" : l'auteur ET la liste de ses livres.</summary>
public record AuthorDetailsDto(
    string Id, string FullName, string Phone,
    string? Address, string? City, string? State, string? Zip, bool Contract,
    IReadOnlyList<TitleDto> Titles);

public record TitleDto(string Id, string Title, string Type, decimal? Price, DateOnly PublishedOn);

public record CreateAuthorRequest(
    string Id, string LastName, string FirstName, string? Phone,
    string? Address, string? City, string? State, string? Zip, bool Contract);

public static class AuthorMapping
{
    public static AuthorDto ToDto(this Author a) =>
        new(a.Id, $"{a.FirstName} {a.LastName}", a.Phone, a.Address, a.City, a.State, a.Zip, a.Contract);

    public static AuthorDetailsDto ToDetailsDto(this Author a) =>
        new(a.Id, $"{a.FirstName} {a.LastName}", a.Phone, a.Address, a.City, a.State, a.Zip, a.Contract,
            a.Titles.Select(t => t.ToDto()).ToList());

    public static TitleDto ToDto(this Title t) =>
        new(t.Id, t.Name, t.Type, t.Price, DateOnly.FromDateTime(t.PublishedOn));
}

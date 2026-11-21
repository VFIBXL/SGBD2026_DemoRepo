using System.Text.RegularExpressions;
using Pubs.Domain.Exceptions;

namespace Pubs.Domain.Entities;

/// <summary>
/// Entité métier correspondant à la table pubs.dbo.authors.
/// Les setters sont privés : on ne crée un Author valide QUE via <see cref="Create"/>.
/// Les noms de propriétés sont "propres" (LastName) : c'est le SQL qui s'adapte (au_lname AS LastName).
/// </summary>
public partial class Author
{
    public string Id { get; private set; } = default!;        // au_id    varchar(11) 'XXX-XX-XXXX'
    public string LastName { get; private set; } = default!;  // au_lname varchar(40)
    public string FirstName { get; private set; } = default!; // au_fname varchar(20)
    public string Phone { get; private set; } = "UNKNOWN";    // phone    char(12)
    public string? Address { get; private set; }              // address  varchar(40)
    public string? City { get; private set; }                 // city     varchar(20)
    public string? State { get; private set; }                // state    char(2)
    public string? Zip { get; private set; }                  // zip      char(5)
    public bool Contract { get; private set; }                // contract bit

    // Les livres de l'auteur (relation N-N via la table titleauthor).
    // Liste privée + exposition en lecture seule : on ne peut pas faire author.Titles.Clear() de l'extérieur.
    private readonly List<Title> _titles = [];
    public IReadOnlyList<Title> Titles => _titles;

    // Constructeur privé sans paramètre : utilisé par Dapper pour la matérialisation.
    private Author() { }

    /// <summary>Associe un livre à l'auteur (ignoré s'il est déjà présent).</summary>
    public void AddTitle(Title title)
    {
        ArgumentNullException.ThrowIfNull(title);
        if (_titles.All(t => t.Id != title.Id))
            _titles.Add(title);
    }

    /// <summary>
    /// Fabrique : seul point d'entrée pour créer un auteur. Les règles reprennent
    /// les contraintes CHECK de pubs, pour échouer AVANT d'aller en base.
    /// </summary>
    public static Author Create(
        string id, string lastName, string firstName, string? phone,
        string? address, string? city, string? state, string? zip, bool contract)
    {
        if (string.IsNullOrWhiteSpace(id) || !IdFormat().IsMatch(id))
            throw new DomainException("au_id doit respecter le format 999-99-9999.");

        if (string.IsNullOrWhiteSpace(lastName) || lastName.Length > InvalidLastNameException.MaxLength)
            throw new InvalidLastNameException(lastName);

        if (string.IsNullOrWhiteSpace(firstName) || firstName.Length > 20)
            throw new DomainException("Le prénom est obligatoire (20 caractères max).");

        if (phone is { Length: > 12 })
            throw new DomainException("Le téléphone fait 12 caractères max.");

        if (state is not null && state.Length != 2)
            throw new DomainException("L'état doit faire exactement 2 caractères (ex. CA).");

        if (zip is not null && !ZipFormat().IsMatch(zip))
            throw new DomainException("Le code postal doit contenir exactement 5 chiffres.");

        return new Author
        {
            Id = id,
            LastName = lastName.Trim(),
            FirstName = firstName.Trim(),
            Phone = string.IsNullOrWhiteSpace(phone) ? "UNKNOWN" : phone,
            Address = address,
            City = city,
            State = state?.ToUpperInvariant(),
            Zip = zip,
            Contract = contract
        };
    }

    [GeneratedRegex(@"^\d{3}-\d{2}-\d{4}$")]
    private static partial Regex IdFormat();

    [GeneratedRegex(@"^\d{5}$")]
    private static partial Regex ZipFormat();
}

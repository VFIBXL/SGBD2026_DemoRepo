namespace Pubs.Domain.Exceptions;

/// <summary>
/// Une règle métier est violée (ex. format de au_id incorrect).
/// C'est une faute du client → l'API la traduira en 400.
/// </summary>
public class DomainException(string message) : Exception(message);

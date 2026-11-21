namespace Pubs.Application.Exceptions;

// Exceptions "applicatives" : elles décrivent CE QUI s'est passé, jamais COMMENT (pas de SqlException ici).
// L'API les traduit en code HTTP dans GlobalExceptionHandler.

/// <summary>La ressource demandée n'existe pas → 404.</summary>
public class NotFoundException(string entity, object key)
    : Exception($"{entity} '{key}' introuvable.");

/// <summary>L'opération entre en conflit avec l'état des données (doublon, FK...) → 409.</summary>
public class ConflictException(string message, Exception? inner = null)
    : Exception(message, inner);

/// <summary>La base de données est injoignable / indisponible → 503.</summary>
public class DataStoreUnavailableException(string message, Exception? inner = null)
    : Exception(message, inner);

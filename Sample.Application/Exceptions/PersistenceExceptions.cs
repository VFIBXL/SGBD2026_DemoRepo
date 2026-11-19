namespace Sample.Application.Exceptions
{
    /// <summary>
    /// Erreur générique de persistance. Levée par les implémentations de IProductRepository
    /// (Infrastructure) pour que l'Application et l'API ne dépendent pas de SqlClient.
    /// </summary>
    public class PersistenceException : Exception
    {
        public PersistenceException(string message, Exception? innerException = null)
            : base(message, innerException) { }
    }

    /// <summary>
    /// L'opération viole une contrainte (unicité, clé étrangère...). → HTTP 409
    /// </summary>
    public sealed class ConflictException : PersistenceException
    {
        public ConflictException(string message, Exception? innerException = null)
            : base(message, innerException) { }
    }

    /// <summary>
    /// La base de données est momentanément indisponible (timeout, deadlock, connexion...). → HTTP 503
    /// </summary>
    public sealed class DataStoreUnavailableException : PersistenceException
    {
        public DataStoreUnavailableException(string message, Exception? innerException = null)
            : base(message, innerException) { }
    }
}

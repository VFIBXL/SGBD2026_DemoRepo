using Microsoft.Data.SqlClient;
using Sample.Application.Exceptions;

namespace Sample.Infrastructure
{
    /// <summary>
    /// Traduit une SqlException (propre à SQL Server) en exception de l'Application,
    /// pour que les couches supérieures ne dépendent pas de Microsoft.Data.SqlClient.
    /// Numéros d'erreur : https://learn.microsoft.com/sql/relational-databases/errors-events/database-engine-events-and-errors
    /// </summary>
    internal static class SqlExceptionTranslator
    {
        public static PersistenceException Translate(SqlException ex) => ex.Number switch
        {
            // Violation de contrainte UNIQUE (2627) ou d'index unique (2601)
            2627 or 2601 => new ConflictException("Un produit avec ces valeurs existe déjà.", ex),

            // Violation de clé étrangère (ou de contrainte CHECK)
            547 => new ConflictException("Opération refusée : la donnée est référencée ou viole une contrainte.", ex),

            // Timeout de la commande
            -2 => new DataStoreUnavailableException("La base de données n'a pas répondu à temps.", ex),

            // Victime d'un deadlock : l'opération peut être retentée
            1205 => new DataStoreUnavailableException("Conflit d'accès concurrent, veuillez réessayer.", ex),

            // Serveur introuvable (53, 2, -1), base inaccessible (4060), login refusé (18456)
            53 or 2 or -1 or 4060 or 18456 => new DataStoreUnavailableException("La base de données est inaccessible.", ex),

            _ => new PersistenceException("Erreur d'accès aux données.", ex)
        };
    }
}

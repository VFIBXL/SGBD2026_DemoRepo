using Microsoft.Data.SqlClient;
using Pubs.Application.Exceptions;

namespace Pubs.Infrastructure.Persistence;

/// <summary>
/// Traduit les erreurs SQL Server (détail technique) en exceptions applicatives (sens métier).
/// Ainsi, ni l'Application ni l'API n'ont besoin de connaître SqlException.
/// </summary>
internal static class SqlErrorTranslator
{
    public static async Task<T> RunAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            // Violation de PK / index unique (ex. deux POST simultanés du même au_id)
            throw new ConflictException("Cette ressource existe déjà.", ex);
        }
        catch (SqlException ex) when (ex.Number is 547)
        {
            // Violation de clé étrangère ou de contrainte CHECK
            throw new ConflictException("L'opération viole une contrainte d'intégrité (ex. l'auteur a encore des livres).", ex);
        }
        catch (SqlException ex) when (ex.Number is -2 or 53 or 4060 or 18456 or 40613)
        {
            // -2 timeout, 53 serveur introuvable, 4060 base inaccessible, 18456 login refusé, 40613 base Azure indisponible
            throw new DataStoreUnavailableException("La base de données est indisponible.", ex);
        }
    }
}

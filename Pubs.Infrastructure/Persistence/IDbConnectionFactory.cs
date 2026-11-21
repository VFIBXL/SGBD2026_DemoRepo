using System.Data;
using Microsoft.Data.SqlClient;

namespace Pubs.Infrastructure.Persistence;

/// <summary>
/// Fabrique de connexions : le repository demande une connexion neuve à chaque opération
/// (le pool ADO.NET réutilise les connexions physiques, c'est donc peu coûteux).
/// </summary>
public interface IDbConnectionFactory
{
    IDbConnection Create();
}

public sealed class SqlConnectionFactory(string connectionString) : IDbConnectionFactory
{
    public IDbConnection Create() => new SqlConnection(connectionString);
}

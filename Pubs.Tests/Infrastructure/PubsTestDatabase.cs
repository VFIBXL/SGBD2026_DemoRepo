using Microsoft.Data.SqlClient;
using Pubs.Infrastructure.Persistence;

namespace Pubs.Tests.Infrastructure;

/// <summary>
/// Une base "pubs" isolée (SQL\Schema\CreateTables.sql + SeedData.sql), créée pour UN test puis supprimée.
/// Les tests ne partagent donc aucune donnée.
/// </summary>
public sealed class PubsTestDatabase : IAsyncDisposable
{
    private readonly string _serverConnectionString;

    public string Name { get; }
    public string ConnectionString { get; }

    private PubsTestDatabase(string serverConnectionString, string name)
    {
        _serverConnectionString = serverConnectionString;
        Name = name;
        ConnectionString = new SqlConnectionStringBuilder(serverConnectionString) { InitialCatalog = name }.ConnectionString;
    }

    public static async Task<PubsTestDatabase> CreateAsync(string serverConnectionString)
    {
        var db = new PubsTestDatabase(serverConnectionString, $"pubs_{Guid.NewGuid():N}");

        await ExecuteAsync(serverConnectionString, $"CREATE DATABASE [{db.Name}]");

        // Schéma et données lus dans les fichiers .sql EMBARQUÉS de Pubs.Infrastructure :
        // une seule source de vérité, partagée avec le script d'installation create-pubs-demo.sql.
        await db.ExecuteSqlAsync(EmbeddedSql.Load("Schema/CreateTables.sql"));
        await db.ExecuteSqlAsync(EmbeddedSql.Load("Schema/SeedData.sql"));

        return db;
    }

    public Task<object?> ExecuteSqlAsync(string sql) => ExecuteAsync(ConnectionString, sql);

    public async ValueTask DisposeAsync()
    {
        SqlConnection.ClearPool(new SqlConnection(ConnectionString));
        await ExecuteAsync(_serverConnectionString,
            $"ALTER DATABASE [{Name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{Name}];");
    }

    private static async Task<object?> ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        return await command.ExecuteScalarAsync();
    }
}

using Microsoft.Data.SqlClient;

namespace Sample.Infrastructure.Tests
{
    /// <summary>
    /// Une base de données isolée, créée pour un seul test puis supprimée.
    /// Les tests ne partagent donc aucune donnée : pas besoin de noms uniques ni de nettoyage manuel.
    /// </summary>
    public sealed class TestDatabase : IAsyncDisposable
    {
        private readonly string _serverConnectionString;

        public string Name { get; }
        public string ConnectionString { get; }

        private TestDatabase(string serverConnectionString, string name)
        {
            _serverConnectionString = serverConnectionString;
            Name = name;
            ConnectionString = new SqlConnectionStringBuilder(serverConnectionString) { InitialCatalog = name }.ConnectionString;
        }

        public static async Task<TestDatabase> CreateAsync(string serverConnectionString)
        {
            var db = new TestDatabase(serverConnectionString, $"test_{Guid.NewGuid():N}");

            await ExecuteAsync(serverConnectionString, $"CREATE DATABASE [{db.Name}]");

            await db.ExecuteSqlAsync(
                "CREATE TABLE Products (Id INT IDENTITY PRIMARY KEY, Name NVARCHAR(100) CONSTRAINT UQ_Products_Name UNIQUE, Price DECIMAL(18,2))");

            // CREATE PROCEDURE doit être seul dans son batch (pas de GO via SqlCommand)
            await db.ExecuteSqlAsync(
                """
                CREATE PROCEDURE [dbo].[Product_Delete]
                    @ProductId INT
                AS
                BEGIN
                    DELETE FROM Products WHERE Id = @ProductId
                END
                """);

            return db;
        }

        /// <summary>Exécute du SQL brut dans cette base, pour préparer des cas que le repository refuserait d'écrire.</summary>
        public Task<object?> ExecuteSqlAsync(string sql) => ExecuteAsync(ConnectionString, sql);

        public async ValueTask DisposeAsync()
        {
            // Les connexions fermées par le repository restent ouvertes côté serveur (pool ADO.NET)
            // et empêchent le DROP. On vide le pool de cette base : bien plus rapide (~3 s gagnées par test)
            // que de laisser SQL Server tuer ces sessions avec ROLLBACK IMMEDIATE.
            SqlConnection.ClearPool(new SqlConnection(ConnectionString));

            // SINGLE_USER reste un filet de sécurité si une connexion est encore active (ex. : test en échec).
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
}

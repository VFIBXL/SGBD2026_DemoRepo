using Testcontainers.MsSql;

namespace Sample.Infrastructure.Tests
{
    /// <summary>
    /// UN seul conteneur SQL Server, démarré une fois pour toutes les classes de la collection "SqlServer".
    /// Chaque test crée ensuite sa propre base via <see cref="CreateDatabaseAsync"/>.
    /// </summary>
    public sealed class SqlServerFixture : IAsyncLifetime
    {
        private readonly MsSqlContainer _container =
            new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

        /// <summary>Chaîne de connexion vers la base master du serveur.</summary>
        public string ServerConnectionString { get; private set; } = null!;

        public async Task InitializeAsync()
        {
            await _container.StartAsync();
            ServerConnectionString = _container.GetConnectionString();
        }

        public Task DisposeAsync() => _container.DisposeAsync().AsTask();

        /// <summary>Crée une base vide au nom unique, avec le schéma de l'application.</summary>
        public Task<TestDatabase> CreateDatabaseAsync() => TestDatabase.CreateAsync(ServerConnectionString);
    }

    /// <summary>
    /// Toutes les classes marquées [Collection("SqlServer")] partagent le même SqlServerFixture.
    /// </summary>
    [CollectionDefinition("SqlServer")]
    public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>;
}

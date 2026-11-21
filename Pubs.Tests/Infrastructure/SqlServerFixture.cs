using Testcontainers.MsSql;

namespace Pubs.Tests.Infrastructure;

/// <summary>
/// UN seul conteneur SQL Server (Docker), démarré une fois pour toutes les classes de la collection "PubsSqlServer".
/// Chaque test crée ensuite sa propre base pubs via <see cref="CreateDatabaseAsync"/>.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public string ServerConnectionString { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        ServerConnectionString = _container.GetConnectionString();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public Task<PubsTestDatabase> CreateDatabaseAsync() => PubsTestDatabase.CreateAsync(ServerConnectionString);
}

[CollectionDefinition("PubsSqlServer")]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>;

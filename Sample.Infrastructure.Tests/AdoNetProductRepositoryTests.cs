using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Sample.Application.Exceptions;
using Sample.Domain;
using Sample.Domain.Exceptions;

namespace Sample.Infrastructure.Tests
{
    /// <summary>
    /// Tests d'intégration du repository ADO.NET sur un vrai SQL Server (Testcontainers).
    /// - Le serveur (conteneur) est partagé par tous les tests : SqlServerFixture, démarré une seule fois.
    /// - Chaque test a sa propre base, vide : xUnit crée une instance de la classe par test,
    ///   InitializeAsync crée la base et DisposeAsync la supprime.
    /// </summary>
    [Collection("SqlServer")]
    public class AdoNetProductRepositoryTests : IAsyncLifetime
    {
        private readonly SqlServerFixture _server;
        private TestDatabase _db = null!;
        private AdoNetProductRepository _repo = null!;

        public AdoNetProductRepositoryTests(SqlServerFixture server)
        {
            _server = server;
        }

        public async Task InitializeAsync()
        {
            _db = await _server.CreateDatabaseAsync();
            _repo = CreateRepository();
        }

        public async Task DisposeAsync() => await _db.DisposeAsync();

        /// <summary>Crée le repository testé, branché sur la base de CE test.</summary>
        private AdoNetProductRepository CreateRepository(int commandTimeout = 30) =>
            new(Options.Create(new DatabaseOptions { ConnectionString = _db.ConnectionString, CommandTimeout = commandTimeout }));

        // ---------- Cas nominaux ----------

        [Fact]
        public async Task AddProduct_ThenGetById_ReturnsProduct()
        {
            int id = await _repo.AddProductAsync(new Product("Test", 9.99m));
            var product = await _repo.GetProductByIdAsync(id);

            Assert.NotNull(product);
            Assert.Equal(id, product.Id);
            Assert.Equal("Test", product.Name);
            Assert.Equal(9.99m, product.Price);
        }

        [Fact]
        public async Task GetAllProducts_ReturnsAllProducts()
        {
            await _repo.AddProductAsync(new Product("A", 1m));
            await _repo.AddProductAsync(new Product("B", 2m));

            var products = await _repo.GetAllProductsAsync();

            // La base est propre au test : on peut vérifier le contenu exact
            Assert.Equal(["A", "B"], products.Select(p => p.Name).OrderBy(n => n));
        }

        [Fact]
        public async Task GetAllProducts_EmptyDatabase_ReturnsEmpty()
        {
            Assert.Empty(await _repo.GetAllProductsAsync());
        }

        [Fact]
        public async Task GetProductById_Unknown_ReturnsNull()
        {
            Assert.Null(await _repo.GetProductByIdAsync(42));
        }

        [Fact]
        public async Task UpdateProduct_Existing_ReturnsTrueAndPersists()
        {
            int id = await _repo.AddProductAsync(new Product("Avant", 1m));

            bool updated = await _repo.UpdateProductAsync(new Product(id, "Après", 2.50m));

            Assert.True(updated);
            var product = await _repo.GetProductByIdAsync(id);
            Assert.Equal("Après", product!.Name);
            Assert.Equal(2.50m, product.Price);
        }

        [Fact]
        public async Task UpdateProduct_Unknown_ReturnsFalse()
        {
            Assert.False(await _repo.UpdateProductAsync(new Product(42, "X", 1m)));
        }

        [Fact]
        public async Task DeleteProduct_Existing_ReturnsTrueAndRemoves()
        {
            int id = await _repo.AddProductAsync(new Product("ToDelete", 1m));

            Assert.True(await _repo.DeleteProductAsync(id));
            Assert.Null(await _repo.GetProductByIdAsync(id));
        }

        [Fact]
        public async Task DeleteProduct_Unknown_ReturnsFalse()
        {
            Assert.False(await _repo.DeleteProductAsync(42));
        }

        // ---------- Traduction des erreurs SQL ----------

        [Fact]
        public async Task AddProduct_DuplicateName_ThrowsConflictException()
        {
            await _repo.AddProductAsync(new Product("Unique", 1m));

            var ex = await Assert.ThrowsAsync<ConflictException>(
                () => _repo.AddProductAsync(new Product("Unique", 2m)));

            // L'exception SQL d'origine est conservée pour le diagnostic (logs)
            var sqlEx = Assert.IsType<SqlException>(ex.InnerException);
            Assert.Equal(2627, sqlEx.Number);
        }

        [Fact]
        public async Task UpdateProduct_ToExistingName_ThrowsConflictException()
        {
            await _repo.AddProductAsync(new Product("Pris", 1m));
            int id = await _repo.AddProductAsync(new Product("Autre", 1m));

            await Assert.ThrowsAsync<ConflictException>(
                () => _repo.UpdateProductAsync(new Product(id, "Pris", 1m)));
        }

        [Fact]
        public async Task UnknownDatabase_ThrowsDataStoreUnavailableException()
        {
            var connectionString = new SqlConnectionStringBuilder(_server.ServerConnectionString)
            {
                InitialCatalog = "base_inexistante",
                ConnectRetryCount = 0 // sinon SqlClient retente l'ouverture (~10 s) avant d'échouer
            }.ConnectionString;
            var repo = new AdoNetProductRepository(Options.Create(new DatabaseOptions { ConnectionString = connectionString }));

            var ex = await Assert.ThrowsAsync<DataStoreUnavailableException>(() => repo.GetAllProductsAsync());

            Assert.Equal(4060, Assert.IsType<SqlException>(ex.InnerException).Number);
        }

        [Fact]
        public async Task CommandTimeout_ThrowsDataStoreUnavailableException()
        {
            // Une autre transaction verrouille la table : la lecture attend jusqu'au timeout (1 s).
            await using var locker = new SqlConnection(_db.ConnectionString);
            await locker.OpenAsync();
            await using var transaction = (SqlTransaction)await locker.BeginTransactionAsync();
            await using (var lockCommand = new SqlCommand("SELECT TOP 1 Id FROM Products WITH (TABLOCKX, HOLDLOCK)", locker, transaction))
            {
                await lockCommand.ExecuteNonQueryAsync();
            }

            var repo = CreateRepository(commandTimeout: 1);

            var ex = await Assert.ThrowsAsync<DataStoreUnavailableException>(() => repo.GetAllProductsAsync());
            Assert.Equal(-2, Assert.IsType<SqlException>(ex.InnerException).Number);
        }

        [Fact]
        public async Task CancelledToken_ThrowsOperationCanceledException()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _repo.GetAllProductsAsync(cts.Token));
        }

        // ---------- Données invalides en base ----------

        [Fact]
        public async Task GetProductById_EmptyNameInDatabase_ThrowsPersistenceException()
        {
            // Écrit directement en SQL : le domaine aurait refusé ce produit.
            var id = (int)(await _db.ExecuteSqlAsync("INSERT INTO Products (Name, Price) OUTPUT INSERTED.Id VALUES ('', 1)"))!;

            var ex = await Assert.ThrowsAsync<PersistenceException>(() => _repo.GetProductByIdAsync(id));

            // Pas une DomainException (→ 400) : c'est une donnée corrompue côté serveur (→ 500)
            Assert.IsType<ProductNameRequiredException>(ex.InnerException);
        }

        [Fact]
        public async Task GetAllProducts_NullPriceInDatabase_ThrowsPersistenceException()
        {
            await _db.ExecuteSqlAsync("INSERT INTO Products (Name, Price) VALUES ('SansPrix', NULL)");

            await Assert.ThrowsAsync<PersistenceException>(() => _repo.GetAllProductsAsync());
        }
    }
}

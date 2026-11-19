using Moq;
using Sample.Application.Exceptions;
using Sample.Domain;
using Sample.Domain.Exceptions;

namespace Sample.Application.Tests
{
    /// <summary>
    /// Tests unitaires de ProductService. Le repository est un mock Moq :
    /// - on PROGRAMME ses réponses : _repo.Setup(r => r.Méthode(...)).ReturnsAsync(valeur)
    /// - on VÉRIFIE les appels reçus : _repo.Verify(r => r.Méthode(...), Times.Once)
    /// - on l'injecte via _repo.Object
    /// On teste l'orchestration (DTO ↔ domaine, délégation), pas l'accès aux données.
    /// </summary>
    public class ProductServiceTests
    {
        private readonly Mock<IProductRepository> _repo = new();
        private readonly ProductService _service;

        public ProductServiceTests()
        {
            _service = new ProductService(_repo.Object);
        }

        // ---------- Lecture ----------

        [Fact]
        public async Task GetAllProducts_MapsProductsToDtos()
        {
            _repo.Setup(r => r.GetAllProductsAsync(It.IsAny<CancellationToken>()))
                 .ReturnsAsync([new Product(1, "A", 1m), new Product(2, "B", 2.5m)]);

            var dtos = await _service.GetAllProductsAsync();

            Assert.Equal([new ProductDto(1, "A", 1m), new ProductDto(2, "B", 2.5m)], dtos);
        }

        [Fact]
        public async Task GetAllProducts_Empty_ReturnsEmpty()
        {
            _repo.Setup(r => r.GetAllProductsAsync(It.IsAny<CancellationToken>()))
                 .ReturnsAsync([]);

            Assert.Empty(await _service.GetAllProductsAsync());
        }

        [Fact]
        public async Task GetProductById_Existing_ReturnsDto()
        {
            _repo.Setup(r => r.GetProductByIdAsync(7, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new Product(7, "Clavier", 49.99m));

            var dto = await _service.GetProductByIdAsync(7);

            Assert.Equal(new ProductDto(7, "Clavier", 49.99m), dto);
        }

        [Fact]
        public async Task GetProductById_Unknown_ReturnsNull()
        {
            _repo.Setup(r => r.GetProductByIdAsync(42, It.IsAny<CancellationToken>()))
                 .ReturnsAsync((Product?)null);

            Assert.Null(await _service.GetProductByIdAsync(42));
        }

        // ---------- Ajout ----------

        [Fact]
        public async Task AddProduct_Valid_ReturnsIdFromRepository()
        {
            _repo.Setup(r => r.AddProductAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(12);

            int id = await _service.AddProductAsync(new CreateProductDto("Souris", 19.90m));

            Assert.Equal(12, id);
        }

        [Fact]
        public async Task AddProduct_Valid_PassesBuiltProductToRepository()
        {
            await _service.AddProductAsync(new CreateProductDto("Souris", 19.90m));

            // Vérifie que le service a construit un Product avec les valeurs du DTO
            _repo.Verify(r => r.AddProductAsync(
                    It.Is<Product>(p => p.Name == "Souris" && p.Price == 19.90m),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task AddProduct_InvalidName_ThrowsDomainExceptionWithoutCallingRepository(string name)
        {
            await Assert.ThrowsAsync<ProductNameRequiredException>(
                () => _service.AddProductAsync(new CreateProductDto(name, 10m)));

            // La règle métier bloque avant tout accès aux données
            _repo.VerifyNoOtherCalls();
        }

        // ---------- Mise à jour ----------

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task UpdateProduct_ReturnsRepositoryResult(bool repositoryResult)
        {
            _repo.Setup(r => r.UpdateProductAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(repositoryResult);

            bool result = await _service.UpdateProductAsync(5, new UpdateProductDto(5, "Après", 2m));

            Assert.Equal(repositoryResult, result);
        }

        [Fact]
        public async Task UpdateProduct_UsesRouteIdNotDtoId()
        {
            // L'Id du corps de requête (999) est ignoré : c'est l'Id de l'URL (5) qui fait foi
            await _service.UpdateProductAsync(5, new UpdateProductDto(999, "Après", 2m));

            _repo.Verify(r => r.UpdateProductAsync(
                    It.Is<Product>(p => p.Id == 5 && p.Name == "Après" && p.Price == 2m),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task UpdateProduct_InvalidName_ThrowsDomainExceptionWithoutCallingRepository()
        {
            await Assert.ThrowsAsync<ProductNameRequiredException>(
                () => _service.UpdateProductAsync(5, new UpdateProductDto(5, "", 1m)));

            _repo.VerifyNoOtherCalls();
        }

        // ---------- Suppression ----------

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task DeleteProduct_DelegatesToRepository(bool repositoryResult)
        {
            _repo.Setup(r => r.DeleteProductAsync(3, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(repositoryResult);

            Assert.Equal(repositoryResult, await _service.DeleteProductAsync(3));
            _repo.Verify(r => r.DeleteProductAsync(3, It.IsAny<CancellationToken>()), Times.Once);
        }

        // ---------- Transverse ----------

        [Fact]
        public async Task CancellationToken_IsPropagatedToRepository()
        {
            using var cts = new CancellationTokenSource();
            _repo.Setup(r => r.GetAllProductsAsync(cts.Token)).ReturnsAsync([]);

            await _service.GetAllProductsAsync(cts.Token);

            _repo.Verify(r => r.GetAllProductsAsync(cts.Token), Times.Once);
        }

        [Fact]
        public async Task PersistenceExceptions_ArePropagatedUnchanged()
        {
            // Le service ne masque pas les erreurs de persistance : c'est l'API qui les traduit en HTTP.
            var conflict = new ConflictException("Doublon");
            _repo.Setup(r => r.AddProductAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
                 .ThrowsAsync(conflict);

            var ex = await Assert.ThrowsAsync<ConflictException>(
                () => _service.AddProductAsync(new CreateProductDto("X", 1m)));

            Assert.Same(conflict, ex);
        }
    }
}

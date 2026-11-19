using Microsoft.AspNetCore.Mvc;
using Moq;
using Sample.API.Controllers;
using Sample.Application;
using Sample.Domain.Exceptions;

namespace Sample.API.Tests
{
    /// <summary>
    /// Tests UNITAIRES du contrôleur : on appelle ses méthodes directement (pas de HTTP)
    /// et on vérifie le type d'IActionResult retourné.
    /// Grâce à IProductService, le service est mocké : on teste UNIQUEMENT le contrôleur
    /// (traduction résultat du service → code HTTP), pas le service ni le repository.
    /// </summary>
    public class ProductControllerTests
    {
        private readonly Mock<IProductService> _service = new();
        private readonly ProductController _controller;

        public ProductControllerTests()
        {
            _controller = new ProductController(_service.Object);
        }

        // ---------- GET /api/Products ----------

        [Fact]
        public async Task GetAllProducts_ReturnsOkWithServiceResult()
        {
            IEnumerable<ProductDto> dtos = [new ProductDto(1, "A", 1m)];
            _service.Setup(s => s.GetAllProductsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(dtos);

            var result = await _controller.GetAllProducts(CancellationToken.None);

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Same(dtos, ok.Value); // le contrôleur renvoie tel quel ce que le service lui donne
        }

        // ---------- GET /api/Products/{id} ----------

        [Fact]
        public async Task GetProductById_Existing_ReturnsOkWithDto()
        {
            var dto = new ProductDto(7, "Clavier", 49.99m);
            _service.Setup(s => s.GetProductByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(dto);

            var result = await _controller.GetProductById(7, CancellationToken.None);

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(dto, ok.Value);
        }

        [Fact]
        public async Task GetProductById_Unknown_ReturnsNotFound()
        {
            _service.Setup(s => s.GetProductByIdAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync((ProductDto?)null);

            var result = await _controller.GetProductById(42, CancellationToken.None);

            Assert.IsType<NotFoundObjectResult>(result);
        }

        // ---------- POST /api/Products ----------

        [Fact]
        public async Task AddProduct_Valid_ReturnsCreatedAtGetProductById()
        {
            var dto = new CreateProductDto("Souris", 19.90m);
            _service.Setup(s => s.AddProductAsync(dto, It.IsAny<CancellationToken>())).ReturnsAsync(12);

            var result = await _controller.AddProduct(dto, CancellationToken.None);

            var created = Assert.IsType<CreatedAtActionResult>(result);
            Assert.Equal(nameof(ProductController.GetProductById), created.ActionName);
            Assert.Equal(12, created.RouteValues!["id"]);
            Assert.Equal(dto, created.Value);
        }

        [Fact]
        public async Task AddProduct_Null_ReturnsBadRequestWithoutCallingService()
        {
            var result = await _controller.AddProduct(null!, CancellationToken.None);

            Assert.IsType<BadRequestObjectResult>(result);
            _service.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task AddProduct_ServiceThrows_LetsExceptionBubbleUp()
        {
            // Le contrôleur ne fait pas de try/catch : c'est GlobalExceptionHandler qui produit le 400
            // (vérifié dans ProductApiTests et GlobalExceptionHandlerTests).
            _service.Setup(s => s.AddProductAsync(It.IsAny<CreateProductDto>(), It.IsAny<CancellationToken>()))
                    .ThrowsAsync(new ProductNameRequiredException());

            await Assert.ThrowsAsync<ProductNameRequiredException>(
                () => _controller.AddProduct(new CreateProductDto("", 1m), CancellationToken.None));
        }

        // ---------- PUT /api/Products/{id} ----------

        [Fact]
        public async Task UpdateProduct_Existing_ReturnsOk()
        {
            _service.Setup(s => s.UpdateProductAsync(5, It.IsAny<UpdateProductDto>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(true);

            var result = await _controller.UpdateProduct(5, new UpdateProductDto(5, "Après", 2m), CancellationToken.None);

            Assert.IsType<OkResult>(result);
        }

        [Fact]
        public async Task UpdateProduct_Unknown_ReturnsNotFound()
        {
            _service.Setup(s => s.UpdateProductAsync(42, It.IsAny<UpdateProductDto>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(false);

            var result = await _controller.UpdateProduct(42, new UpdateProductDto(42, "X", 1m), CancellationToken.None);

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task UpdateProduct_PassesRouteIdToService()
        {
            var dto = new UpdateProductDto(999, "Après", 2m);

            await _controller.UpdateProduct(5, dto, CancellationToken.None);

            _service.Verify(s => s.UpdateProductAsync(5, dto, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateProduct_Null_ReturnsBadRequestWithoutCallingService()
        {
            var result = await _controller.UpdateProduct(5, null!, CancellationToken.None);

            Assert.IsType<BadRequestObjectResult>(result);
            _service.VerifyNoOtherCalls();
        }

        // ---------- DELETE /api/Products/{id} ----------

        [Fact]
        public async Task DeleteProduct_Existing_ReturnsOk()
        {
            _service.Setup(s => s.DeleteProductAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.IsType<OkResult>(await _controller.DeleteProduct(3, CancellationToken.None));
        }

        [Fact]
        public async Task DeleteProduct_Unknown_ReturnsNotFound()
        {
            _service.Setup(s => s.DeleteProductAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            Assert.IsType<NotFoundObjectResult>(await _controller.DeleteProduct(42, CancellationToken.None));
        }

        // ---------- Transverse ----------

        [Fact]
        public async Task CancellationToken_IsPropagatedToService()
        {
            using var cts = new CancellationTokenSource();
            _service.Setup(s => s.GetAllProductsAsync(cts.Token)).ReturnsAsync([]);

            await _controller.GetAllProducts(cts.Token);

            _service.Verify(s => s.GetAllProductsAsync(cts.Token), Times.Once);
        }
    }
}

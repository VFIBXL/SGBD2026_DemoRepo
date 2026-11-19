namespace Sample.Application
{
    /// <summary>
    /// Cas d'utilisation sur les produits, tels que les voit l'API.
    /// Défini dans Application, à côté de son implémentation : c'est l'API (le consommateur)
    /// qui en dépend, et Application ne dépend toujours que du Domain.
    /// L'interface permet notamment de mocker le service dans les tests du contrôleur.
    /// </summary>
    public interface IProductService
    {
        Task<IEnumerable<ProductDto>> GetAllProductsAsync(CancellationToken ct = default);
        Task<ProductDto?> GetProductByIdAsync(int productId, CancellationToken ct = default);
        Task<int> AddProductAsync(CreateProductDto productDto, CancellationToken ct = default);
        Task<bool> UpdateProductAsync(int productId, UpdateProductDto productDto, CancellationToken ct = default);
        Task<bool> DeleteProductAsync(int productId, CancellationToken ct = default);
    }
}

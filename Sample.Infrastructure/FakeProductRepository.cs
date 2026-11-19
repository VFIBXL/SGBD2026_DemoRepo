using Sample.Application;
using Sample.Domain;
using System;
using System.Collections.Generic;
using System.Text;

namespace Sample.Infrastructure
{
    public class FakeProductRepository : IProductRepository
    {
        public Task<int> AddProductAsync(Product product, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        public Task<bool> DeleteProductAsync(int productId, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        public Task<IEnumerable<Product>> GetAllProductsAsync(CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        public Task<Product?> GetProductByIdAsync(int productId, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        public Task<bool> UpdateProductAsync(Product product, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }
    }
}

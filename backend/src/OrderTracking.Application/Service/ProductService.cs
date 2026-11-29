using OrderTracking.Application.Interface;
using OrderTracking.Domain;
using OrderTracking.Infrastructure.Interface;

namespace OrderTracking.Application.Service
{
    public class ProductService : IProductService
    {
        private readonly IProductRepository _productRepository;

        public ProductService(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        public async Task<List<Product>> GetProductsAsync(CancellationToken ct = default)
        {
            var products = await _productRepository.GetAllAsync(ct);
            return products.ToList();
        }

        public async Task<Dictionary<string, Product>> GetProductsBySkusAsync(IEnumerable<string> skus, CancellationToken ct = default)
        {
            var products = await _productRepository.GetBySkusAsync(skus, ct);
            return products;
        }
    }
}

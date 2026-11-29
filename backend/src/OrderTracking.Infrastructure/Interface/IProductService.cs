using OrderTracking.Domain;

namespace OrderTracking.Infrastructure.Interface
{
    public interface IProductService
    {
        Task<List<Product>> GetProductsAsync(CancellationToken ct = default);
        Task<Dictionary<string, Product>> GetProductsBySkusAsync(IEnumerable<string> skus, CancellationToken ct = default);
    }
}

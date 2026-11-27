using OrderTracking.Domain;

namespace OrderTracking.Application;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct = default);
    Task<Dictionary<string, Product>> GetBySkusAsync(IEnumerable<string> skus, CancellationToken ct = default);
}
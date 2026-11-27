using Microsoft.EntityFrameworkCore;
using OrderTracking.Application.Interface;
using OrderTracking.Domain;

namespace OrderTracking.Infrastructure;

public class EfProductRepository : IProductRepository
{
    private readonly OrderDbContext _db;

    public EfProductRepository(OrderDbContext db) => _db = db;

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

    public async Task<Dictionary<string, Product>> GetBySkusAsync(IEnumerable<string> skus, CancellationToken ct = default)
    {
        var skuSet = skus.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var products = await _db.Products
            .AsNoTracking()
            .Where(p => skuSet.Contains(p.Sku))
            .ToListAsync(ct);

        return products.ToDictionary(p => p.Sku, StringComparer.OrdinalIgnoreCase);
    }
}
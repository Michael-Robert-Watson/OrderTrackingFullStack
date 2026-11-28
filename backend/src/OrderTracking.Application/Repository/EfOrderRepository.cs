using Microsoft.EntityFrameworkCore;
using OrderTracking.Application.Interface;
using OrderTracking.Domain;

namespace OrderTracking.Infrastructure;

public class EfOrderRepository : IOrderRepository
{
    private readonly OrderDbContext _db;

    public EfOrderRepository(OrderDbContext db) => _db = db;

    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.Orders.Include(c=>c.Customer).FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<Order?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default) =>
        await _db.Orders.FirstOrDefaultAsync(
            o => EF.Property<string>(o, "IdempotencyKey") == idempotencyKey, ct);

    public async Task<IReadOnlyList<Order>> ListRecentAsync(int limit = 25, CancellationToken ct = default)
    {
        var orders = await _db.Orders.AsNoTracking().ToListAsync(ct);
        return orders
            .OrderByDescending(o => o.CreatedAt)
            .Take(limit)
            .ToList();
    }

    public async Task AddAsync(Order order, string? idempotencyKey = null, CancellationToken ct = default)
    {
        await _db.Orders.AddAsync(order, ct);
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            _db.Entry(order).Property("IdempotencyKey").CurrentValue = idempotencyKey;
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Order order, CancellationToken ct = default)
    {
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Order>> GetRecentOrdersAsync(int count = 20, CancellationToken ct = default)
    {
        return await _db.Orders
            .OrderByDescending(o => o.CreatedAt)
            .Include(c => c.Customer)
            .AsNoTracking()
            .Take(count)
            .ToListAsync(ct);
    }
}

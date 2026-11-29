using OrderTracking.Domain;

namespace OrderTracking.Application.Interface;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Order?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default);
    Task<IReadOnlyList<Order>> GetRecentOrdersAsync(int count = 20, CancellationToken ct = default);
    Task AddAsync(Order order, string? idempotencyKey = null, CancellationToken ct = default);
    Task UpdateAsync(Order order, CancellationToken ct = default);
}

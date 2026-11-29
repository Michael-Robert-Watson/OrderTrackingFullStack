using OrderTracking.Domain;
using OrderTracking.Infrastructure.Dto;

namespace OrderTracking.Infrastructure.Interface
{
    public interface IOrderService
    {
        Task<Order> AdvanceOrderStatusAsync(Guid orderId, UpdateStatusRequest request, CancellationToken ct = default);
        Task<Customer> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken ct = default);
        Task<IReadOnlyList<Order>> GetRecentOrdersAsync(int count = 20, CancellationToken ct = default);
        Task<Order?> GetTrackingAsync(Guid orderId, CancellationToken ct = default);
        Task<Order> IntakeOrderAsync(CreateOrderRequest request, CancellationToken ct = default);
        Task<IReadOnlyList<Customer>> SearchCustomersAsync(string? search, CancellationToken ct = default);
    }
}

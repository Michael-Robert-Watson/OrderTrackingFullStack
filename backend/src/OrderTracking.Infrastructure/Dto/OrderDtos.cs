using OrderTracking.Domain;

namespace OrderTracking.Infrastructure.Dto;

public record CreateOrderItemDto(string Sku, string ProductName, int Quantity, decimal UnitPrice);
public record CreateOrderRequest(
    Guid CustomerId,
    string Currency,
    string? Notes,
    string? IdempotencyKey,
    List<CreateOrderItemDto> Items);
public record UpdateStatusRequest(OrderStatus NewStatus, string? Notes);
public record CreateCustomerRequest(string Name, string Email);
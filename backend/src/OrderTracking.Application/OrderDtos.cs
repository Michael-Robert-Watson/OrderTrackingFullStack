using OrderTracking.Domain;

namespace OrderTracking.Application;

public record CreateOrderItemDto(string Sku, string ProductName, int Quantity, decimal UnitPrice);
public record CreateOrderRequest(string CustomerReference, string? IdempotencyKey, List<CreateOrderItemDto> Items);
public record UpdateStatusRequest(OrderStatus NewStatus, string? Notes);

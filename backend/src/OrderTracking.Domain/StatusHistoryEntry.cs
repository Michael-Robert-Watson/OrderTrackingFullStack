namespace OrderTracking.Domain;

public record StatusHistoryEntry(OrderStatus Status, DateTimeOffset ChangedAt, string? Notes);

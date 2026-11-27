namespace OrderTracking.Domain;

public enum OrderStatus
{
    Created = 1,
    Validated = 2,
    Processing = 3,
    Shipped = 4,
    Delivered = 5,
    Cancelled = 6
}

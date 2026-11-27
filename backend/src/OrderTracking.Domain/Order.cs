namespace OrderTracking.Domain;

public class Order
{
    private readonly List<OrderItem> _items = new();
    private readonly List<StatusHistoryEntry> _history = new();

    public Guid Id { get; private set; }
    public string CustomerReference { get; private set; } = string.Empty;
    public OrderStatus CurrentStatus { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<StatusHistoryEntry> History => _history.AsReadOnly();
    public decimal TotalAmount => _items.Sum(i => i.LineTotal);

    private Order() { }

    public Order(string customerReference, IEnumerable<OrderItem> items)
    {
        if (string.IsNullOrWhiteSpace(customerReference))
            throw new ArgumentException("Customer reference is required.", nameof(customerReference));

        var itemList = items?.ToList() ?? throw new ArgumentNullException(nameof(items));
        if (!itemList.Any())
            throw new InvalidOperationException("An order must contain at least one item.");

        Id = Guid.NewGuid();
        CustomerReference = customerReference.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
        _items.AddRange(itemList);

        TransitionTo(OrderStatus.Created, "Order intake received.");
    }

    public void UpdateStatus(OrderStatus nextStatus, string? notes = null)
    {
        if (!IsValidTransition(CurrentStatus, nextStatus))
        {
            throw new InvalidOperationException(
                $"Cannot transition order from {CurrentStatus} to {nextStatus}.");
        }

        TransitionTo(nextStatus, notes);
    }

    private void TransitionTo(OrderStatus status, string? notes)
    {
        CurrentStatus = status;
        _history.Add(new StatusHistoryEntry(status, DateTimeOffset.UtcNow, notes));
    }

    public static bool IsValidTransition(OrderStatus current, OrderStatus next) => (current, next) switch
    {
        (OrderStatus.Created, OrderStatus.Validated) => true,
        (OrderStatus.Created, OrderStatus.Cancelled) => true,
        (OrderStatus.Validated, OrderStatus.Processing) => true,
        (OrderStatus.Validated, OrderStatus.Cancelled) => true,
        (OrderStatus.Processing, OrderStatus.Shipped) => true,
        (OrderStatus.Shipped, OrderStatus.Delivered) => true,
        _ => false
    };
}

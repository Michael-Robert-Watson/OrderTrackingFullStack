namespace OrderTracking.Domain;

public class Order
{
    private readonly List<OrderItem> _items = new();
    private readonly List<StatusHistoryEntry> _history = new();

    public Guid Id { get; }
    public string Currency { get; }
    public string? Notes { get; }
    public OrderStatus CurrentStatus { get; private set; }
    public DateTime CreatedAt { get; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<StatusHistoryEntry> History => _history.AsReadOnly();
    public decimal TotalAmount => _items.Sum(i => i.LineTotal);

    private Order() { } // Required by EF Core

    public Guid CustomerId { get; private set; }
    public Customer? Customer { get; private set; }

    public Order(Guid customerId, string currency, string? notes, IEnumerable<OrderItem> items)
    {
        if (customerId == Guid.Empty)
            throw new ArgumentException("A valid customer must be selected.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new ArgumentException("A valid 3-letter ISO currency code is required.", nameof(currency));

        var itemList = items?.ToList() ?? throw new ArgumentNullException(nameof(items));
        if (!itemList.Any())
            throw new InvalidOperationException("An order must contain at least one item.");

        Id = Guid.NewGuid();
        CustomerId = customerId;
        Currency = currency.Trim().ToUpperInvariant();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        CreatedAt = DateTime.UtcNow;
        _items.AddRange(itemList);

        TransitionTo(OrderStatus.Created, Notes ?? "Order intake received.");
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

using OrderTracking.Domain;

namespace OrderTracking.Application;

public class OrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly ICustomerRepository _customerRepository;

    public OrderService(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        ICustomerRepository customerRepository)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _customerRepository = customerRepository;
    }

    public async Task<IReadOnlyList<Customer>> SearchCustomersAsync(string? search, CancellationToken ct = default) =>
        await _customerRepository.SearchAsync(search, 25, ct);

    public async Task<Customer> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken ct = default)
    {
        var existing = await _customerRepository.GetByEmailAsync(request.Email, ct);
        if (existing is not null)
            throw new InvalidOperationException($"A customer with email '{request.Email}' already exists.");

        var customer = new Customer(request.Name, request.Email);
        await _customerRepository.AddAsync(customer, ct);
        return customer;
    }

    public async Task<Order> IntakeOrderAsync(CreateOrderRequest request, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existing = await _orderRepository.GetByIdempotencyKeyAsync(request.IdempotencyKey, ct);
            if (existing is not null) return existing;
        }

        var customer = await _customerRepository.GetByIdAsync(request.CustomerId, ct)
            ?? throw new KeyNotFoundException($"Customer {request.CustomerId} not found.");

        if (request.Items is null || request.Items.Count == 0)
            throw new InvalidOperationException("An order must contain at least one item.");

        var normalizedSkus = request.Items
            .Select(i => i.Sku.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        var catalog = await _productRepository.GetBySkusAsync(normalizedSkus, ct);

        var domainItems = request.Items.Select(i =>
        {
            var key = i.Sku.Trim().ToUpperInvariant();
            if (!catalog.TryGetValue(key, out var product))
                throw new ArgumentException($"Unknown product SKU: {i.Sku}");

            return new OrderItem(product.Sku, product.Name, i.Quantity, product.UnitPrice);
        });

        var order = new Order(customer.Id, request.Currency, request.Notes, domainItems);
        await _orderRepository.AddAsync(order, request.IdempotencyKey, ct);

        return (await _orderRepository.GetByIdAsync(order.Id, ct))!;
    }

    public async Task<Order?> GetTrackingAsync(Guid orderId, CancellationToken ct = default) =>
        await _orderRepository.GetByIdAsync(orderId, ct);

    public async Task<Order> AdvanceOrderStatusAsync(Guid orderId, UpdateStatusRequest request, CancellationToken ct = default)
    {
        var order = await _orderRepository.GetByIdAsync(orderId, ct)
            ?? throw new KeyNotFoundException($"Order {orderId} not found.");

        order.UpdateStatus(request.NewStatus, request.Notes);
        await _orderRepository.UpdateAsync(order, ct);

        return order;
    }

    public async Task<IReadOnlyList<Order>> GetRecentOrdersAsync(int count = 20, CancellationToken ct = default)
    {
        var clampedCount = Math.Clamp(count, 1, 100);
        return await _orderRepository.GetRecentOrdersAsync(clampedCount, ct);
    }
}
using OrderTracking.Application.Interface;
using OrderTracking.Domain;
using OrderTracking.Infrastructure.Dto;
using OrderTracking.Infrastructure.Interface;

namespace OrderTracking.Application.Service;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductService _productService;
    private readonly ICustomerService _customerService;

    public OrderService(
        IOrderRepository orderRepository,
        IProductService productService,
        ICustomerService customerService)
    {
        _orderRepository = orderRepository;
        _productService = productService;
        _customerService = customerService;
    }

    public async Task<IReadOnlyList<Customer>> SearchCustomersAsync(string? search, CancellationToken ct = default) =>
        await _customerService.GetCustomers(search, 25);

    public async Task<Customer> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken ct = default)
    {
        var existing = await _customerService.GetCustomerByEmailAsync(request.Email, ct);
        if (existing is not null)
            throw new InvalidOperationException($"A customer with email '{request.Email}' already exists.");

        var customer = new Customer(request.Name, request.Email);
        await _customerService.CreateCustomerAsync(request, ct);
        return customer;
    }

    public async Task<Order> IntakeOrderAsync(CreateOrderRequest request, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existing = await _orderRepository.GetByIdempotencyKeyAsync(request.IdempotencyKey, ct);
            if (existing is not null) return existing;
        }

        var customer = await _customerService.GetCustomerByIdAsync(request.CustomerId, ct)
            ?? throw new KeyNotFoundException($"Customer {request.CustomerId} not found.");

        if (request.Items is null || request.Items.Count == 0)
            throw new InvalidOperationException("An order must contain at least one item.");

        var normalizedSkus = request.Items
            .Select(i => i.Sku.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        var catalog = await _productService.GetProductsBySkusAsync(normalizedSkus, ct);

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
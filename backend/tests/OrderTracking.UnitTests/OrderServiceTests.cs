using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using OrderTracking.Application;
using OrderTracking.Application.Interface;
using OrderTracking.Application.Service;
using OrderTracking.Domain;
using OrderTracking.Infrastructure.Dto;
using OrderTracking.Infrastructure.Interface;
using Xunit;

namespace OrderTracking.UnitTests;

public class OrderServiceTests
{
    [Fact]
    public async Task SearchCustomersAsync_ReturnsCustomersUsingDefaultLimit()
    {
        // Assign
        var customer = new Customer("Jane Doe", "jane@example.com");
        var customerRepository = NSubstitute.Substitute.For<ICustomerRepository>();
        customerRepository.SearchAsync("jane", 25, default).Returns(new[] { customer });
        var customerService = new CustomerService(customerRepository);
        var orderService = new OrderService(
            NSubstitute.Substitute.For<IOrderRepository>(),
            NSubstitute.Substitute.For<IProductService>(),
            customerService);

        // Act
        var result = await orderService.SearchCustomersAsync("jane");

        // Assert
        Assert.Single(result);
        Assert.Same(customer, result[0]);
    }

    [Fact]
    public async Task CreateCustomerAsync_WhenEmailDoesNotExist_AddsAndReturnsCustomer()
    {
        // Assign
        try
        {

            var customerRepository = Substitute.For<ICustomerRepository>();
            var productRepository = Substitute.For<IProductRepository>();
            var services = new ServiceCollection();
            services.AddTransient<ICustomerRepository>(_ => customerRepository);
            services.AddTransient<IProductRepository>(_ => productRepository);
            var productService = Substitute.For<IProductService>();
            var customerService = new CustomerService(customerRepository);
            var service = new OrderService(
                NSubstitute.Substitute.For<IOrderRepository>(),
                productService,
                customerService);
            var request = new CreateCustomerRequest("Jane Doe", "JANE@example.com");

            // Act
            var result = await service.CreateCustomerAsync(request);

            // Assert
            Assert.Equal("jane@example.com", result.Email);
        .
}
        catch (Exception ex)
        {

            throw;
        }

    }

    [Fact]
    public async Task CreateCustomerAsync_WhenEmailExists_ThrowsInvalidOperationException()
    {
        // Assign
        var existingCustomer = new Customer("Jane Doe", "jane@example.com");
        var customerRepository = new FakeCustomerRepository
        {
            CustomerByEmail = existingCustomer
        };
        var service = CreateService(customerRepository: customerRepository);
        var request = new CreateCustomerRequest("Another Customer", "jane@example.com");

        // Act
        var action = () => service.CreateCustomerAsync(request);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(action);
        Assert.Null(customerRepository.AddedCustomer);
    }

    [Fact]
    public async Task IntakeOrderAsync_WithValidRequest_CreatesAndReturnsOrder()
    {
        // Assign
        var customer = new Customer("Jane Doe", "jane@example.com");
        var customerRepository = new FakeCustomerRepository
        {
            CustomerById = customer
        };
        var productRepository = new FakeProductRepository();
        productRepository.Products["SKU-001"] = new Product("SKU-001", "Subscription", 100m);

        var orderRepository = new FakeOrderRepository();
        var productService = new ProductService(productRepository);
        var service = new OrderService(orderRepository, productService, new CustomerService(customerRepository));
        var request = new CreateOrderRequest(
            customer.Id,
            "usd",
            "Test order",
            "idempotency-key",
            new List<CreateOrderItemDto>
            {
                new(" sku-001 ", "Ignored name", 2, 999m)
            });

        // Act
        var result = await service.IntakeOrderAsync(request);

        // Assert
        Assert.Same(result, orderRepository.StoredOrder);
        Assert.Equal(customer.Id, result.CustomerId);
        Assert.Equal("USD", result.Currency);
        Assert.Equal(200m, result.TotalAmount);
        Assert.Equal("SKU-001", result.Items.Single().Sku);
        Assert.Equal("idempotency-key", orderRepository.AddedIdempotencyKey);
        Assert.Equal(new[] { "SKU-001" }, productRepository.RequestedSkus);
    }

    [Fact]
    public async Task IntakeOrderAsync_WithExistingIdempotencyKey_ReturnsExistingOrder()
    {
        // Assign
        var existingOrder = CreateOrder();
        var orderRepository = new FakeOrderRepository
        {
            OrderByIdempotencyKey = existingOrder
        };
        var service = CreateService(orderRepository: orderRepository);
        var request = new CreateOrderRequest(
            existingOrder.CustomerId,
            "USD",
            null,
            "existing-key",
            new List<CreateOrderItemDto>());

        // Act
        var result = await service.IntakeOrderAsync(request);

        // Assert
        Assert.Same(existingOrder, result);
        Assert.Null(orderRepository.StoredOrder);
    }

    [Fact]
    public async Task IntakeOrderAsync_WhenCustomerDoesNotExist_ThrowsKeyNotFoundException()
    {
        // Assign
        var service = CreateService();
        var request = new CreateOrderRequest(
            Guid.NewGuid(),
            "USD",
            null,
            null,
            new List<CreateOrderItemDto>
            {
                new("SKU-001", "Subscription", 1, 100m)
            });

        // Act
        var action = () => service.IntakeOrderAsync(request);

        // Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(action);
    }

    [Fact]
    public async Task IntakeOrderAsync_WithNoItems_ThrowsInvalidOperationException()
    {
        // Assign
        var customer = new Customer("Jane Doe", "jane@example.com");
        var customerRepository = new FakeCustomerRepository
        {
            CustomerById = customer
        };
        var service = CreateService(customerRepository: customerRepository);
        var request = new CreateOrderRequest(
            customer.Id,
            "USD",
            null,
            null,
            new List<CreateOrderItemDto>());

        // Act
        var action = () => service.IntakeOrderAsync(request);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(action);
    }

    [Fact]
    public async Task IntakeOrderAsync_WithUnknownSku_ThrowsArgumentException()
    {
        // Assign
        var customer = new Customer("Jane Doe", "jane@example.com");
        var customerRepository = new FakeCustomerRepository
        {
            CustomerById = customer
        };
        var service = CreateService(customerRepository: customerRepository);
        var request = new CreateOrderRequest(
            customer.Id,
            "USD",
            null,
            null,
            new List<CreateOrderItemDto>
            {
                new("UNKNOWN", "Unknown product", 1, 10m)
            });

        // Act
        var action = () => service.IntakeOrderAsync(request);

        // Assert
        await Assert.ThrowsAsync<ArgumentException>(action);
    }

    [Fact]
    public async Task GetTrackingAsync_ReturnsOrderFromRepository()
    {
        // Assign
        var order = CreateOrder();
        var orderRepository = new FakeOrderRepository
        {
            OrderById = order
        };
        var service = CreateService(orderRepository: orderRepository);

        // Act
        var result = await service.GetTrackingAsync(order.Id);

        // Assert
        Assert.Same(order, result);
        Assert.Equal(order.Id, orderRepository.RequestedOrderId);
    }

    [Fact]
    public async Task AdvanceOrderStatusAsync_UpdatesAndReturnsOrder()
    {
        // Assign
        var order = CreateOrder();
        var orderRepository = new FakeOrderRepository
        {
            OrderById = order
        };
        var service = CreateService(orderRepository: orderRepository);
        var request = new UpdateStatusRequest(OrderStatus.Validated, "Validated successfully");

        // Act
        var result = await service.AdvanceOrderStatusAsync(order.Id, request);

        // Assert
        Assert.Same(order, result);
        Assert.Equal(OrderStatus.Validated, result.CurrentStatus);
        Assert.Same(order, orderRepository.UpdatedOrder);
    }

    [Fact]
    public async Task AdvanceOrderStatusAsync_WhenOrderDoesNotExist_ThrowsKeyNotFoundException()
    {
        // Assign
        var service = CreateService();
        var request = new UpdateStatusRequest(OrderStatus.Validated, null);

        // Act
        var action = () => service.AdvanceOrderStatusAsync(Guid.NewGuid(), request);

        // Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(action);
    }

    [Fact]
    public async Task GetRecentOrdersAsync_ClampsCountToMinimum()
    {
        // Assign
        var orderRepository = new FakeOrderRepository();
        var service = CreateService(orderRepository: orderRepository);

        // Act
        await service.GetRecentOrdersAsync(0);

        // Assert
        Assert.Equal(1, orderRepository.RecentOrderCount);
    }

    [Fact]
    public async Task GetRecentOrdersAsync_ClampsCountToMaximum()
    {
        // Assign
        var orderRepository = new FakeOrderRepository();
        var service = CreateService(orderRepository: orderRepository);

        // Act
        await service.GetRecentOrdersAsync(101);

        // Assert
        Assert.Equal(100, orderRepository.RecentOrderCount);
    }

    private static OrderService CreateService(
        FakeOrderRepository? orderRepository = null,
        ProductService? productService = null,
        FakeCustomerRepository? customerRepository = null)
    {
        return new OrderService(
            orderRepository ?? new FakeOrderRepository(),
            productService ?? new ProductService(new FakeProductRepository()),
            new CustomerService(customerRepository ?? new FakeCustomerRepository()));
    }

    private static Order CreateOrder()
    {
        var customerId = Guid.NewGuid();

        return new Order(
            customerId,
            "USD",
            null,
            new[]
            {
                new OrderItem("SKU-001", "Subscription", 1, 100m)
            });
    }

    private sealed class FakeOrderRepository : IOrderRepository
    {
        public Order? OrderById { get; set; }
        public Order? OrderByIdempotencyKey { get; set; }
        public Order? StoredOrder { get; private set; }
        public Order? UpdatedOrder { get; private set; }
        public string? AddedIdempotencyKey { get; private set; }
        public Guid RequestedOrderId { get; private set; }
        public int RecentOrderCount { get; private set; }

        public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            RequestedOrderId = id;
            return Task.FromResult(OrderById ?? StoredOrder);
        }

        public Task<Order?> GetByIdempotencyKeyAsync(
            string idempotencyKey,
            CancellationToken ct = default)
        {
            return Task.FromResult(OrderByIdempotencyKey);
        }

        public Task<IReadOnlyList<Order>> GetRecentOrdersAsync(
            int count = 20,
            CancellationToken ct = default)
        {
            RecentOrderCount = count;
            return Task.FromResult<IReadOnlyList<Order>>(Array.Empty<Order>());
        }

        public Task AddAsync(
            Order order,
            string? idempotencyKey = null,
            CancellationToken ct = default)
        {
            StoredOrder = order;
            AddedIdempotencyKey = idempotencyKey;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Order order, CancellationToken ct = default)
        {
            UpdatedOrder = order;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeProductRepository : IProductRepository
    {
        public Dictionary<string, Product> Products { get; } = new();
        public IReadOnlyList<string> RequestedSkus { get; private set; } = Array.Empty<string>();

        public Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct = default)
        {
            return Task.FromResult<IReadOnlyList<Product>>(Products.Values.ToList());
        }

        public Task<Dictionary<string, Product>> GetBySkusAsync(
            IEnumerable<string> skus,
            CancellationToken ct = default)
        {
            RequestedSkus = skus.ToList();

            var result = RequestedSkus
                .Where(Products.ContainsKey)
                .ToDictionary(sku => sku, sku => Products[sku]);

            return Task.FromResult(result);
        }
    }

    private sealed class FakeCustomerRepository : ICustomerRepository
    {
        public Customer? CustomerById { get; set; }
        public Customer? CustomerByEmail { get; set; }
        public IReadOnlyList<Customer> SearchResult { get; set; } = Array.Empty<Customer>();
        public Customer? AddedCustomer { get; private set; }
        public string? SearchTerm { get; private set; }
        public int SearchLimit { get; private set; }

        public Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            return Task.FromResult(CustomerById);
        }

        public Task<Customer?> GetByEmailAsync(
            string email,
            CancellationToken ct = default)
        {
            return Task.FromResult(CustomerByEmail);
        }

        public Task<IReadOnlyList<Customer>> SearchAsync(
            string? searchTerm,
            int limit = 25,
            CancellationToken ct = default)
        {
            SearchTerm = searchTerm;
            SearchLimit = limit;
            return Task.FromResult(SearchResult);
        }

        public Task AddAsync(Customer customer, CancellationToken ct = default)
        {
            AddedCustomer = customer;
            return Task.CompletedTask;
        }
    }
}
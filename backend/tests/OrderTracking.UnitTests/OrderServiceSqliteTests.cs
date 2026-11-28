using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using OrderTracking.Application;
using OrderTracking.Application.Interface;
using OrderTracking.Application.Repository;
using OrderTracking.Application.Service;
using OrderTracking.Domain;
using OrderTracking.Infrastructure;
using OrderTracking.Infrastructure.Dto;
using OrderTracking.Infrastructure.Interface;
using Xunit;

namespace OrderTracking.UnitTests;

public class OrderServiceSqliteTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly OrderDbContext _dbContext;
    private readonly OrderService _service;
    private IOrderRepository _repo;
    private const string Notes = "notes";
    private const string Currency = "ZAR";

    public OrderServiceSqliteTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new OrderDbContext(options);
        _dbContext.Database.EnsureCreated();

        _repo = Substitute.For<IOrderRepository>();// new EfOrderRepository(_dbContext);
        var productService = Substitute.For<IProductService>();// new ProductService(new EfProductRepository(_dbContext));
        Dictionary<string, Product> returnThis = new()
                    {
                        { "SKU-A", new Product("SKU-A", "Lexis+ Access", 250m) }
                    };
        productService.GetProductsBySkusAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(returnThis);
        var customerRepo = new EfCustomerRepository(_dbContext);
        var customerService = Substitute.For<ICustomerService>();
        customerService.GetCustomerByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(new Customer("Jane Doe", "jane.doe@example.com"));
        _service = new OrderService(_repo, productService, customerService);
    }

    [Fact]
    public async Task IntakeOrder_WithDuplicateIdempotencyKey_ReturnsOriginalOrder()
    {
        Guid customerId = Guid.NewGuid();
        List<CreateOrderItemDto> items = new() { new("SKU-A", "Lexis+ Access", 1, 250m) };
        var req = new CreateOrderRequest(
            customerId, Currency, Notes,
            "idem-key-123",
            items);

        _repo.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(new Order(customerId, Currency, Notes, new List<OrderItem>() { new OrderItem(items[0].Sku, items[0].ProductName, items[0].Quantity, items[0].UnitPrice ) }));

        var first = await _service.IntakeOrderAsync(req);
        var second = await _service.IntakeOrderAsync(req);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first, second);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }
}

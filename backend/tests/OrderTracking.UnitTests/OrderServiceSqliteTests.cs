using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using OrderTracking.Application;
using OrderTracking.Application.Repository;
using OrderTracking.Application.Service;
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

    public OrderServiceSqliteTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new OrderDbContext(options);
        _dbContext.Database.EnsureCreated();

        var repo = new EfOrderRepository(_dbContext);
        var productService = new ProductService(new EfProductRepository(_dbContext));
        var customerRepo = new EfCustomerRepository(_dbContext);
        var customerService = Substitute.For<ICustomerService>();
        _service = new OrderService(repo, productService, customerService);
    }

    [Fact]
    public async Task IntakeOrder_WithDuplicateIdempotencyKey_ReturnsOriginalOrder()
    {
        var req = new CreateOrderRequest(
            Guid.NewGuid(), string.Empty, string.Empty,
            "idem-key-123",
            new List<CreateOrderItemDto> { new("SKU-A", "Lexis+ Access", 1, 250m) });

        var first = await _service.IntakeOrderAsync(req);
        var second = await _service.IntakeOrderAsync(req);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(1, await _dbContext.Orders.CountAsync());
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }
}

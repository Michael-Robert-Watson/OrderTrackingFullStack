using OrderTracking.Domain;
using Xunit;

namespace OrderTracking.UnitTests;

public class OrderDomainTests
{
    [Fact]
    public void NewOrder_ShouldInitializeWithCreatedStatus_AndAuditEntry()
    {
        var items = new[] { new OrderItem("SKU-001", "Lexis+ Legal Research", 2, 150m) };
        var order = new Order(Guid.NewGuid(), string.Empty, string.Empty, items);

        Assert.Equal(OrderStatus.Created, order.CurrentStatus);
        Assert.Equal(300m, order.TotalAmount);
        Assert.Single(order.History);
    }

    [Fact]
    public void UpdateStatus_InvalidTransition_ThrowsInvalidOperationException()
    {
        var items = new[] { new OrderItem("SKU-001", "Subscription", 1, 100m) };
        var order = new Order(Guid.NewGuid(), string.Empty, string.Empty, items);

        Assert.Throws<InvalidOperationException>(() => order.UpdateStatus(OrderStatus.Delivered));
    }

    [Fact]
    public void UpdateStatus_ValidLifecycle_RecordsFullAuditTrail()
    {
        var items = new[] { new OrderItem("SKU-001", "Subscription", 1, 100m) };
        var order = new Order(Guid.NewGuid(), string.Empty, string.Empty, items);

        order.UpdateStatus(OrderStatus.Validated, "Payment cleared");
        order.UpdateStatus(OrderStatus.Processing, "Provisioning account");

        Assert.Equal(OrderStatus.Processing, order.CurrentStatus);
        Assert.Equal(3, order.History.Count);
    }
}

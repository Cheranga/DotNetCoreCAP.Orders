using Microsoft.EntityFrameworkCore;
using Orders.Api.Models;
using Orders.Api.Persistence;

namespace Orders.Tests.Messaging;

public sealed class OrderStatusTransitionsTests
{
    [Theory]
    [InlineData(OrderStatus.Created, OrderStatus.AwaitingStock, true)]
    [InlineData(OrderStatus.AwaitingStock, OrderStatus.AwaitingStock, false)]
    [InlineData(OrderStatus.Fulfilled, OrderStatus.AwaitingStock, false)]
    [InlineData(OrderStatus.Rejected, OrderStatus.AwaitingStock, false)]
    [InlineData(OrderStatus.Created, OrderStatus.Fulfilled, true)]
    [InlineData(OrderStatus.AwaitingStock, OrderStatus.Fulfilled, true)]
    [InlineData(OrderStatus.Fulfilled, OrderStatus.Fulfilled, false)]
    [InlineData(OrderStatus.Rejected, OrderStatus.Fulfilled, false)]
    [InlineData(OrderStatus.Created, OrderStatus.Rejected, true)]
    [InlineData(OrderStatus.AwaitingStock, OrderStatus.Rejected, true)]
    [InlineData(OrderStatus.Fulfilled, OrderStatus.Rejected, false)]
    [InlineData(OrderStatus.Rejected, OrderStatus.Rejected, false)]
    public void CanApply_AllowsOnlyExpectedTransitions(OrderStatus current, OrderStatus target, bool expected)
    {
        var order = new Order { CustomerId = "customer", Status = current };

        Assert.Equal(expected, OrderStatusTransitions.CanApply(target).Compile()(order));
    }

    [Fact]
    public void CanApply_RejectsCreatedAsAnInventoryUpdate()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => OrderStatusTransitions.CanApply(OrderStatus.Created));
    }

    [Theory]
    [InlineData(OrderStatus.AwaitingStock)]
    [InlineData(OrderStatus.Fulfilled)]
    [InlineData(OrderStatus.Rejected)]
    public void CanApply_TranslatesToSqlServer(OrderStatus target)
    {
        var options = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseSqlServer("Server=localhost;Database=Orders;Integrated Security=true;TrustServerCertificate=true")
            .Options;
        using var db = new OrdersDbContext(options);

        var sql = db.Orders.Where(OrderStatusTransitions.CanApply(target)).ToQueryString();

        Assert.Contains("WHERE", sql);
        Assert.Contains("Created", sql);
        if (target != OrderStatus.AwaitingStock)
            Assert.Contains("AwaitingStock", sql);
    }
}

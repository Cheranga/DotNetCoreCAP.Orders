using Orders.Contracts.V1;
using Orders.Inventory.Service.Messaging;

namespace Orders.Tests.Messaging;

public sealed class InventoryDecisionTests
{
    [Theory]
    [InlineData(true, InventoryOutcome.Fulfilled)]
    [InlineData(false, InventoryOutcome.AwaitingStock)]
    public void Decide_EligibleOrder_UsesSimulatedAvailability(bool available, InventoryOutcome expected)
    {
        var items = new[] { new OrderItem("ITEM-000001", 10) };

        Assert.Equal(expected, InventoryDecision.Decide(items, available));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Decide_OrderExceedingLimit_IsAlwaysRejected(bool available)
    {
        var items = new[] { new OrderItem("ITEM-000001", 1), new OrderItem("ITEM-000002", 11) };

        Assert.Equal(InventoryOutcome.Rejected, InventoryDecision.Decide(items, available));
    }
}

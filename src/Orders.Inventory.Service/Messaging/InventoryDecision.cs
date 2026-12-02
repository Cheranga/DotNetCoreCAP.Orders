using Orders.Contracts.V1;

namespace Orders.Inventory.Service.Messaging;

/// <summary>Possible outcomes of the demo inventory decision.</summary>
public enum InventoryOutcome
{
    /// <summary>The order exceeds the demo quantity limit.</summary>
    Rejected,
    /// <summary>The order can be reserved.</summary>
    Fulfilled,
    /// <summary>The order requires simulated replenishment.</summary>
    AwaitingStock
}

/// <summary>Applies the quantity rule and simulated availability decision to an order.</summary>
public static class InventoryDecision
{
    /// <summary>Chooses the outcome for validated order lines.</summary>
    /// <param name="items">The validated order lines.</param>
    /// <param name="stockAvailable">The simulated stock availability.</param>
    /// <returns>The inventory outcome.</returns>
    public static InventoryOutcome Decide(IReadOnlyList<OrderItem> items, bool stockAvailable) =>
        items.Any(item => item.Quantity > 10)
            ? InventoryOutcome.Rejected
            : stockAvailable ? InventoryOutcome.Fulfilled : InventoryOutcome.AwaitingStock;
}

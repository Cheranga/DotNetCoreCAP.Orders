using System.Linq.Expressions;

namespace Orders.Api.Models;

/// <summary>Defines which current order states can receive an inventory status update.</summary>
public static class OrderStatusTransitions
{
    /// <summary>Builds a database-compatible predicate for a target status.</summary>
    /// <param name="target">The inventory status to apply.</param>
    /// <returns>A predicate matching orders that may transition to the target status.</returns>
    public static Expression<Func<Order, bool>> CanApply(OrderStatus target) => target switch
    {
        OrderStatus.AwaitingStock => order => order.Status == OrderStatus.Created,
        OrderStatus.Fulfilled or OrderStatus.Rejected =>
            order => order.Status == OrderStatus.Created || order.Status == OrderStatus.AwaitingStock,
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, "Invalid inventory status.")
    };
}

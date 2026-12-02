using DotNetCore.CAP;
using Microsoft.EntityFrameworkCore;
using Orders.Api.Models;
using Orders.Api.Persistence;
using Orders.Contracts.V1;

namespace Orders.Api.Messaging;

/// <summary>Applies inventory results without overwriting a terminal order status.</summary>
/// <param name="db">The orders database context.</param>
public sealed class OrderOutcomeSubscriber(OrdersDbContext db) : ICapSubscribe
{
    /// <summary>Marks an order as waiting for stock without changing a terminal status.</summary>
    /// <param name="message">The waiting event.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [CapSubscribe(OrderEventNames.AwaitingStock)]
    public Task AwaitingStockAsync(OrderAwaitingStock message, CancellationToken cancellationToken) =>
        ApplyAsync(message.OrderId, OrderStatus.AwaitingStock, null, cancellationToken);

    /// <summary>Marks an order fulfilled.</summary>
    /// <param name="message">The fulfillment event.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [CapSubscribe(OrderEventNames.Fulfilled)]
    public Task FulfilledAsync(OrderFulfilled message, CancellationToken cancellationToken) =>
        ApplyAsync(message.OrderId, OrderStatus.Fulfilled, null, cancellationToken);

    /// <summary>Marks an order rejected.</summary>
    /// <param name="message">The rejection event.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [CapSubscribe(OrderEventNames.Rejected)]
    public Task RejectedAsync(OrderRejected message, CancellationToken cancellationToken) =>
        ApplyAsync(message.OrderId, OrderStatus.Rejected, message.Reason, cancellationToken);

    private async Task ApplyAsync(Guid orderId, OrderStatus status, string? reason, CancellationToken cancellationToken)
    {
        var terminal = status != OrderStatus.AwaitingStock;
        DateTimeOffset? completedAt = terminal ? DateTimeOffset.UtcNow : null;
        var updated = await db.Orders.Where(x => x.Id == orderId)
            .Where(OrderStatusTransitions.CanApply(status))
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, status)
                .SetProperty(x => x.CompletedAtUtc, completedAt)
                .SetProperty(x => x.RejectionReason, reason), cancellationToken);
        if (updated == 0 && !await db.Orders.AnyAsync(x => x.Id == orderId, cancellationToken))
        {
            throw new InvalidOperationException($"Order {orderId} was not found for inventory outcome.");
        }
    }
}

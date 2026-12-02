using System.Text.RegularExpressions;
using DotNetCore.CAP;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Orders.Contracts.V1;
using Orders.Inventory.Service.Models;
using Orders.Inventory.Service.Persistence;

namespace Orders.Inventory.Service.Messaging;

/// <summary>Processes order submissions and publishes their inventory outcome.</summary>
/// <param name="db">The inventory database context.</param>
/// <param name="publisher">The CAP publisher.</param>
public sealed class OrderSubmittedSubscriber(InventoryDbContext db, ICapPublisher publisher) : ICapSubscribe
{
    /// <summary>Reserves all items or rejects the whole order.</summary>
    /// <param name="message">The submitted order event.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [CapSubscribe(OrderEventNames.Submitted)]
    public async Task HandleAsync(OrderSubmitted message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (message.EventId == Guid.Empty || message.OrderId == Guid.Empty || message.Items is null ||
            message.Items.Count is < 1 or > 50 ||
            message.Items.Any(x => x is null || x.Sku is null ||
                                   !Regex.IsMatch(x.Sku, OrderItem.SkuPattern) || x.Quantity is < 1 or > 100) ||
            message.Items.Select(x => x.Sku).Distinct(StringComparer.Ordinal).Count() != message.Items.Count)
        {
            throw new ArgumentException("The submitted order event is invalid.", nameof(message));
        }

        var eventId = message.EventId.ToString("D");
        await using var transaction = await db.Database.BeginTransactionAsync(publisher, cancellationToken: cancellationToken);
        db.ProcessedEvents.Add(new ProcessedEvent(eventId, DateTimeOffset.UtcNow));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            if (await db.ProcessedEvents.AsNoTracking().AnyAsync(x => x.EventId == eventId, cancellationToken))
            {
                return;
            }
            throw;
        }

        if (message.Items.Any(x => x.Quantity > 10))
        {
            var rejected = new OrderRejected(Guid.NewGuid(), message.OrderId, "An item quantity exceeds 10.");
            await publisher.PublishAsync(OrderEventNames.Rejected, rejected, cancellationToken: cancellationToken);
        }
        else
        {
            var now = DateTimeOffset.UtcNow;
            db.Reservations.AddRange(message.Items.Select(x => new Reservation(message.OrderId, x.Sku, x.Quantity, now)));
            await db.SaveChangesAsync(cancellationToken);
            await publisher.PublishAsync(OrderEventNames.Fulfilled,
                new OrderFulfilled(Guid.NewGuid(), message.OrderId), cancellationToken: cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }
}

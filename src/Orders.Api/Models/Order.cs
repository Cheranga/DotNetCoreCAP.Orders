namespace Orders.Api.Models;

/// <summary>Represents an order and its requested items.</summary>
/// <param name="Id">The order identifier.</param>
/// <param name="CustomerId">The customer who submitted the order.</param>
/// <param name="Status">The current order status.</param>
/// <param name="CreatedAtUtc">When the order was created, in UTC.</param>
/// <param name="CompletedAtUtc">When the order reached a final status, in UTC, if completed.</param>
/// <param name="RejectionReason">The reason the order was rejected, if applicable.</param>
/// <param name="Lines">The requested order lines.</param>
public sealed record Order(
    Guid Id,
    string CustomerId,
    OrderStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? RejectionReason,
    IReadOnlyList<OrderLine> Lines);

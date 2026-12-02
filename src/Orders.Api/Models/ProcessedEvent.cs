namespace Orders.Api.Models;

/// <summary>Records an event already handled by the order service.</summary>
/// <param name="EventId">The unique event identifier.</param>
/// <param name="ProcessedAtUtc">When the event was handled, in UTC.</param>
public sealed record ProcessedEvent(string EventId, DateTimeOffset ProcessedAtUtc);

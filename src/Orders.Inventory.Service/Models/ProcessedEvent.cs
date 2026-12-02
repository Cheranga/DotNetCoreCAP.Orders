namespace Orders.Inventory.Service.Models;

/// <summary>Records an event already handled by the inventory service.</summary>
/// <param name="EventId">The unique event identifier.</param>
/// <param name="ProcessedAtUtc">When the event was handled, in UTC.</param>
public sealed record ProcessedEvent(string EventId, DateTimeOffset ProcessedAtUtc);

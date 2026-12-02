namespace Orders.Inventory.Service.Models;

/// <summary>Represents an accepted reservation for one order item.</summary>
/// <param name="OrderId">The order associated with the reservation.</param>
/// <param name="Sku">The reserved SKU.</param>
/// <param name="Quantity">The reserved quantity.</param>
/// <param name="CreatedAtUtc">When the reservation was created, in UTC.</param>
public sealed record Reservation(Guid OrderId, string Sku, int Quantity, DateTimeOffset CreatedAtUtc);

namespace Orders.Api.Models;

/// <summary>Represents a requested quantity of a SKU within an order.</summary>
/// <param name="Sku">The requested SKU.</param>
/// <param name="Quantity">The requested quantity.</param>
public sealed record OrderLine(string Sku, int Quantity);

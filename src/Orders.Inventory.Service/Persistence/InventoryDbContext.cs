using Microsoft.EntityFrameworkCore;
using Orders.Inventory.Service.Models;
using Orders.Inventory.Service.Persistence.Configurations;

namespace Orders.Inventory.Service.Persistence;

/// <summary>Stores reservations and processed events in the inventory schema.</summary>
/// <param name="options">The database options.</param>
public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    /// <summary>Gets the reservations.</summary>
    public DbSet<Reservation> Reservations => Set<Reservation>();

    /// <summary>Gets the processed events.</summary>
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ReservationConfiguration());
        modelBuilder.ApplyConfiguration(new ProcessedEventConfiguration());
    }
}

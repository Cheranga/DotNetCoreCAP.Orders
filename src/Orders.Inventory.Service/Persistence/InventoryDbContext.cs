using Microsoft.EntityFrameworkCore;
using Orders.Inventory.Service.Models;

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
        modelBuilder.Entity<Reservation>(reservation =>
        {
            reservation.ToTable("Reservations", "inventory");
            reservation.HasKey(x => new { x.OrderId, x.Sku });
            reservation.Property(x => x.Sku).HasMaxLength(128).UseCollation("Latin1_General_100_BIN2");
            reservation.Property(x => x.CreatedAtUtc).HasDefaultValueSql("TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00)");
        });
        modelBuilder.Entity<ProcessedEvent>(processed =>
        {
            processed.ToTable("ProcessedEvents", "inventory");
            processed.HasKey(x => x.EventId);
            processed.Property(x => x.EventId).HasMaxLength(128).UseCollation("Latin1_General_100_BIN2");
            processed.Property(x => x.ProcessedAtUtc).HasDefaultValueSql("TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00')");
        });
    }
}

using Microsoft.EntityFrameworkCore;
using Orders.Api.Models;

namespace Orders.Api.Persistence;

/// <summary>Stores orders and processed events in the orders schema.</summary>
/// <param name="options">The database options.</param>
public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    /// <summary>Gets the orders.</summary>
    public DbSet<Order> Orders => Set<Order>();

    /// <summary>Gets the processed events.</summary>
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(order =>
        {
            order.ToTable("Orders", "orders");
            order.HasKey(x => x.Id);
            order.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
            order.Property(x => x.CustomerId).HasMaxLength(256).IsRequired();
            order.Property(x => x.Status).HasConversion<string>().HasColumnType("varchar(16)")
                .HasDefaultValue(OrderStatus.Created);
            order.Property(x => x.CreatedAtUtc).HasDefaultValueSql("TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00')");
            order.Property(x => x.RejectionReason).HasMaxLength(512);
            order.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.NoAction);
        });
        modelBuilder.Entity<OrderLine>(line =>
        {
            line.ToTable("OrderLines", "orders");
            line.HasKey(x => new { x.OrderId, x.Sku });
            line.Property(x => x.Sku).HasMaxLength(128).UseCollation("Latin1_General_100_BIN2");
        });
        modelBuilder.Entity<ProcessedEvent>(processed =>
        {
            processed.ToTable("ProcessedEvents", "orders");
            processed.HasKey(x => x.EventId);
            processed.Property(x => x.EventId).HasMaxLength(128).UseCollation("Latin1_General_100_BIN2");
            processed.Property(x => x.ProcessedAtUtc).HasDefaultValueSql("TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00')");
        });
    }
}

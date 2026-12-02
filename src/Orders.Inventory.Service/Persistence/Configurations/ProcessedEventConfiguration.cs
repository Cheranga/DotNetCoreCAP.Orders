using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orders.Inventory.Service.Models;

namespace Orders.Inventory.Service.Persistence.Configurations;

/// <summary>Configures the inventory service's processed event mapping.</summary>
internal sealed class ProcessedEventConfiguration : IEntityTypeConfiguration<ProcessedEvent>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ProcessedEvent> builder)
    {
        builder.ToTable("ProcessedEvents", "inventory");
        builder.HasKey(x => x.EventId);
        builder.Property(x => x.EventId).HasMaxLength(128);
    }
}

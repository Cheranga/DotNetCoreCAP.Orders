using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orders.Api.Models;

namespace Orders.Api.Persistence.Configurations;

/// <summary>Configures the order service's processed event mapping.</summary>
internal sealed class ProcessedEventConfiguration : IEntityTypeConfiguration<ProcessedEvent>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ProcessedEvent> builder)
    {
        builder.ToTable("ProcessedEvents", "orders");
        builder.HasKey(x => x.EventId);
        builder.Property(x => x.EventId).HasMaxLength(128);
    }
}

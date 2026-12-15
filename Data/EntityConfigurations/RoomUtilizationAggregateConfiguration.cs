using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class RoomUtilizationAggregateConfiguration : IEntityTypeConfiguration<RoomUtilizationAggregate>
{
    public void Configure(EntityTypeBuilder<RoomUtilizationAggregate> builder)
    {
        builder.Property(entity => entity.CalculationSource).HasMaxLength(100);
            
        builder.HasIndex(entity => new { entity.RoomId, entity.PeriodStart, entity.PeriodEnd })
            .IsUnique();
        builder.HasOne<Room>()
            .WithMany()
            .HasForeignKey(entity => entity.RoomId);
    }
}

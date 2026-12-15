using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(entity => entity.Action).HasMaxLength(100);
        builder.Property(entity => entity.EntityType).HasMaxLength(100);
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => entity.UserId);
    }
}

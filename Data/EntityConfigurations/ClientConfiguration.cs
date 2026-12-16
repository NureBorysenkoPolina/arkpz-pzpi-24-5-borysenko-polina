using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.HasIndex(entity => entity.Email)
            .IsUnique()
            .HasFilter("[Email] IS NOT NULL AND [Email] <> ''");
        builder.Property(entity => entity.FirstName).HasMaxLength(100);
        builder.Property(entity => entity.LastName).HasMaxLength(100);
        builder.Property(entity => entity.Phone).HasMaxLength(32);
        builder.Property(entity => entity.Email).HasMaxLength(320);
    }
}

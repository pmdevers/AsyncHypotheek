using AsyncHypotheek.Security.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.Security.Infrastructure.Storage.Configurations;

public class SigningKeyConfiguration : IEntityTypeConfiguration<SigningKey>
{
    public void Configure(EntityTypeBuilder<SigningKey> builder)
    {
        builder.HasKey(key => key.Kid);
        builder.Property(key => key.Kid).HasMaxLength(64);
        builder.Property(key => key.PrivateKeyPkcs8).IsRequired();
    }
}

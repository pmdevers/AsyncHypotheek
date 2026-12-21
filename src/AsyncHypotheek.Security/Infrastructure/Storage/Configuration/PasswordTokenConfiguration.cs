using AsyncHypotheek.Security.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.Security.Infrastructure.Storage.Configurations;

public class PasswordTokenConfiguration : IEntityTypeConfiguration<PasswordToken>
{
    public void Configure(EntityTypeBuilder<PasswordToken> builder)
    {
        builder.HasKey(token => token.TokenHash);
        builder.Property(token => token.TokenHash).HasMaxLength(64);
        builder.Property(token => token.UserId)
            .HasConversion(value => value.ToString(), value => UserKey.Parse(value))
            .IsRequired();
        builder.HasIndex(token => token.UserId);
    }
}

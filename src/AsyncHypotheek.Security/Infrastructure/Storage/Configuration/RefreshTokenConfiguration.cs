using AsyncHypotheek.Security.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.Security.Infrastructure.Storage.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(token => token.TokenHash);
        builder.Property(token => token.TokenHash).HasMaxLength(64);
        builder.Property(token => token.UserId)
            .HasConversion(value => value.ToString(), value => UserKey.Parse(value))
            .IsRequired();
        builder.HasIndex(token => token.SessionId);
    }
}

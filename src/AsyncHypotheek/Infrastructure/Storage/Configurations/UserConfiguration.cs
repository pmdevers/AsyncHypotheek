using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.Infrastructure.Storage.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(user => user.UserId);
        builder.Property(user => user.UserId)
            .HasConversion(value => value.Value, value => Email.Create(value))
            .IsRequired();
        builder.Property<long?>(AppDbContext.KafkaOffsetProperty).IsConcurrencyToken();
        builder.Property(user => user.Name)
            .HasConversion(value => value.Value, value => NonEmptyString.Create(value))
            .IsRequired();
        builder.Property(user => user.PasswordHash)
            .HasConversion(value => value.Value, value => NonEmptyString.Create(value))
            .IsRequired();
    }
}

using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.Security.Infrastructure.Storage.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(user => user.UserId);
        builder.Property(user => user.UserId)
            .HasConversion(value => value.ToString(), value => UserKey.Parse(value))
            .IsRequired();
        builder.Property(user => user.SubjectId).IsRequired();
        builder.Property<long?>(AppDbContext.KafkaOffsetProperty).IsConcurrencyToken();
        builder.Property(user => user.Name)
            .HasConversion(value => value.Value, value => NonEmptyString.Create(value))
            .IsRequired();
        builder.Property(user => user.PasswordHash);
        builder.HasIndex(user => user.SubjectId).IsUnique();
        builder.Property(user => user.Rollen)
            .HasConversion(
                value => RolSet.ToText(value),
                value => RolSet.Parse(value),
                new ValueComparer<Rol[]>(
                    (a, b) => a!.SequenceEqual(b!),
                    v => v.Aggregate(0, (hash, rol) => HashCode.Combine(hash, rol)),
                    v => v.ToArray()))
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(user => user.Gedeactiveerd).IsRequired();
        builder.Property(user => user.IsSystem).IsRequired();
    }
}

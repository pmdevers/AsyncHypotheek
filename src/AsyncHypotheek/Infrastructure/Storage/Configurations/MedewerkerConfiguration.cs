using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.Infrastructure.Storage.Configurations;

public sealed class MedewerkerConfiguration : IEntityTypeConfiguration<Medewerker>
{
    public void Configure(EntityTypeBuilder<Medewerker> builder)
    {
        builder.HasKey(medewerker => medewerker.Id);
        builder.Property(medewerker => medewerker.Id)
            .HasConversion(id => (Guid)id, value => MedewerkerId.From(value))
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property<long?>(AppDbContext.KafkaOffsetProperty).IsConcurrencyToken();

        builder.Property(medewerker => medewerker.Voornaam)
            .HasConversion(value => value.Value, value => NonEmptyString.Create(value))
            .IsRequired();
        builder.Property(medewerker => medewerker.Achternaam)
            .HasConversion(value => value.Value, value => NonEmptyString.Create(value))
            .IsRequired();
        builder.Property(medewerker => medewerker.Email)
            .HasConversion(value => value.Value, value => Email.Create(value))
            .IsRequired();
    }
}

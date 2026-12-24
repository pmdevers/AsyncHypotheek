using System.Text.Json;
using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Domain.Entities.Financiering;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.Infrastructure.Storage.Configurations;

public sealed class DossierConfiguration : IEntityTypeConfiguration<Dossier>
{
    public void Configure(EntityTypeBuilder<Dossier> builder)
    {
        builder.HasKey(dossier => dossier.Id);
        builder.Property(dossier => dossier.Id)
            .HasConversion(id => (Guid)id, value => DossierId.From(value))
            .ValueGeneratedNever()
            .IsRequired();
        builder.Property<long?>(AppDbContext.KafkaOffsetProperty).IsConcurrencyToken();

        builder.Property(dossier => dossier.Dossiernummer)
            .HasConversion(nummer => nummer.Value, value => Dossiernummer.Parse(value))
            .IsRequired();
        builder.HasIndex(dossier => dossier.Dossiernummer).IsUnique();
        builder.Property(dossier => dossier.AangemaaktOp)
            .HasConversion(value => value.ToUniversalTime(), value => value)
            .IsRequired();

        builder.Property(dossier => dossier.RegiseurId)
            .HasConversion(id => (Guid)id, value => MedewerkerId.From(value))
            .IsRequired();
        builder.Property(dossier => dossier.OfferteAangevraagdDoor)
            .HasConversion(id => (Guid)id, value => MedewerkerId.From(value))
            .IsRequired();
        builder.Property(dossier => dossier.HypotheekgeverId)
            .HasConversion(id => (Guid)id, value => HypotheekgeverId.From(value))
            .IsRequired();

        var financingIds = builder.Property(dossier => dossier.Financieringen)
            .HasConversion(
                ids => JsonSerializer.Serialize(ids.Select(id => (Guid)id).ToArray()),
                json => JsonSerializer.Deserialize<Guid[]>(json)!.Select(FinancieringId.From).ToList())
            .HasColumnType("jsonb");

        financingIds.Metadata.SetValueComparer(new ValueComparer<List<FinancieringId>>(
            (left, right) => left.SequenceEqual(right),
            ids => ids.Aggregate(0, (hash, id) => HashCode.Combine(hash, id)),
            ids => ids.ToList()));
    }
}

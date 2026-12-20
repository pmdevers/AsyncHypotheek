using AsyncHypotheek.FinancieringsOpzet.Domain;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.FinancieringsOpzet.Infrastructure.Storage.Configuration;

public sealed class LeningdeelConfiguration : IEntityTypeConfiguration<Leningdeel>
{
    public void Configure(EntityTypeBuilder<Leningdeel> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasConversion(id => (Guid)id, value => LeningdeelId.From(value))
            .ValueGeneratedNever();
        builder.Property(x => x.FinancieringId)
            .HasConversion(id => (Guid)id, value => FinancieringId.From(value));
        builder.Property(x => x.Looptijd)
            .HasColumnName("LooptijdMaanden")
            .HasConversion(m => m.Value, value => new Months(value));
        builder.Property(x => x.Rentevasteperiode)
            .HasColumnName("RentevasteperiodeMaanden")
            .HasConversion(m => m.Value, value => new Months(value));
        builder.Property<long?>(AppDbContext.KafkaOffsetProperty).IsConcurrencyToken();
        builder.HasIndex(x => x.FinancieringId);
    }
}

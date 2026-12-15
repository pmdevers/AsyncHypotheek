using AsyncHypotheek.Domain.Entities.Financiering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Text.Json;

namespace AsyncHypotheek.Infrastructure.Storage.Configurations;

public sealed class FinancieringConfiguration : IEntityTypeConfiguration<Financiering>
{
    public void Configure(EntityTypeBuilder<Financiering> builder)
    {
        builder.HasKey(financiering => financiering.Id);
        builder.Property(financiering => financiering.Id)
            .HasConversion(id => (Guid)id, value => FinancieringId.From(value))
            .ValueGeneratedNever()
            .IsRequired();
        builder.Property<long?>(AppDbContext.KafkaOffsetProperty).IsConcurrencyToken();

        var leningdelen = builder.Property(financiering => financiering.Leningdelen)
            .HasConversion(
                parts => JsonSerializer.Serialize(parts),
                json => JsonSerializer.Deserialize<List<Leningdeel>>(json)!)
            .HasColumnType("jsonb");

        leningdelen.Metadata.SetValueComparer(new ValueComparer<List<Leningdeel>>(
            (left, right) => left == null ? right == null : right != null && left.SequenceEqual(right),
            parts => parts == null ? 0 : parts.Aggregate(0, (hash, part) => HashCode.Combine(hash, part)),
            parts => parts == null ? new List<Leningdeel>() : parts.ToList()));
    }
}

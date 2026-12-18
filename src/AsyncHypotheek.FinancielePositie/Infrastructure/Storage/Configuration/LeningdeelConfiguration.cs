using AsyncHypotheek.FinancielePositie.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.FinancielePositie.Infrastructure.Storage.Configuration;

public sealed class LeningdeelConfiguration : IEntityTypeConfiguration<Leningdeel>
{
    public void Configure(EntityTypeBuilder<Leningdeel> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property<long?>(AppDbContext.KafkaOffsetProperty).IsConcurrencyToken();
        builder.HasIndex(x => x.FinancieringId);
    }
}

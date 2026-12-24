using AsyncHypotheek.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.Infrastructure.Storage.Configurations;

public sealed class HypotheekgeverConfiguration : IEntityTypeConfiguration<Hypotheekgever>
{
    public void Configure(EntityTypeBuilder<Hypotheekgever> builder)
    {
        builder.HasKey(hypotheekgever => hypotheekgever.Id);
        builder.Property(hypotheekgever => hypotheekgever.Id)
            .HasConversion(id => (Guid)id, value => HypotheekgeverId.From(value))
            .ValueGeneratedNever()
            .IsRequired();
        builder.Property(hypotheekgever => hypotheekgever.Voornaam);
        builder.Property(hypotheekgever => hypotheekgever.Achternaam);
        builder.Property(hypotheekgever => hypotheekgever.KlantSubjectId);
        builder.Property<long?>(AppDbContext.KafkaOffsetProperty).IsConcurrencyToken();
    }
}

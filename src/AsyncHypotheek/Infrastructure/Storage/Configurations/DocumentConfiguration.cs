using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.Infrastructure.Storage.Configurations;

public sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.HasKey(document => document.Id);
        builder.Property(document => document.Id)
            .HasConversion(id => (Guid)id, value => DocumentId.From(value))
            .ValueGeneratedNever()
            .IsRequired();
        builder.Property<long?>(AppDbContext.KafkaOffsetProperty).IsConcurrencyToken();

        builder.Property(document => document.UserId)
            .HasConversion(value => value.Value, value => Email.Create(value))
            .IsRequired();
        builder.HasIndex(document => document.UserId);

        builder.Property(document => document.FileName)
            .HasConversion(value => value.Value, value => NonEmptyString.Create(value))
            .IsRequired();
    }
}

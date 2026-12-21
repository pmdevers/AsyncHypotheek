using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.Infrastructure.Storage.Configurations;

public sealed class DossiernummerTellerConfiguration : IEntityTypeConfiguration<DossiernummerTeller>
{
    public void Configure(EntityTypeBuilder<DossiernummerTeller> builder)
    {
        builder.ToTable("DossiernummerTellers");
        builder.HasKey(teller => teller.Jaar);
        builder.Property(teller => teller.Jaar).ValueGeneratedNever();
        builder.Property(teller => teller.LaatsteVolgnummer).IsRequired();
    }
}

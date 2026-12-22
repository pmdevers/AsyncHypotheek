using AsyncHypotheek.FinancielePositie.Domain;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.FinancielePositie.Infrastructure.Storage;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    internal DbSet<Dossierbinding> Dossierbindingen => Set<Dossierbinding>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var binding = modelBuilder.Entity<Dossierbinding>();
        binding.ToTable("dossierbindingen");
        binding.HasKey(x => x.FinancieringId);
        binding.HasIndex(x => x.VerzoekId).IsUnique();
        binding.HasIndex(x => x.FinancieringId, "ix_dossierbindingen_wachtend")
            .HasFilter("NOT gepubliceerd");
        binding.Property(x => x.FinancieringId).HasColumnName("financiering_id").ValueGeneratedNever();
        binding.Property(x => x.DossierId).HasColumnName("dossier_id");
        binding.Property(x => x.VerzoekId).HasColumnName("verzoek_id");
        binding.Property(x => x.Schemaversie).HasColumnName("schemaversie");
        binding.Property(x => x.Bronversie).HasColumnName("bronversie");
        binding.Property(x => x.BeeldJson).HasColumnName("beeld_json").IsRequired();
        binding.Property(x => x.Gepubliceerd).HasColumnName("gepubliceerd");
    }

    // The row is both the immutable confirmation and its publication intent.
    // Either identity can already be claimed, including by a concurrent consumer.
    internal Task<int> VoegEenmaligToeAsync(Dossierbinding binding, CancellationToken cancellationToken) =>
        Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO dossierbindingen
                (financiering_id, dossier_id, verzoek_id, schemaversie, bronversie, beeld_json, gepubliceerd)
            VALUES
                ({binding.FinancieringId}, {binding.DossierId}, {binding.VerzoekId}, {binding.Schemaversie},
                 {binding.Bronversie}, {binding.BeeldJson}, false)
            ON CONFLICT DO NOTHING
            """, cancellationToken);
}

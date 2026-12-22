using AsyncHypotheek.Adviseur.Features.Dossiers;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Adviseur.Infrastructure.Storage;

/// <summary>The Adviseur read-model database (Postgres, <c>adviseurdb</c>). Fully rebuildable from the state topics.</summary>
public class AdviseurDbContext(DbContextOptions<AdviseurDbContext> options) : DbContext(options)
{
    public DbSet<DossierOverzicht> Dossiers => Set<DossierOverzicht>();
    public DbSet<MedewerkerNaam> MedewerkerNamen => Set<MedewerkerNaam>();
    public DbSet<HypotheekgeverNaam> HypotheekgeverNamen => Set<HypotheekgeverNaam>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<DossierOverzicht>(b =>
        {
            b.ToTable("dossiers");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            b.Property(x => x.Dossiernummer).HasColumnName("dossiernummer").HasMaxLength(32).IsRequired();
            b.Property(x => x.AangemaaktOp).HasColumnName("aangemaakt_op");
            b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.RegiseurId).HasColumnName("regiseur_id");
            b.Property(x => x.RegiseurNaam).HasColumnName("regiseur_naam").IsRequired();
            b.Property(x => x.HypotheekgeverId).HasColumnName("hypotheekgever_id");
            b.Property(x => x.HypotheekgeverNaam).HasColumnName("hypotheekgever_naam").IsRequired();
            b.Property(x => x.HypotheekgeverAchternaam).HasColumnName("hypotheekgever_achternaam").IsRequired();
            b.Property(x => x.AantalFinancieringen).HasColumnName("aantal_financieringen");
            b.Property(x => x.Versie).HasColumnName("versie").HasDefaultValue(0L);

            b.HasIndex(x => x.Dossiernummer).IsUnique();
            b.HasIndex(x => x.RegiseurId);
            b.HasIndex(x => x.HypotheekgeverId);
        });

        modelBuilder.Entity<MedewerkerNaam>(b =>
        {
            b.ToTable("medewerker_namen");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            b.Property(x => x.Naam).HasColumnName("naam").IsRequired();
        });

        modelBuilder.Entity<HypotheekgeverNaam>(b =>
        {
            b.ToTable("hypotheekgever_namen");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            b.Property(x => x.Naam).HasColumnName("naam").IsRequired();
            b.Property(x => x.Achternaam).HasColumnName("achternaam").IsRequired();
        });
    }
}

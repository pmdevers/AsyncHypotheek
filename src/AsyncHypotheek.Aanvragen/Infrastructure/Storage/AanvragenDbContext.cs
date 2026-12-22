using AsyncHypotheek.Shared.Contracts.Aanvragen;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Aanvragen.Infrastructure.Storage;

public sealed class AanvragenDbContext(DbContextOptions<AanvragenDbContext> options) : DbContext(options)
{
    internal DbSet<Dossier> Dossiers => Set<Dossier>();
    internal DbSet<VerwerktVerzoek> Verzoeken => Set<VerwerktVerzoek>();
    internal DbSet<Persoon> Personen => Set<Persoon>();
    internal DbSet<Financieringsbron> Financieringen => Set<Financieringsbron>();
    internal DbSet<OutboxBericht> Outbox => Set<OutboxBericht>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<long>("dossiernummer");
        modelBuilder.Entity<Dossier>().HasIndex(x => x.Dossiernummer).IsUnique();
        modelBuilder.Entity<Persoon>().HasKey(x => new { x.Soort, x.Id });
        modelBuilder.Entity<OutboxBericht>().Property(x => x.VastgelegdOp).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<OutboxBericht>().HasIndex(x => x.Id).HasFilter("\"AfgeleverdOp\" IS NULL");
        modelBuilder.Entity<OutboxBericht>().HasIndex(x => new { x.Topic, x.Sleutel }).IsUnique()
            .HasFilter($"\"Topic\" = '{AanvraagTopics.Aanvragen}'");
        modelBuilder.Entity<OutboxBericht>().HasIndex(x => x.Sleutel).IsUnique()
            .HasFilter($"\"Topic\" = '{AanvraagTopics.Uitkomsten}' AND \"AfgeleverdOp\" IS NULL");
    }
}

internal sealed class Dossier
{
    public Guid Id { get; init; }
    public required string Dossiernummer { get; init; }
    public DateTimeOffset AangemaaktOp { get; init; }
    public Guid RegisseurId { get; set; }
    public Guid HypotheekgeverId { get; init; }
    public Guid[] Financieringen { get; set; } = [];
    public Guid OfferteAangevraagdDoor { get; set; }
    public Guid? IngediendeFinancieringId { get; set; }
    public DateTimeOffset? IngediendOp { get; set; }

    public DossierStand Stand() => new(Id, Dossiernummer, AangemaaktOp, RegisseurId, HypotheekgeverId,
        Financieringen, OfferteAangevraagdDoor);
}

internal sealed class VerwerktVerzoek
{
    public Guid Id { get; init; }
    public Guid ActorId { get; init; }
    public required byte[] Vingerafdruk { get; init; }
    public required string UitkomstJson { get; init; }
}

internal enum Persoonsoort { Medewerker = 1, Hypotheekgever }

internal sealed class Persoon
{
    public Persoonsoort Soort { get; init; }
    public Guid Id { get; init; }
    public int Partitie { get; init; }
    public long Offset { get; set; }
    public bool Verwijderd { get; set; }
    public string? Voornaam { get; set; }
    public string? Achternaam { get; set; }
    public string? Email { get; set; }
}

internal sealed class Financieringsbron
{
    public Guid Id { get; init; }
    public Guid DossierId { get; init; }
    public long Bronversie { get; set; }
    public int Schemaversie { get; set; }
    public bool Beschikbaar { get; set; }
    public string? BeeldJson { get; set; }
}

internal sealed class OutboxBericht
{
    public long Id { get; init; }
    public required string Topic { get; init; }
    public Guid Sleutel { get; init; }
    public required string WaardeJson { get; init; }
    public DateTimeOffset VastgelegdOp { get; init; }
    public DateTimeOffset? AfgeleverdOp { get; set; }
}

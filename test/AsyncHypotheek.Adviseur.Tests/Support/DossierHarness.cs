using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace AsyncHypotheek.Adviseur.Tests.Support;

public sealed class FakeRegiseurContext(Guid medewerkerId) : IRegiseurContext
{
    public Guid MedewerkerId { get; set; } = medewerkerId;
}

/// <summary>
/// Read model over the EF Core InMemory provider. InMemory does not enforce the unique index on
/// <c>dossiernummer</c>, uses ordinal string comparison and has no transactions; those relational
/// behaviours are NOT covered here (they need Postgres).
/// </summary>
public sealed class DossierHarness : IDisposable
{
    private readonly DbContextOptions<AdviseurDbContext> _options = new DbContextOptionsBuilder<AdviseurDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

    public Guid Me { get; } = Guid.NewGuid();
    public FakeRegiseurContext Regiseur { get; }
    public AdviseurDbContext Db { get; }
    public DossierReadModel Writer { get; }

    public DossierHarness()
    {
        Regiseur = new FakeRegiseurContext(Me);
        Db = new AdviseurDbContext(_options);
        Writer = new DossierReadModel(Db, NullLogger<DossierReadModel>.Instance);
    }

    /// <summary>A fresh context (own change tracker), like a separate request, over the same data.</summary>
    public DossierQueries QueriesAs(Guid medewerkerId)
        => new(new AdviseurDbContext(_options), new FakeRegiseurContext(medewerkerId));

    public DossierQueries Queries => QueriesAs(Me);

    public Task Dossier(
        string nummer, DateTimeOffset? aangemaakt = null, Guid? regiseur = null, Guid? hypotheekgever = null,
        bool offerte = false, int financieringen = 0, Guid? id = null)
        => Writer.UpsertDossierAsync(new DossierState(
            id ?? Guid.NewGuid(), nummer, aangemaakt ?? new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            regiseur ?? Me, hypotheekgever ?? Guid.Empty,
            Enumerable.Range(0, financieringen).Select(_ => Guid.NewGuid()).ToList(),
            offerte ? Guid.NewGuid() : Guid.Empty), default);

    public Task Gever(Guid id, string voornaam, string achternaam)
        => Writer.UpsertHypotheekgeverAsync(new HypotheekgeverState(id, voornaam, achternaam), default);

    public void Dispose() => Db.Dispose();
}

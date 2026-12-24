using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Features.Profielen;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using AsyncHypotheek.Adviseur.Infrastructure.Storage;
using AsyncHypotheek.Features.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;

namespace AsyncHypotheek.Adviseur.Tests.Support;

public sealed class FakeRegiseurContext(Guid regiseurId) : IRegiseurContext
{
    public Guid RegiseurId { get; set; } = regiseurId;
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
    public DossierFinancieringen Financieringen { get; }
    public AdviseurProfielen Profielen { get; }
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
    public InMemoryEventTransport Transport { get; } = new();
    public EventChannel<DossierWijziging> Channel { get; }

    public DossierHarness(bool aanvragen = false)
    {
        Regiseur = new FakeRegiseurContext(Me);
        Db = new AdviseurDbContext(_options);
        Channel = new EventChannel<DossierWijziging>(Transport, Options.Create(new EventChannelOptions()));
        var config = new ConfigurationManager { [DossierVerzoeken.EnabledKey] = aanvragen.ToString() };
        Financieringen = new DossierFinancieringen(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())), config);
        Writer = new DossierReadModel(Db, new DossierPublisher(Channel, NullLogger<DossierPublisher>.Instance),
            Financieringen, NullLogger<DossierReadModel>.Instance);
        Profielen = new AdviseurProfielen(Db, new DossierPublisher(Channel, NullLogger<DossierPublisher>.Instance), Time,
            NullLogger<AdviseurProfielen>.Instance);
    }

    /// <summary>Applies a <c>user-rollen</c> snapshot with the given roles, like the consumer would.</summary>
    public Task Snapshot(Guid userId, string[]? rollen, string voornaam = "Test", string achternaam = "Adviseur")
        => Profielen.VerwerkAsync(userId, new UserRollen(userId, rollen, $"{voornaam}@example.test".ToLowerInvariant(), voornaam, achternaam),
            tombstone: false, default);

    public Task ActiefeAdviseur(Guid userId, string voornaam = "Test", string achternaam = "Adviseur")
        => Snapshot(userId, [GebruikerRollen.Adviseur], voornaam, achternaam);

    /// <summary>A fresh context (own change tracker), like a separate request, over the same data.</summary>
    public DossierQueries QueriesAs(Guid regiseurId)
        => new(new AdviseurDbContext(_options), new FakeRegiseurContext(regiseurId), Financieringen);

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

/// <summary>
/// In-process stand-in for the Redis pub/sub transport only (every handler gets every payload, like Redis);
/// the real <see cref="EventChannel{T}"/> runs on top of it. Redis itself is not covered.
/// </summary>
public sealed class InMemoryEventTransport : IEventTransport
{
    private readonly List<(string Topic, Action<ReadOnlyMemory<byte>> Handler)> _handlers = [];

    public int SubscriberCount { get { lock (_handlers) return _handlers.Count; } }

    public Task PublishAsync(string topic, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
    {
        (string Topic, Action<ReadOnlyMemory<byte>> Handler)[] snapshot;
        lock (_handlers) snapshot = [.. _handlers];
        foreach (var (t, handler) in snapshot.Where(x => x.Topic == topic))
            handler(payload);
        return Task.CompletedTask;
    }

    public Task SubscribeAsync(string topic, Action<ReadOnlyMemory<byte>> handler, CancellationToken cancellationToken)
    {
        lock (_handlers) _handlers.Add((topic, handler));
        return Task.CompletedTask;
    }
}

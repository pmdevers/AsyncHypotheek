using System.Security.Cryptography;
using System.Text.Json;
using AsyncHypotheek.Aanvragen.Features.Dossiers;
using AsyncHypotheek.Aanvragen.Infrastructure.Kafka;
using AsyncHypotheek.Aanvragen.Infrastructure.Storage;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MinimalKafka;
using MinimalKafka.Producing;
using Npgsql;

namespace AsyncHypotheek.Aanvragen.Tests.Integration;

[PostgresBeschikbaar]
public class DossierVerwerkingTests
{
    [Test]
    public async Task AlleenIdentiekeHerhalingHerpubliceertDeOorspronkelijkeUitkomst()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var scenario = await Scenario.StartAsync(ct);
        var financiering = await scenario.KoppelNieuweFinancieringAsync(ct);
        var verzoek = scenario.Verzoek(DossierActie.OfferteAanvragen, financiering);
        await scenario.Verwerking.VerwerkAsync(verzoek, ct);
        await scenario.PubliceerAllesAsync(ct);
        var oorspronkelijk = scenario.Kafka.Berichten.Single(x => x.Topic == AanvraagTopics.Uitkomsten
            && JsonSerializer.Deserialize<Guid>(x.Sleutel) == verzoek.VerzoekId);
        var uitkomst = JsonSerializer.Deserialize<DossierUitkomst>(oorspronkelijk.Waarde)!;
        await Assert.That(uitkomst.Geslaagd).IsTrue();
        await Assert.That(uitkomst.ActorId).IsEqualTo(verzoek.ActorId);

        // Discard the downstream delivery, as with a lost Redis projection.
        // A fresh business decision would now reject the original actor.
        scenario.Kafka.Berichten.Clear();
        await scenario.Bronnen.VerwerkMedewerkerAsync(scenario.Regisseur, null, 0, 2, ct);
        await scenario.Verwerking.VerwerkAsync(verzoek with { ActorId = Guid.NewGuid() }, ct);
        await scenario.Verwerking.VerwerkAsync(verzoek with { DossierId = Guid.NewGuid() }, ct);
        await scenario.Verwerking.VerwerkAsync(verzoek with { Actie = DossierActie.FinancieringKoppelen }, ct);
        await scenario.Verwerking.VerwerkAsync(verzoek with { FinancieringId = Guid.NewGuid() }, ct);
        await scenario.PubliceerAllesAsync(ct);
        await Assert.That(scenario.Kafka.Berichten.Count).IsEqualTo(0);

        await Task.WhenAll(scenario.Verwerking.VerwerkAsync(verzoek, ct), scenario.Verwerking.VerwerkAsync(verzoek, ct));
        await scenario.PubliceerAllesAsync(ct);
        await Assert.That(scenario.Kafka.Berichten.Count).IsEqualTo(1);
        await Assert.That(scenario.Kafka.Berichten[0]).IsEqualTo(oorspronkelijk);
    }

    [Test]
    public async Task GelijktijdigeIndieningEnVerlorenAckLeverenHetzelfdeBeeld()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var scenario = await Scenario.StartAsync(ct);
        var financiering = await scenario.KoppelNieuweFinancieringAsync(ct);
        var eerste = scenario.Verzoek(DossierActie.OfferteAanvragen, financiering);
        var tweede = scenario.Verzoek(DossierActie.OfferteAanvragen, financiering);
        await Task.WhenAll(scenario.Verwerking.VerwerkAsync(eerste, ct), scenario.Verwerking.VerwerkAsync(tweede, ct));
        // Even a conflicting reuse of the same request ID must not echo any prior outcome.
        await scenario.Verwerking.VerwerkAsync(eerste with { ActorId = Guid.NewGuid() }, ct);

        scenario.Kafka.VertraagBevestiging = true;
        await Assert.That(() => scenario.PubliceerAllesAsync(ct)).Throws<VerlorenAckException>();
        var poging = scenario.Kafka.Berichten.Single(x => x.Topic == AanvraagTopics.Aanvragen);

        await scenario.Bronnen.VerwerkMedewerkerAsync(scenario.Regisseur, new(scenario.Regisseur,
            "Andere naam", "Gewijzigd", "nieuw@example.test"), 0, 3, ct);
        // A new relay instance must send the stored image, not rebuild from changed sources.
        await scenario.PubliceerAllesAsync(ct);

        var beelden = scenario.Kafka.Berichten.Where(x => x.Topic == AanvraagTopics.Aanvragen).ToArray();
        await Assert.That(beelden.Length).IsEqualTo(2);
        await Assert.That(beelden[1]).IsEqualTo(poging);
        await Assert.That(JsonSerializer.Deserialize<Guid>(poging.Sleutel)).IsEqualTo(scenario.Dossier);
        var beeld = JsonSerializer.Deserialize<DossierbeeldBijIndiening>(poging.Waarde)!;
        await Assert.That(beeld.Regisseur.Email).IsEqualTo("regisseur@example.test");
        await Assert.That(beeld.Dossiernummer).IsEqualTo("A-00000001");
        await Assert.That(beeld.Financiering.TotaalTeFinancieren.Bedrag).IsEqualTo(125_000m);
        var een = scenario.Uitkomsten.Single(x => x.VerzoekId == eerste.VerzoekId);
        var twee = scenario.Uitkomsten.Single(x => x.VerzoekId == tweede.VerzoekId);
        await Assert.That(een.IngediendOp).IsEqualTo(beeld.IngediendOp);
        await Assert.That(twee.IngediendOp).IsEqualTo(beeld.IngediendOp);
    }

    [Test]
    public async Task NieuwereOnvolledigeBronBlokkeertIndieningEnOudereBronHeropentNiet()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var scenario = await Scenario.StartAsync(ct);
        var financiering = await scenario.KoppelNieuweFinancieringAsync(ct);
        await scenario.BevestigAsync(financiering, 3, beschikbaar: true, volledig: false, ct);
        await scenario.BevestigAsync(financiering, 2, beschikbaar: true, volledig: true, ct);
        var afgewezen = scenario.Verzoek(DossierActie.OfferteAanvragen, financiering);
        await scenario.Verwerking.VerwerkAsync(afgewezen, ct);
        await scenario.PubliceerAllesAsync(ct);
        var eersteUitkomst = scenario.Uitkomsten.Single(x => x.VerzoekId == afgewezen.VerzoekId);
        await Assert.That(eersteUitkomst.Code).IsEqualTo("brongegevens-onvolledig");
        await Assert.That(scenario.Kafka.Berichten.Count(x => x.Topic == AanvraagTopics.Aanvragen)).IsEqualTo(0);
        scenario.Kafka.Berichten.Clear();

        await scenario.BevestigAsync(financiering, 4, beschikbaar: true, volledig: true, ct);
        await scenario.Verwerking.VerwerkAsync(afgewezen, ct);
        await scenario.PubliceerAllesAsync(ct);

        await Assert.That(scenario.Kafka.Berichten.Count(x => x.Topic == AanvraagTopics.Aanvragen)).IsEqualTo(0);
        await Assert.That(scenario.Uitkomsten.Single()).IsEqualTo(eersteUitkomst);

        await scenario.Verwerking.VerwerkAsync(scenario.Verzoek(DossierActie.OfferteAanvragen, financiering), ct);
        await scenario.PubliceerAllesAsync(ct);
        await Assert.That(scenario.Kafka.Berichten.Count(x => x.Topic == AanvraagTopics.Aanvragen)).IsEqualTo(1);
    }

    [Test]
    public async Task AlleenActueleRegisseurKanEenFinancieringsopdrachtPubliceren()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var scenario = await Scenario.StartAsync(ct);
        var nieuweRegisseur = Guid.NewGuid();
        await scenario.Bronnen.VerwerkMedewerkerAsync(nieuweRegisseur, new(nieuweRegisseur,
            "Nieuwe", "Regisseur", "nieuw@example.test"), 0, 2, ct);
        await scenario.Verwerking.VerwerkAsync(scenario.Verzoek(DossierActie.RegisseurWijzigen)
            with { RegisseurId = nieuweRegisseur }, ct);

        var verzoek = scenario.Verzoek(DossierActie.FinancieringVoorbereiden, Guid.NewGuid())
            with { Opzet = Scenario.Opzet() };
        await scenario.Verwerking.VerwerkAsync(verzoek, ct);
        var bevoegd = verzoek with { VerzoekId = Guid.NewGuid(), ActorId = nieuweRegisseur };
        await scenario.Verwerking.VerwerkAsync(bevoegd, ct);
        await scenario.Verwerking.VerwerkAsync(bevoegd, ct);
        await scenario.PubliceerAllesAsync(ct);

        var opdracht = scenario.Kafka.Berichten.Single(x => x.Topic == AanvraagTopics.Financieringsverzoeken);
        var waarde = JsonSerializer.Deserialize<FinancieringVoorDossier>(opdracht.Waarde)!;
        await Assert.That(waarde.VerzoekId).IsEqualTo(bevoegd.VerzoekId);
        await Assert.That(JsonSerializer.Deserialize<Guid>(opdracht.Sleutel)).IsEqualTo(waarde.FinancieringId);
        await Assert.That(scenario.Uitkomsten.Single(x => x.VerzoekId == verzoek.VerzoekId).Geslaagd).IsFalse();

        scenario.Kafka.Berichten.Clear();
        var opzet = bevoegd.Opzet;
        await scenario.Verwerking.VerwerkAsync(bevoegd with
        {
            Opzet = opzet with { Leningdelen = [opzet.Leningdelen[0] with { RentevasteperiodeInMaanden = 60 }] }
        }, ct);
        await scenario.PubliceerAllesAsync(ct);
        await Assert.That(scenario.Kafka.Berichten.Count).IsEqualTo(0);

        // Compare command data, not array references.
        await scenario.Verwerking.VerwerkAsync(bevoegd with { Opzet = opzet with { Leningdelen = [.. opzet.Leningdelen] } }, ct);
        await scenario.PubliceerAllesAsync(ct);
        await Assert.That(scenario.Kafka.Berichten.Single().Topic).IsEqualTo(AanvraagTopics.Uitkomsten);
    }

    private sealed class Scenario(DbFactory factory) : IAsyncDisposable
    {
        private readonly AanvraagBerichtAuthenticatie authenticatie = new(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [AanvraagBerichtAuthenticatie.PortalKey] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                [AanvraagBerichtAuthenticatie.FinanceKey] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            }).Build());

        public Guid Dossier { get; } = Guid.NewGuid();
        public Guid Regisseur { get; } = Guid.NewGuid();
        public Guid Hypotheekgever { get; } = Guid.NewGuid();
        public TestKafka Kafka { get; } = new();
        public Bronprojecties Bronnen { get; } = new(new(factory));
        public DossierVerwerking Verwerking { get; } = new(new(factory), TimeProvider.System);
        public IEnumerable<DossierUitkomst> Uitkomsten => Kafka.Berichten.Where(x => x.Topic == AanvraagTopics.Uitkomsten)
            .Select(x => JsonSerializer.Deserialize<DossierUitkomst>(x.Waarde)!);

        public static async Task<Scenario> StartAsync(CancellationToken ct)
        {
            var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(PostgresBeschikbaarAttribute.Connection))
            {
                Database = $"aanvragen_test_{Guid.NewGuid():N}", Pooling = false
            };
            var factory = new DbFactory(new DbContextOptionsBuilder<AanvragenDbContext>()
                .UseNpgsql(connection.ConnectionString).Options);
            await using var db = factory.CreateDbContext();
            await db.Database.EnsureCreatedAsync(ct);
            var scenario = new Scenario(factory);
            await scenario.Bronnen.VerwerkMedewerkerAsync(scenario.Regisseur,
                new(scenario.Regisseur, "Anna", "Adviseur", "regisseur@example.test"), 0, 1, ct);
            await scenario.Bronnen.VerwerkHypotheekgeverAsync(scenario.Hypotheekgever,
                new(scenario.Hypotheekgever, "Henk", "Hypotheekgever"), 0, 1, ct);
            await scenario.Verwerking.VerwerkAsync(scenario.Verzoek(DossierActie.Aanmaken)
                with { RegisseurId = scenario.Regisseur, HypotheekgeverId = scenario.Hypotheekgever }, ct);
            return scenario;
        }

        public DossierVerzoek Verzoek(DossierActie actie, Guid? financiering = null)
            => new(Guid.NewGuid(), Dossier, Regisseur, actie, FinancieringId: financiering);

        public async Task<Guid> KoppelNieuweFinancieringAsync(CancellationToken ct)
        {
            var id = Guid.NewGuid();
            await BevestigAsync(id, 1, beschikbaar: true, volledig: true, ct);
            await Verwerking.VerwerkAsync(Verzoek(DossierActie.FinancieringKoppelen, id), ct);
            return id;
        }

        public Task BevestigAsync(Guid id, long versie, bool beschikbaar, bool volledig, CancellationToken ct)
        {
            Financieringscontrole.ProbeerBevestigen(id, Opzet(), out var beeld);
            return Bronnen.VerwerkFinancieringAsync(new(1, versie, Dossier, id, beschikbaar, volledig ? beeld : null), ct);
        }

        public static Financieringsopzet Opzet() => new(new(125_000m, "EUR"),
            [new(Guid.NewGuid(), new(2026, 12, 1), 360, 120, new(125_000m, "EUR"))]);

        public async Task PubliceerAllesAsync(CancellationToken ct)
        {
            var relay = new OutboxRelay(factory, Kafka, TimeProvider.System, authenticatie);
            while (await relay.PubliceerVolgendeAsync(ct))
                ct.ThrowIfCancellationRequested();
        }

        public async ValueTask DisposeAsync()
        {
            await using var db = factory.CreateDbContext();
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class DbFactory(DbContextOptions<AanvragenDbContext> options) : IDbContextFactory<AanvragenDbContext>
    {
        public AanvragenDbContext CreateDbContext() => new(options);
    }

    private sealed class TestKafka : IKafkaProducer
    {
        public List<(string Topic, string Sleutel, string Waarde)> Berichten { get; } = [];
        public bool VertraagBevestiging { get; set; }

        public Task<DeliveryResult<byte[], byte[]>> ProduceAsync<TKey, TValue>(string topic, TKey key, TValue value,
            KafkaHeaders? headers = null, string? format = null, CancellationToken cancellationToken = default)
        {
            Berichten.Add((topic, (string)(object)key!, (string)(object)value!));
            if (topic == AanvraagTopics.Aanvragen && VertraagBevestiging)
            {
                VertraagBevestiging = false;
                throw new VerlorenAckException();
            }
            return Task.FromResult(new DeliveryResult<byte[], byte[]> { Status = PersistenceStatus.Persisted });
        }
    }

    public sealed class VerlorenAckException : Exception;
}

[AttributeUsage(AttributeTargets.Class)]
internal sealed class PostgresBeschikbaarAttribute()
    : SkipAttribute("Stel AANVRAGEN_TEST_POSTGRES in voor de PostgreSQL-integratietests.")
{
    public const string Connection = "AANVRAGEN_TEST_POSTGRES";

    public override Task<bool> ShouldSkip(TestRegisteredContext context)
        => Task.FromResult(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Connection)));
}

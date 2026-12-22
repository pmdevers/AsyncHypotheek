using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Features.Dossiers;
using AsyncHypotheek.Tests.Support;
using Microsoft.AspNetCore.Http;

namespace AsyncHypotheek.Tests.Features.Dossiers;

public class CreateDossierTests
{
    private static async Task<DossierCreated> CreateAsync(RecordingProducer producer, InMemoryDossiernummerTeller teller, DateTimeOffset now, HypotheekgeverId? hypotheekgeverId = null)
    {
        var result = await CreateDossier.HandleAsync(producer, teller, new FakeTimeProvider(now),
            new CreateDossier.Request(MedewerkerId.New(), hypotheekgeverId ?? HypotheekgeverId.New()), CancellationToken.None);
        await Assert.That(((IStatusCodeHttpResult)result).StatusCode).IsEqualTo(202);
        return (DossierCreated)producer.Produced[^1].Value!;
    }

    [Test]
    public async Task EventDraagtHypotheekgeverId()
    {
        var gever = HypotheekgeverId.New();

        var created = await CreateAsync(new RecordingProducer(), new InMemoryDossiernummerTeller(), DateTimeOffset.UtcNow, gever);

        await Assert.That(created.HypotheekgeverId).IsEqualTo(gever);
    }

    [Test]
    public async Task ProduceertEventMetDossiernummerEnAangemaaktOp()
    {
        var producer = new RecordingProducer();
        var now = new DateTimeOffset(2026, 3, 5, 10, 0, 0, TimeSpan.Zero);

        var created = await CreateAsync(producer, new InMemoryDossiernummerTeller(), now);

        await Assert.That(producer.Produced[0].Topic).IsEqualTo(DossierProjector.EventsTopic);
        await Assert.That(created.Dossiernummer).IsEqualTo("2026-000001");
        await Assert.That(created.AangemaaktOp).IsEqualTo(now);
    }

    [Test]
    public async Task VolgnummerLooptOpPerDossier()
    {
        var producer = new RecordingProducer();
        var teller = new InMemoryDossiernummerTeller();
        var now = new DateTimeOffset(2026, 3, 5, 10, 0, 0, TimeSpan.Zero);

        var nummers = new List<string>();
        for (var i = 0; i < 3; i++)
            nummers.Add((await CreateAsync(producer, teller, now)).Dossiernummer);

        await Assert.That(nummers).IsEquivalentTo(new[] { "2026-000001", "2026-000002", "2026-000003" });
        await Assert.That(nummers.Distinct().Count()).IsEqualTo(3);
    }

    [Test]
    public async Task VolgnummerStartOpnieuwBijJaarwisselInAmsterdam()
    {
        var producer = new RecordingProducer();
        var teller = new InMemoryDossiernummerTeller();

        var voorWissel = await CreateAsync(producer, teller, new DateTimeOffset(2026, 12, 31, 22, 59, 0, TimeSpan.Zero));
        // 23:00Z is 00:00 on 1 January in Amsterdam.
        var naWissel = await CreateAsync(producer, teller, new DateTimeOffset(2026, 12, 31, 23, 0, 0, TimeSpan.Zero));
        var tweedeNaWissel = await CreateAsync(producer, teller, new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.Zero));

        await Assert.That(voorWissel.Dossiernummer).IsEqualTo("2026-000001");
        await Assert.That(naWissel.Dossiernummer).IsEqualTo("2027-000001");
        await Assert.That(tweedeNaWissel.Dossiernummer).IsEqualTo("2027-000002");
        await Assert.That(teller.AangevraagdeJaren).IsEquivalentTo(new[] { 2026, 2027, 2027 });
    }
}

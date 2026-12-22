using System.Text.Json;
using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Features.Hypotheekgevers;
using AsyncHypotheek.Adviseur.Features.Medewerkers;
using AsyncHypotheek.Adviseur.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AsyncHypotheek.Adviseur.Tests.Features.Dossiers;

public class CreateDossierTests
{
    private static readonly DateTimeOffset Nu = new(2026, 12, 31, 23, 30, 0, TimeSpan.Zero); // 00:30 on 1 Jan in Amsterdam

    private static async Task<(DossierHarness H, Guid Medewerker, Guid Gever)> SeedAsync()
    {
        var h = new DossierHarness();
        var medewerker = Guid.NewGuid(); var gever = Guid.NewGuid();
        await h.Writer.UpsertMedewerkerAsync(new MedewerkerState(medewerker, "Piet", "Pieters"), default);
        await h.Gever(gever, "Jan", "Jansen");
        return (h, medewerker, gever);
    }

    private static Task<IResult> Post(DossierHarness h, RecordingProducer p, CreateDossier.Request? r)
        => CreateDossier.HandleAsync(p, new MedewerkerQueries(h.Db), new HypotheekgeverQueries(h.Db), new FakeTimeProvider(Nu), r, default);

    [Test]
    public async Task ProducesDossierCreatedKeyedByNewDossierIdAndReturns202()
    {
        var (h, medewerker, gever) = await SeedAsync();
        using var _ = h;
        var producer = new RecordingProducer();

        var result = await Post(h, producer, new(medewerker, gever));

        var accepted = (Accepted<CreateDossier.Response>)result;
        var (topic, key, value) = producer.Produced.Single();
        await Assert.That(topic).IsEqualTo("dossier-events");
        await Assert.That(key).IsTypeOf<DossierId>();
        await Assert.That((Guid)(DossierId)key!).IsEqualTo(accepted.Value!.DossierId);
        await Assert.That(accepted.Location).IsEqualTo($"/api/dossiers/{accepted.Value.DossierId}");

        var e = (DossierCreated)value!;
        await Assert.That((Guid)e.RegiseurId).IsEqualTo(medewerker);
        await Assert.That((Guid)e.HypotheekgeverId).IsEqualTo(gever);
        await Assert.That(e.AangemaaktOp.UtcDateTime).IsEqualTo(Nu.UtcDateTime);
    }

    [Test]
    public async Task EventWireShapeIsExactlyRegiseurIdAangemaaktOpHypotheekgeverId()
    {
        var e = new DossierCreated(MedewerkerId.From(Guid.Empty), Nu, HypotheekgeverId.From(Guid.Empty));
        var json = JsonSerializer.Serialize(e);
        var names = JsonDocument.Parse(json).RootElement.EnumerateObject().Select(x => x.Name).ToArray();
        await Assert.That(names.SequenceEqual(["RegiseurId", "AangemaaktOp", "HypotheekgeverId"])).IsTrue();
        await Assert.That(json).Contains("\"RegiseurId\":\"00000000-0000-0000-0000-000000000000\"");
    }

    [Test]
    public async Task AllowsAnyExistingMedewerkerNotOnlyTheCaller()
    {
        var (h, medewerker, gever) = await SeedAsync();
        using var _ = h; // h.Me is not a known Medewerker and is not the Regiseur
        var producer = new RecordingProducer();
        await Post(h, producer, new(medewerker, gever));
        await Assert.That(producer.Produced.Count).IsEqualTo(1);
    }

    [Test]
    public async Task UnknownRegiseurIs400AndNothingIsProduced()
    {
        var (h, _, gever) = await SeedAsync();
        using var _h = h;
        var producer = new RecordingProducer();
        var result = (BadRequest<ApiError>)await Post(h, producer, new(Guid.NewGuid(), gever));
        await Assert.That(result.Value!.Code).IsEqualTo(DossierErrorCodes.RegiseurOnbekend);
        await Assert.That(producer.Produced.Count).IsEqualTo(0);
    }

    [Test]
    public async Task UnknownHypotheekgeverIs400AndNothingIsProduced()
    {
        var (h, medewerker, _) = await SeedAsync();
        using var _h = h;
        var producer = new RecordingProducer();
        var result = (BadRequest<ApiError>)await Post(h, producer, new(medewerker, Guid.NewGuid()));
        await Assert.That(result.Value!.Code).IsEqualTo(DossierErrorCodes.HypotheekgeverOnbekend);
        await Assert.That(producer.Produced.Count).IsEqualTo(0);
    }

    [Test]
    public async Task MissingOrEmptyIdsAre400()
    {
        var (h, medewerker, gever) = await SeedAsync();
        using var _h = h;
        foreach (var request in new CreateDossier.Request?[] { null, new(null, gever), new(medewerker, null), new(Guid.Empty, gever), new(medewerker, Guid.Empty) })
        {
            var producer = new RecordingProducer();
            var result = (BadRequest<ApiError>)await Post(h, producer, request);
            await Assert.That(result.Value!.Code).IsEqualTo(DossierErrorCodes.OngeldigeInvoer);
            await Assert.That(producer.Produced.Count).IsEqualTo(0);
        }
    }
}

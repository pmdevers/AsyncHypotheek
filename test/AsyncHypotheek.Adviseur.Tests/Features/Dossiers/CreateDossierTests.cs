using System.Text.Json;
using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Features.Hypotheekgevers;
using AsyncHypotheek.Adviseur.Features.Profielen;
using AsyncHypotheek.Adviseur.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AsyncHypotheek.Adviseur.Tests.Features.Dossiers;

public class CreateDossierTests
{
    private static readonly DateTimeOffset Nu = new(2026, 12, 31, 23, 30, 0, TimeSpan.Zero); // 00:30 on 1 Jan in Amsterdam

    private static async Task<(DossierHarness H, Guid Regiseur, Guid Gever)> SeedAsync()
    {
        var h = new DossierHarness();
        var regiseur = Guid.NewGuid(); var gever = Guid.NewGuid();
        await h.ActiefeAdviseur(regiseur, "Piet", "Pieters");
        await h.Gever(gever, "Jan", "Jansen");
        return (h, regiseur, gever);
    }

    private static Task<IResult> Post(DossierHarness h, RecordingProducer p, CreateDossier.Request? r)
        => CreateDossier.HandleAsync(p, h.Profielen, new HypotheekgeverQueries(h.Db), new FakeTimeProvider(Nu), r, default);

    [Test]
    public async Task ProducesDossierCreatedKeyedByNewDossierIdAndReturns202()
    {
        var (h, regiseur, gever) = await SeedAsync();
        using var _ = h;
        var producer = new RecordingProducer();

        var result = await Post(h, producer, new(regiseur, gever));

        var accepted = (Accepted<CreateDossier.Response>)result;
        var (topic, key, value) = producer.Produced.Single();
        await Assert.That(topic).IsEqualTo("dossier-events");
        await Assert.That(key).IsTypeOf<DossierId>();
        await Assert.That((Guid)(DossierId)key!).IsEqualTo(accepted.Value!.DossierId);
        await Assert.That(accepted.Location).IsEqualTo($"/api/dossiers/{accepted.Value.DossierId}");

        var e = (DossierCreated)value!;
        await Assert.That((Guid)e.RegiseurId).IsEqualTo(regiseur);
        await Assert.That((Guid)e.HypotheekgeverId).IsEqualTo(gever);
        await Assert.That(e.AangemaaktOp.UtcDateTime).IsEqualTo(Nu.UtcDateTime);
    }

    [Test]
    public async Task EventWireShapeIsExactlyRegiseurIdAangemaaktOpHypotheekgeverId()
    {
        var e = new DossierCreated(RegiseurId.From(Guid.Empty), Nu, HypotheekgeverId.From(Guid.Empty));
        var json = JsonSerializer.Serialize(e);
        var names = JsonDocument.Parse(json).RootElement.EnumerateObject().Select(x => x.Name).ToArray();
        await Assert.That(names.SequenceEqual(["RegiseurId", "AangemaaktOp", "HypotheekgeverId"])).IsTrue();
        await Assert.That(json).Contains("\"RegiseurId\":\"00000000-0000-0000-0000-000000000000\"");
    }

    [Test]
    public async Task AllowsAnyActiveAdviseurAsRegiseurNotOnlyTheCaller()
    {
        var (h, regiseur, gever) = await SeedAsync();
        using var _ = h; // h.Me is not a known Adviseur and is not the Regiseur
        var producer = new RecordingProducer();
        await Post(h, producer, new(regiseur, gever));
        await Assert.That(producer.Produced.Count).IsEqualTo(1);
    }

    [Test]
    public async Task UnknownRegiseurIs422AndNothingIsProduced()
    {
        var (h, _, gever) = await SeedAsync();
        using var _h = h;
        var producer = new RecordingProducer();
        var result = (JsonHttpResult<ApiError>)await Post(h, producer, new(Guid.NewGuid(), gever));
        await Assert.That(result.StatusCode).IsEqualTo(422);
        await Assert.That(result.Value!.Code).IsEqualTo(DossierErrorCodes.RegiseurOnbekend);
        await Assert.That(producer.Produced.Count).IsEqualTo(0);
    }

    [Test]
    public async Task InactiveRegiseurIs422RegiseurInactiefAndReactivationAllowsIt()
    {
        var (h, regiseur, gever) = await SeedAsync();
        using var _ = h;
        await h.Snapshot(regiseur, []); // deactivated: no roles
        var producer = new RecordingProducer();

        var result = (JsonHttpResult<ApiError>)await Post(h, producer, new(regiseur, gever));
        await Assert.That(result.StatusCode).IsEqualTo(422);
        await Assert.That(result.Value!.Code).IsEqualTo(DossierErrorCodes.RegiseurInactief);
        await Assert.That(producer.Produced.Count).IsEqualTo(0);

        await h.ActiefeAdviseur(regiseur);
        await Post(h, producer, new(regiseur, gever));
        await Assert.That(producer.Produced.Count).IsEqualTo(1);
    }

    [Test]
    public async Task UnknownHypotheekgeverIs400AndNothingIsProduced()
    {
        var (h, regiseur, _) = await SeedAsync();
        using var _h = h;
        var producer = new RecordingProducer();
        var result = (BadRequest<ApiError>)await Post(h, producer, new(regiseur, Guid.NewGuid()));
        await Assert.That(result.Value!.Code).IsEqualTo(DossierErrorCodes.HypotheekgeverOnbekend);
        await Assert.That(producer.Produced.Count).IsEqualTo(0);
    }

    [Test]
    public async Task MissingOrEmptyIdsAre400()
    {
        var (h, regiseur, gever) = await SeedAsync();
        using var _h = h;
        foreach (var request in new CreateDossier.Request?[] { null, new(null, gever), new(regiseur, null), new(Guid.Empty, gever), new(regiseur, Guid.Empty) })
        {
            var producer = new RecordingProducer();
            var result = (BadRequest<ApiError>)await Post(h, producer, request);
            await Assert.That(result.Value!.Code).IsEqualTo(DossierErrorCodes.OngeldigeInvoer);
            await Assert.That(producer.Produced.Count).IsEqualTo(0);
        }
    }
}

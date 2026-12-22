using System.Text.Json;
using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Features.Medewerkers;
using AsyncHypotheek.Adviseur.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AsyncHypotheek.Adviseur.Tests.Features.Dossiers;

public class ReassignDossierTests
{
    private static async Task<(DossierHarness H, Guid Dossier, Guid Target)> SeedAsync(Guid? owner = null)
    {
        var h = new DossierHarness();
        var target = Guid.NewGuid(); var dossier = Guid.NewGuid();
        await h.Writer.UpsertMedewerkerAsync(new MedewerkerState(target, "Piet", "Pieters"), default);
        await h.Dossier("2026-1-000001", regiseur: owner, id: dossier);
        return (h, dossier, target);
    }

    private static Task<IResult> Post(DossierHarness h, RecordingProducer p, Guid dossier, ReassignDossier.Request? r)
        => ReassignDossier.HandleAsync(dossier, p, h.Queries, new MedewerkerQueries(h.Db), r, default);

    [Test]
    public async Task ProducesWijzigRegiseurKeyedByDossierIdAndReturns202()
    {
        var (h, dossier, target) = await SeedAsync();
        using var _ = h;
        var producer = new RecordingProducer();

        var result = await Post(h, producer, dossier, new(target));

        var accepted = (Accepted<ReassignDossier.Response>)result;
        await Assert.That(accepted.Location).IsEqualTo($"/api/dossiers/{dossier}");
        var (topic, key, value) = producer.Produced.Single();
        await Assert.That(topic).IsEqualTo("dossier-events");
        await Assert.That((Guid)(DossierId)key!).IsEqualTo(dossier);
        await Assert.That((Guid)((WijzigRegiseur)value!).MedewerkerId).IsEqualTo(target);
    }

    [Test]
    public async Task EventWireShapeIsExactlyMedewerkerId()
    {
        var json = JsonSerializer.Serialize(new WijzigRegiseur(MedewerkerId.From(Guid.Empty)));
        await Assert.That(json).IsEqualTo("{\"MedewerkerId\":\"00000000-0000-0000-0000-000000000000\"}");
    }

    [Test]
    public async Task ForeignDossierIs404AndNothingIsProduced()
    {
        var (h, dossier, target) = await SeedAsync(owner: Guid.NewGuid());
        using var _ = h;
        var producer = new RecordingProducer();
        var result = (NotFound<ApiError>)await Post(h, producer, dossier, new(target));
        await Assert.That(result.Value!.Code).IsEqualTo(DossierErrorCodes.DossierNietGevonden);
        await Assert.That(producer.Produced.Count).IsEqualTo(0);
    }

    [Test]
    public async Task UnknownDossierIsIndistinguishableFromForeign()
    {
        var (h, _, target) = await SeedAsync();
        using var _h = h;
        var producer = new RecordingProducer();
        var result = (NotFound<ApiError>)await Post(h, producer, Guid.NewGuid(), new(target));
        await Assert.That(result.Value!.Code).IsEqualTo(DossierErrorCodes.DossierNietGevonden);
        await Assert.That(producer.Produced.Count).IsEqualTo(0);
    }

    [Test]
    public async Task UnknownTargetIs400RegiseurOnbekendAndNothingIsProduced()
    {
        var (h, dossier, _) = await SeedAsync();
        using var _h = h;
        var producer = new RecordingProducer();
        var result = (BadRequest<ApiError>)await Post(h, producer, dossier, new(Guid.NewGuid()));
        await Assert.That(result.Value!.Code).IsEqualTo(DossierErrorCodes.RegiseurOnbekend);
        await Assert.That(producer.Produced.Count).IsEqualTo(0);
    }

    [Test]
    public async Task MissingOrEmptyTargetIs400()
    {
        var (h, dossier, _) = await SeedAsync();
        using var _h = h;
        foreach (var request in new ReassignDossier.Request?[] { null, new(null), new(Guid.Empty) })
        {
            var producer = new RecordingProducer();
            var result = (BadRequest<ApiError>)await Post(h, producer, dossier, request);
            await Assert.That(result.Value!.Code).IsEqualTo(DossierErrorCodes.OngeldigeInvoer);
            await Assert.That(producer.Produced.Count).IsEqualTo(0);
        }
    }
}

using System.Text.Json;
using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Features.Hypotheekgevers;
using AsyncHypotheek.Adviseur.Features.Medewerkers;
using AsyncHypotheek.Adviseur.Tests.Support;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AsyncHypotheek.Adviseur.Tests.Features.Hypotheekgevers;

public class HypotheekgeverEndpointsTests
{
    [Test]
    public async Task CreateProducesEventWithTrimmedNamesKeyedByIdAndReturns202()
    {
        var producer = new RecordingProducer();
        var result = (Accepted<CreateHypotheekgever.Response>)await CreateHypotheekgever.HandleAsync(
            producer, new("  Jan ", " Jansen  "), default);

        var (topic, key, value) = producer.Produced.Single();
        var e = (HypotheekgeverCreated)value!;
        await Assert.That(topic).IsEqualTo("hypotheekgever-events");
        await Assert.That((Guid)(HypotheekgeverId)key!).IsEqualTo(result.Value!.HypotheekgeverId);
        await Assert.That(e.Id).IsEqualTo((HypotheekgeverId)key!);
        await Assert.That(e.Voornaam).IsEqualTo("Jan");
        await Assert.That(e.Achternaam).IsEqualTo("Jansen");
        var names = JsonDocument.Parse(JsonSerializer.Serialize(e)).RootElement.EnumerateObject().Select(x => x.Name).ToArray();
        await Assert.That(names.SequenceEqual(["Id", "Voornaam", "Achternaam"])).IsTrue();
    }

    [Test]
    [Arguments(null, "Jansen")]
    [Arguments("Jan", null)]
    [Arguments("  ", "Jansen")]
    [Arguments("Jan", "")]
    public async Task BlankNamesAre400(string? voornaam, string? achternaam)
    {
        var producer = new RecordingProducer();
        var result = (BadRequest<ApiError>)await CreateHypotheekgever.HandleAsync(producer, new(voornaam, achternaam), default);
        await Assert.That(result.Value!.Code).IsEqualTo(HypotheekgeverErrorCodes.OngeldigeInvoer);
        await Assert.That(producer.Produced.Count).IsEqualTo(0);
    }

    [Test]
    public async Task MissingBodyOrTooLongNameIs400()
    {
        var producer = new RecordingProducer();
        await Assert.That(await CreateHypotheekgever.HandleAsync(producer, null, default)).IsTypeOf<BadRequest<ApiError>>();
        await Assert.That(await CreateHypotheekgever.HandleAsync(producer, new("Jan", new string('x', 101)), default)).IsTypeOf<BadRequest<ApiError>>();
        await Assert.That(producer.Produced.Count).IsEqualTo(0);
    }

    [Test]
    public async Task ListSearchesCaseInsensitiveContainsAndLimitsTo20()
    {
        using var h = new DossierHarness();
        await h.Gever(Guid.NewGuid(), "Jan", "Jansen");
        await h.Gever(Guid.NewGuid(), "Anna", "Bakker");
        for (var i = 0; i < 25; i++) await h.Gever(Guid.NewGuid(), "Piet", $"Visser{i:D2}");
        var queries = new HypotheekgeverQueries(h.Db);

        var jan = (Ok<IReadOnlyList<HypotheekgeverItem>>)await ListHypotheekgevers.HandleAsync(queries, default, "  aNSe ");
        await Assert.That(jan.Value!.Select(x => x.Naam).SequenceEqual(["Jan Jansen"])).IsTrue();

        var alles = await queries.ZoekAsync(null, default);
        await Assert.That(alles.Count).IsEqualTo(20);
        await Assert.That((await queries.ZoekAsync("visser", default)).Count).IsEqualTo(20);
        await Assert.That((await queries.ZoekAsync("zzz", default)).Count).IsEqualTo(0);
    }

    [Test]
    public async Task MedewerkerListSearchesAndLimitsTo20()
    {
        using var h = new DossierHarness();
        await h.Writer.UpsertMedewerkerAsync(new MedewerkerState(Guid.NewGuid(), "Piet", "Pieters"), default);
        for (var i = 0; i < 25; i++)
            await h.Writer.UpsertMedewerkerAsync(new MedewerkerState(Guid.NewGuid(), "Klaas", $"Adviseur{i:D2}"), default);
        var queries = new MedewerkerQueries(h.Db);

        var piet = (Ok<IReadOnlyList<MedewerkerItem>>)await ListMedewerkers.HandleAsync(queries, default, "PIETERS");
        await Assert.That(piet.Value!.Single().Naam).IsEqualTo("Piet Pieters");
        await Assert.That((await queries.ZoekAsync("", default)).Count).IsEqualTo(20);
    }
}

using System.Text.Json;
using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Features.Hypotheekgevers;
using AsyncHypotheek.Adviseur.Features.Profielen;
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
    public async Task AdviseurListSearchesAndLimitsTo20()
    {
        using var h = new DossierHarness();
        await h.ActiefeAdviseur(Guid.NewGuid(), "Piet", "Pieters");
        for (var i = 0; i < 25; i++)
            await h.ActiefeAdviseur(Guid.NewGuid(), "Klaas", $"Adviseur{i:D2}");
        var queries = h.Profielen;

        var piet = (Ok<IReadOnlyList<AdviseurItem>>)await ListAdviseurs.HandleAsync(queries, default, "PIETERS");
        await Assert.That(piet.Value!.Single().Naam).IsEqualTo("Piet Pieters");
        await Assert.That((await queries.ZoekAsync("", default)).Count).IsEqualTo(20);
    }
}

public class InviteHypotheekgeverTests
{
    private static Task<Microsoft.AspNetCore.Http.IResult> Post(DossierHarness h, RecordingProducer p, Guid gever, InviteHypotheekgever.Request? r)
        => InviteHypotheekgever.HandleAsync(gever, p, h.Db, h.Profielen, h.Regiseur, r, default);

    [Test]
    public async Task ProducesUitnodigingKeyedByHypotheekgeverIdAndReturns202()
    {
        using var h = new DossierHarness();
        await h.ActiefeAdviseur(h.Me);
        var gever = Guid.NewGuid();
        await h.Gever(gever, "Jan", "Jansen");
        var producer = new RecordingProducer();

        var result = await Post(h, producer, gever, new(" Jan@Example.nl ", null, null));

        await Assert.That(result).IsTypeOf<Microsoft.AspNetCore.Http.HttpResults.Accepted>();
        var (topic, key, value) = producer.Produced.Single();
        await Assert.That(topic).IsEqualTo("hypotheekgever-uitnodigingen");
        await Assert.That((Guid)(HypotheekgeverId)key!).IsEqualTo(gever);
        var uitnodiging = (AsyncHypotheek.Shared.Contracts.Gebruikers.HypotheekgeverUitnodiging)value!;
        await Assert.That(uitnodiging.Email).IsEqualTo("Jan@Example.nl");
        await Assert.That(uitnodiging.Voornaam).IsEqualTo("Jan");
        await Assert.That(uitnodiging.Achternaam).IsEqualTo("Jansen");
        await Assert.That(uitnodiging.AdviseurId).IsEqualTo(h.Me);
    }

    [Test]
    public async Task RejectsMissingEmailUnknownHypotheekgeverAndInactiveAdviseur()
    {
        using var h = new DossierHarness();
        var gever = Guid.NewGuid();
        await h.Gever(gever, "Jan", "Jansen");
        var producer = new RecordingProducer();

        var zonderMail = await Post(h, producer, gever, new(null, null, null));
        await h.ActiefeAdviseur(h.Me);
        var onbekend = await Post(h, producer, Guid.NewGuid(), new("a@b.nl", null, null));
        await h.Snapshot(h.Me, []);
        var inactief = await Post(h, producer, gever, new("a@b.nl", null, null));

        await Assert.That(zonderMail).IsTypeOf<Microsoft.AspNetCore.Http.HttpResults.BadRequest<ApiError>>();
        await Assert.That(onbekend).IsTypeOf<Microsoft.AspNetCore.Http.HttpResults.NotFound<ApiError>>();
        await Assert.That(((Microsoft.AspNetCore.Http.HttpResults.JsonHttpResult<ApiError>)inactief).StatusCode).IsEqualTo(422);
        await Assert.That(producer.Produced.Count).IsEqualTo(0);
    }
}

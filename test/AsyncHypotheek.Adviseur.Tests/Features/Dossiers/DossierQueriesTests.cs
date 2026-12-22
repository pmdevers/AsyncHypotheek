using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Tests.Support;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AsyncHypotheek.Adviseur.Tests.Features.Dossiers;

public class DossierQueriesTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static async Task<DossierHarness> SeedAsync()
    {
        var h = new DossierHarness();
        var jansen = Guid.NewGuid(); var bakker = Guid.NewGuid(); var zwart = Guid.NewGuid();
        await h.Gever(jansen, "Jan", "Jansen");
        await h.Gever(bakker, "Anna", "bakker"); // lowercase: ordering is case-insensitive
        await h.Gever(zwart, "Zoe", "Zwart");
        await h.Dossier("2026-000001", T0.AddDays(1), hypotheekgever: jansen);
        await h.Dossier("2026-000002", T0.AddDays(3), hypotheekgever: bakker, offerte: true);
        await h.Dossier("2026-000003", T0.AddDays(2), hypotheekgever: zwart);
        await h.Dossier("2026-000004", T0.AddDays(2), hypotheekgever: jansen); // same name and same date as 000001/000003
        await h.Dossier("2026-000005", T0.AddDays(9), regiseur: Guid.NewGuid(), hypotheekgever: jansen); // foreign
        return h;
    }

    private static string[] Nummers(DossierPagina p) => p.Items.Select(x => x.Dossiernummer).ToArray();

    [Test]
    public async Task DefaultSortIsAchternaamCaseInsensitiveWithDossiernummerTiebreak()
    {
        using var h = await SeedAsync();
        var page = await h.Queries.ListAsync(null, DossierSortering.Achternaam, null, 1, 25, default);
        await Assert.That(Nummers(page).SequenceEqual(["2026-000002", "2026-000001", "2026-000004", "2026-000003"])).IsTrue();
    }

    [Test]
    public async Task AangemaaktSortsNewestFirstWithDossiernummerTiebreak()
    {
        using var h = await SeedAsync();
        var page = await h.Queries.ListAsync(null, DossierSortering.Aangemaakt, null, 1, 25, default);
        await Assert.That(Nummers(page).SequenceEqual(["2026-000002", "2026-000003", "2026-000004", "2026-000001"])).IsTrue();
    }

    [Test]
    public async Task ZoekMatchesNameCaseInsensitiveContains()
    {
        using var h = await SeedAsync();
        var page = await h.Queries.ListAsync("ANSE", DossierSortering.Achternaam, null, 1, 25, default);
        await Assert.That(Nummers(page).SequenceEqual(["2026-000001", "2026-000004"])).IsTrue();
        await Assert.That(page.Totaal).IsEqualTo(2);
    }

    [Test]
    public async Task ZoekMatchesDossiernummerContains()
    {
        using var h = await SeedAsync();
        var page = await h.Queries.ListAsync("000003", DossierSortering.Achternaam, null, 1, 25, default);
        await Assert.That(Nummers(page).SequenceEqual(["2026-000003"])).IsTrue();
    }

    [Test]
    public async Task ZoekTreatsWildcardsLiterally()
    {
        using var h = await SeedAsync();
        var page = await h.Queries.ListAsync("%", DossierSortering.Achternaam, null, 1, 25, default);
        await Assert.That(page.Totaal).IsEqualTo(0);
    }

    [Test]
    public async Task StatusFilterCombinesWithZoekUsingAnd()
    {
        using var h = await SeedAsync();
        var offerte = await h.Queries.ListAsync(null, DossierSortering.Achternaam, DossierStatus.OfferteAangevraagd, 1, 25, default);
        await Assert.That(Nummers(offerte).SequenceEqual(["2026-000002"])).IsTrue();

        var none = await h.Queries.ListAsync("jansen", DossierSortering.Achternaam, DossierStatus.OfferteAangevraagd, 1, 25, default);
        await Assert.That(none.Totaal).IsEqualTo(0);
        var open = await h.Queries.ListAsync("jansen", DossierSortering.Achternaam, DossierStatus.Open, 1, 25, default);
        await Assert.That(open.Totaal).IsEqualTo(2);
    }

    [Test]
    public async Task OffsetPagingNeverSkipsOrRepeatsRowsWithEqualSortKeys()
    {
        using var h = await SeedAsync();
        foreach (var sort in new[] { DossierSortering.Achternaam, DossierSortering.Aangemaakt })
        {
            var all = Nummers(await h.Queries.ListAsync(null, sort, null, 1, 25, default));
            var paged = new List<string>();
            for (var p = 1; p <= 4; p++)
                paged.AddRange(Nummers(await h.Queries.ListAsync(null, sort, null, p, 1, default)));
            await Assert.That(paged.SequenceEqual(all)).IsTrue();
        }

        var beyond = await h.Queries.ListAsync(null, DossierSortering.Achternaam, null, 3, 3, default);
        await Assert.That(beyond.Items.Count).IsEqualTo(0);
        await Assert.That(beyond.Totaal).IsEqualTo(4);
    }

    [Test]
    public async Task ListOnlyReturnsTheCurrentRegiseursDossiers()
    {
        using var h = await SeedAsync();
        var page = await h.Queries.ListAsync(null, DossierSortering.Achternaam, null, 1, 25, default);
        await Assert.That(Nummers(page)).DoesNotContain("2026-000005");
        await Assert.That(page.Totaal).IsEqualTo(4);
    }

    [Test]
    public async Task DetailOfAForeignOrUnknownDossierReturns404()
    {
        using var h = await SeedAsync();
        var foreign = h.Db.Dossiers.Single(x => x.Dossiernummer == "2026-000005").Id;
        var mine = h.Db.Dossiers.Single(x => x.Dossiernummer == "2026-000001").Id;

        var foreignResult = await GetDossier.HandleAsync(foreign, h.Queries, default);
        var unknownResult = await GetDossier.HandleAsync(Guid.NewGuid(), h.Queries, default);
        var ownResult = await GetDossier.HandleAsync(mine, h.Queries, default);

        await Assert.That(foreignResult is NotFound<ApiError>).IsTrue();
        await Assert.That(unknownResult is NotFound<ApiError>).IsTrue();
        await Assert.That(ownResult is Ok<GetDossier.Response>).IsTrue();
        using var legacyJson = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(
            ((Ok<GetDossier.Response>)ownResult).Value, System.Text.Json.JsonSerializerOptions.Web));
        await Assert.That(legacyJson.RootElement.TryGetProperty("financieringIds", out _)).IsFalse();
    }

    [Test]
    public async Task GreenfieldDetailUsesLatestLinksAndMovesThemToTheNewRegiseur()
    {
        using var h = new DossierHarness(aanvragen: true);
        var eerste = Guid.NewGuid();
        var tweede = Guid.NewGuid();
        var volgendeRegiseur = Guid.NewGuid();
        var state = new DossierState(Guid.NewGuid(), "2026-000001", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            h.Me, Guid.Empty, [], Guid.Empty);
        await h.Writer.UpsertDossierAsync(state, default);
        var leeg = await h.Queries.FindDetailAsync(state.Id, default);
        await Assert.That(leeg!.FinancieringIds!.Length).IsEqualTo(0);

        state = state with { Financieringen = [eerste, tweede] };
        await h.Writer.UpsertDossierAsync(state, default);
        await h.Writer.UpsertDossierAsync(state, default);
        var eigen = await h.Queries.FindDetailAsync(state.Id, default);
        await Assert.That(eigen!.FinancieringIds!.SequenceEqual([eerste, tweede])).IsTrue();
        await Assert.That(await h.QueriesAs(volgendeRegiseur).FindDetailAsync(state.Id, default)).IsNull();

        // The Redis snapshot can get ahead of the scoped SQL row during a handover.
        state = state with { RegiseurId = volgendeRegiseur };
        await h.Financieringen.ProjecteerAsync(state, default);
        var onderweg = await h.Queries.FindDetailAsync(state.Id, default);
        await Assert.That(onderweg!.FinancieringIds!.Length).IsEqualTo(0);

        await h.Writer.UpsertDossierAsync(state, default);
        await Assert.That(await h.Queries.FindDetailAsync(state.Id, default)).IsNull();
        var overgedragen = await h.QueriesAs(volgendeRegiseur).FindDetailAsync(state.Id, default);
        await Assert.That(overgedragen!.FinancieringIds!.SequenceEqual([eerste, tweede])).IsTrue();
    }

    [Test]
    [Arguments("Bogus", null)]
    [Arguments("1", null)]
    [Arguments("", "bogus")]
    public async Task InvalidStatusOrSortReturns400WithErrorCode(string status, string? sorteer)
    {
        using var h = new DossierHarness();

        var result = await ListDossiers.HandleAsync(h.Queries, default, status: status, sorteer: sorteer);

        var bad = (BadRequest<ApiError>)result;
        await Assert.That(bad.Value!.Code).IsEqualTo(sorteer is null ? DossierErrorCodes.OngeldigeStatus : DossierErrorCodes.OngeldigeSortering);
    }

    [Test]
    [Arguments(0, 25)]
    [Arguments(1, 0)]
    [Arguments(1, 101)]
    public async Task InvalidPagingReturns400(int pagina, int grootte)
    {
        using var h = new DossierHarness();

        var result = await ListDossiers.HandleAsync(h.Queries, default, pagina: pagina, grootte: grootte);

        await Assert.That(result is BadRequest<ApiError>).IsTrue();
    }

    [Test]
    public async Task ValidStatusAndSortAreAcceptedCaseInsensitively()
    {
        using var h = await SeedAsync();

        var result = await ListDossiers.HandleAsync(h.Queries, default, status: "offerteaangevraagd", sorteer: "Aangemaakt");

        var ok = (Ok<ListDossiers.Response>)result;
        await Assert.That(ok.Value!.Items.Count).IsEqualTo(1);
        await Assert.That(ok.Value.Items[0].Status).IsEqualTo("OfferteAangevraagd");
    }
}

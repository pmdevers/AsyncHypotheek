using System.Text.Json;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Tests.Support;

namespace AsyncHypotheek.Adviseur.Tests.Features.Dossiers;

public class DossierReadModelTests
{
    [Test]
    public async Task UpsertingTheSameDossierTwiceIsIdempotent()
    {
        using var h = new DossierHarness();
        var id = Guid.NewGuid();

        await h.Dossier("2026-000001", id: id, financieringen: 2);
        await h.Dossier("2026-000001", id: id, financieringen: 2);

        var page = await h.Queries.ListAsync(null, DossierSortering.Achternaam, null, 1, 25, default);
        await Assert.That(page.Totaal).IsEqualTo(1);
        await Assert.That(page.Items[0].AantalFinancieringen).IsEqualTo(2);
    }

    [Test]
    public async Task LaterStateOverwritesCountAndStatus()
    {
        using var h = new DossierHarness();
        var id = Guid.NewGuid();
        await h.Dossier("2026-000001", id: id, financieringen: 1);
        await h.Dossier("2026-000001", id: id, financieringen: 3, offerte: true);

        var row = await h.Queries.FindAsync(id, default);
        await Assert.That(row!.AantalFinancieringen).IsEqualTo(3);
        await Assert.That(row.Status).IsEqualTo(DossierStatus.OfferteAangevraagd);
    }

    [Test]
    public async Task StatusIsOpenUntilOfferteAangevraagdDoorIsSet()
    {
        using var h = new DossierHarness();
        var open = Guid.NewGuid();
        await h.Dossier("2026-000001", id: open);

        await Assert.That((await h.Queries.FindAsync(open, default))!.Status).IsEqualTo(DossierStatus.Open);
    }

    [Test]
    public async Task DossierArrivingBeforeNamesHasEmptyNamesUntilTheyArrive()
    {
        using var h = new DossierHarness();
        var gever = Guid.NewGuid();
        var id = Guid.NewGuid();
        await h.Dossier("2026-000001", id: id, hypotheekgever: gever);

        var before = await h.Queries.FindAsync(id, default);
        await Assert.That(before!.HypotheekgeverNaam).IsEqualTo("");
        await Assert.That(before.RegiseurNaam).IsEqualTo("");

        await h.Gever(gever, "Jan", "Jansen");
        await h.Writer.UpsertMedewerkerAsync(new MedewerkerState(h.Me, "Piet", "Pieters"), default);

        var after = await h.Queries.FindAsync(id, default);
        await Assert.That(after!.HypotheekgeverNaam).IsEqualTo("Jan Jansen");
        await Assert.That(after.RegiseurNaam).IsEqualTo("Piet Pieters");
    }

    [Test]
    public async Task NamesArrivingBeforeDossierAreDenormalisedOnInsert()
    {
        using var h = new DossierHarness();
        var gever = Guid.NewGuid();
        await h.Gever(gever, "Jan", "Jansen");
        await h.Writer.UpsertMedewerkerAsync(new MedewerkerState(h.Me, "Piet", "Pieters"), default);
        var id = Guid.NewGuid();

        await h.Dossier("2026-000001", id: id, hypotheekgever: gever);

        var row = await h.Queries.FindAsync(id, default);
        await Assert.That(row!.HypotheekgeverNaam).IsEqualTo("Jan Jansen");
        await Assert.That(row.HypotheekgeverAchternaam).IsEqualTo("Jansen");
        await Assert.That(row.RegiseurNaam).IsEqualTo("Piet Pieters");
    }

    [Test]
    public async Task HypotheekgeverNameUpdateRefreshesAllItsRowsOnly()
    {
        using var h = new DossierHarness();
        var gever = Guid.NewGuid();
        var other = Guid.NewGuid();
        var a = Guid.NewGuid(); var b = Guid.NewGuid(); var c = Guid.NewGuid();
        await h.Gever(gever, "Jan", "Jansen");
        await h.Gever(other, "Kees", "Klein");
        await h.Dossier("2026-000001", id: a, hypotheekgever: gever);
        await h.Dossier("2026-000002", id: b, hypotheekgever: gever);
        await h.Dossier("2026-000003", id: c, hypotheekgever: other);

        await h.Gever(gever, "Jan", "Jansen-de Vries");
        await h.Gever(gever, "Jan", "Jansen-de Vries"); // replay

        await Assert.That((await h.Queries.FindAsync(a, default))!.HypotheekgeverNaam).IsEqualTo("Jan Jansen-de Vries");
        await Assert.That((await h.Queries.FindAsync(b, default))!.HypotheekgeverAchternaam).IsEqualTo("Jansen-de Vries");
        await Assert.That((await h.Queries.FindAsync(c, default))!.HypotheekgeverNaam).IsEqualTo("Kees Klein");
    }

    [Test]
    public async Task MedewerkerNameUpdateRefreshesRegiseurNameOnTheirRows()
    {
        using var h = new DossierHarness();
        var id = Guid.NewGuid();
        await h.Writer.UpsertMedewerkerAsync(new MedewerkerState(h.Me, "Piet", "Pieters"), default);
        await h.Dossier("2026-000001", id: id);

        await h.Writer.UpsertMedewerkerAsync(new MedewerkerState(h.Me, "Pieter", "Pieters"), default);

        await Assert.That((await h.Queries.FindAsync(id, default))!.RegiseurNaam).IsEqualTo("Pieter Pieters");
    }

    [Test]
    public async Task WijzigRegiseurMovesTheRowBetweenLists()
    {
        using var h = new DossierHarness();
        var other = Guid.NewGuid();
        var id = Guid.NewGuid();
        await h.Dossier("2026-000001", id: id);
        await Assert.That((await h.Queries.ListAsync(null, DossierSortering.Achternaam, null, 1, 25, default)).Totaal).IsEqualTo(1);

        await h.Dossier("2026-000001", id: id, regiseur: other); // state change of RegiseurId

        await Assert.That((await h.Queries.ListAsync(null, DossierSortering.Achternaam, null, 1, 25, default)).Totaal).IsEqualTo(0);
        await Assert.That((await h.Queries.FindAsync(id, default))).IsNull();
        await Assert.That((await h.QueriesAs(other).ListAsync(null, DossierSortering.Achternaam, null, 1, 25, default)).Totaal).IsEqualTo(1);
        await Assert.That((await h.QueriesAs(other).FindAsync(id, default))).IsNotNull();
    }

    [Test]
    public async Task DossierWithADossiernummerOfAnotherDossierIsSkipped()
    {
        using var h = new DossierHarness();
        var first = Guid.NewGuid();
        await h.Dossier("2026-000001", id: first);

        await h.Dossier("2026-000001"); // different id, same nummer

        await Assert.That((await h.Queries.ListAsync(null, DossierSortering.Achternaam, null, 1, 25, default)).Totaal).IsEqualTo(1);
    }

    [Test]
    public async Task InvalidStatesAreSkippedWithoutThrowing()
    {
        using var h = new DossierHarness();
        await h.Writer.UpsertDossierAsync(new DossierState(Guid.Empty, "2026-000001", DateTimeOffset.UnixEpoch, h.Me, Guid.Empty, null, Guid.Empty), default);
        await h.Writer.UpsertDossierAsync(new DossierState(Guid.NewGuid(), " ", DateTimeOffset.UnixEpoch, h.Me, Guid.Empty, null, Guid.Empty), default);
        await h.Writer.UpsertMedewerkerAsync(new MedewerkerState(Guid.Empty, "x", "y"), default);

        await Assert.That((await h.Queries.ListAsync(null, DossierSortering.Achternaam, null, 1, 25, default)).Totaal).IsEqualTo(0);
    }

    [Test]
    public async Task StateContractsReadTheProducersJson()
    {
        var id = Guid.NewGuid(); var me = Guid.NewGuid();
        var json = $$"""
            {"Id":"{{id}}","Dossiernummer":"2026-000123","AangemaaktOp":"2026-03-01T10:00:00+00:00",
             "RegiseurId":"{{me}}","HypotheekgeverId":"{{Guid.Empty}}","Financieringen":["{{Guid.NewGuid()}}"],
             "OfferteAangevraagdDoor":"{{Guid.Empty}}","Onbekend":1}
            """;

        var state = JsonSerializer.Deserialize<DossierState>(json)!;

        await Assert.That(state.Id).IsEqualTo(id);
        await Assert.That(state.Dossiernummer).IsEqualTo("2026-000123");
        await Assert.That(state.RegiseurId).IsEqualTo(me);
        await Assert.That(state.Financieringen!.Count).IsEqualTo(1);

        var medewerker = JsonSerializer.Deserialize<MedewerkerState>(
            $$"""{"Id":"{{me}}","Voornaam":"Piet","Achternaam":"Pieters","Email":"p@example.com"}""")!;
        await Assert.That(medewerker.Achternaam).IsEqualTo("Pieters");

        var gever = JsonSerializer.Deserialize<HypotheekgeverState>($$"""{"Id":"{{id}}"}""")!;
        await Assert.That(gever.Voornaam).IsNull();
    }
}

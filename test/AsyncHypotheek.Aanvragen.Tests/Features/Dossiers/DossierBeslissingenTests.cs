using AsyncHypotheek.Aanvragen.Features.Dossiers;
using AsyncHypotheek.Shared.Contracts.Aanvragen;

namespace AsyncHypotheek.Aanvragen.Tests.Features.Dossiers;

public class DossierBeslissingenTests
{
    [Test]
    public async Task WeigertIndieningDoorDeVorigeRegisseur()
    {
        var vorigeRegisseur = Guid.NewGuid();
        var dossier = new DossierStand(Guid.NewGuid(), "A-000001", DateTimeOffset.UnixEpoch,
            Guid.NewGuid(), Guid.NewGuid(), [Guid.NewGuid()], Guid.Empty);
        var verzoek = new DossierVerzoek(Guid.NewGuid(), dossier.Id, vorigeRegisseur,
            DossierActie.OfferteAanvragen, FinancieringId: dossier.Financieringen[0]);

        var uitkomst = DossierBeslissingen.Beslis(verzoek, dossier, new(), DateTimeOffset.UnixEpoch).Uitkomst;

        await Assert.That(uitkomst.Geslaagd).IsFalse();
        await Assert.That(uitkomst.Code).IsEqualTo("niet-toegestaan");
        await Assert.That(uitkomst.VerzoekId).IsEqualTo(verzoek.VerzoekId);
    }

    [Test]
    public async Task VerraadtNietDatEenFinancieringAanEenAnderDossierGebondenIs()
    {
        var regisseur = Guid.NewGuid();
        var dossier = new DossierStand(Guid.NewGuid(), "A-000001", DateTimeOffset.UnixEpoch,
            regisseur, Guid.NewGuid(), [], Guid.Empty);
        var financiering = Guid.NewGuid();
        var verzoek = new DossierVerzoek(Guid.NewGuid(), dossier.Id, regisseur, DossierActie.FinancieringKoppelen,
            FinancieringId: financiering);

        var onbekend = DossierBeslissingen.Beslis(verzoek, dossier, new(), DateTimeOffset.UnixEpoch);
        var andereBinding = DossierBeslissingen.Beslis(verzoek, dossier,
            new(Financiering: new(1, 1, Guid.NewGuid(), financiering, true, null)), DateTimeOffset.UnixEpoch);

        await Assert.That(andereBinding.Uitkomst).IsEqualTo(onbekend.Uitkomst);
        await Assert.That(andereBinding.Uitkomst.Geslaagd).IsFalse();
        await Assert.That(andereBinding.NieuweStand).IsNull();
    }

    [Test]
    public async Task OverdrachtNaIndieningWijzigtDeIndienerNiet()
    {
        var oudeRegisseur = Guid.NewGuid();
        var nieuweRegisseur = Guid.NewGuid();
        var dossier = new DossierStand(Guid.NewGuid(), "A-000001", DateTimeOffset.UnixEpoch,
            oudeRegisseur, Guid.NewGuid(), [Guid.NewGuid()], oudeRegisseur);
        var verzoek = new DossierVerzoek(Guid.NewGuid(), dossier.Id, oudeRegisseur, DossierActie.RegisseurWijzigen,
            RegisseurId: nieuweRegisseur);

        var besluit = DossierBeslissingen.Beslis(verzoek, dossier, new(), DateTimeOffset.UnixEpoch);

        await Assert.That(besluit.Uitkomst.Geslaagd).IsTrue();
        await Assert.That(besluit.NieuweStand!.RegiseurId).IsEqualTo(nieuweRegisseur);
        await Assert.That(besluit.NieuweStand.OfferteAangevraagdDoor).IsEqualTo(oudeRegisseur);
        await Assert.That(besluit.Indiening).IsNull();
    }

    [Test]
    public async Task AndereAdviseurKanAlleenOvernemenVanDeGemeldeInactieveRegiseur()
    {
        var inactieveRegiseur = Guid.NewGuid();
        var overnemer = Guid.NewGuid();
        var dossier = new DossierStand(Guid.NewGuid(), "A-000001", DateTimeOffset.UnixEpoch,
            inactieveRegiseur, Guid.NewGuid(), [], Guid.Empty);
        var verzoek = new DossierVerzoek(Guid.NewGuid(), dossier.Id, overnemer, DossierActie.RegisseurWijzigen,
            RegisseurId: overnemer, OvernameVan: inactieveRegiseur);

        var overname = DossierBeslissingen.Beslis(verzoek, dossier, new(), DateTimeOffset.UnixEpoch);
        var zonderOvername = DossierBeslissingen.Beslis(verzoek with { OvernameVan = null }, dossier, new(), DateTimeOffset.UnixEpoch);
        var verouderd = DossierBeslissingen.Beslis(verzoek with { OvernameVan = Guid.NewGuid() }, dossier, new(), DateTimeOffset.UnixEpoch);
        var andereActie = DossierBeslissingen.Beslis(
            verzoek with { Actie = DossierActie.FinancieringKoppelen, FinancieringId = Guid.NewGuid() },
            dossier, new(), DateTimeOffset.UnixEpoch);

        await Assert.That(overname.Uitkomst.Geslaagd).IsTrue();
        await Assert.That(overname.NieuweStand!.RegiseurId).IsEqualTo(overnemer);
        await Assert.That(zonderOvername.Uitkomst.Code).IsEqualTo("niet-toegestaan");
        await Assert.That(verouderd.Uitkomst.Code).IsEqualTo("niet-toegestaan");
        await Assert.That(andereActie.Uitkomst.Code).IsEqualTo("niet-toegestaan");
    }

    [Test]
    public async Task IndieningVereistHetRegiseurSnapshotVanDeIndiener()
    {
        var regiseur = Guid.NewGuid();
        var dossier = new DossierStand(Guid.NewGuid(), "A-000001", DateTimeOffset.UnixEpoch,
            regiseur, Guid.NewGuid(), [Guid.NewGuid()], Guid.Empty);
        var verzoek = new DossierVerzoek(Guid.NewGuid(), dossier.Id, regiseur, DossierActie.OfferteAanvragen,
            FinancieringId: dossier.Financieringen[0]);

        var zonder = DossierBeslissingen.Beslis(verzoek, dossier, new(), DateTimeOffset.UnixEpoch);
        var anderePersoon = DossierBeslissingen.Beslis(
            verzoek with { Regiseur = new(Guid.NewGuid(), "A", "B", "a@example.test") }, dossier, new(), DateTimeOffset.UnixEpoch);

        await Assert.That(zonder.Uitkomst.Geslaagd).IsFalse();
        await Assert.That(anderePersoon.Uitkomst.Geslaagd).IsFalse();
        await Assert.That(zonder.Indiening).IsNull();
        await Assert.That(anderePersoon.Indiening).IsNull();
    }
}

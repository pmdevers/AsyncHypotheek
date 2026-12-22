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

        var uitkomst = DossierBeslissingen.Beslis(verzoek, dossier, new(true), DateTimeOffset.UnixEpoch).Uitkomst;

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

        var onbekend = DossierBeslissingen.Beslis(verzoek, dossier, new(true), DateTimeOffset.UnixEpoch);
        var andereBinding = DossierBeslissingen.Beslis(verzoek, dossier,
            new(true, Financiering: new(1, 1, Guid.NewGuid(), financiering, true, null)), DateTimeOffset.UnixEpoch);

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

        var besluit = DossierBeslissingen.Beslis(verzoek, dossier,
            new(true, new(nieuweRegisseur, null, null, null)), DateTimeOffset.UnixEpoch);

        await Assert.That(besluit.Uitkomst.Geslaagd).IsTrue();
        await Assert.That(besluit.NieuweStand!.RegiseurId).IsEqualTo(nieuweRegisseur);
        await Assert.That(besluit.NieuweStand.OfferteAangevraagdDoor).IsEqualTo(oudeRegisseur);
        await Assert.That(besluit.Indiening).IsNull();
    }
}

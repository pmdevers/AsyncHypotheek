using AsyncHypotheek.FinancielePositie.Domain;
using AsyncHypotheek.Shared.Contracts.Aanvragen;

namespace AsyncHypotheek.FinancielePositie.Tests;

public class DossierbindingTests
{
    [Test]
    [Arguments(200)]
    [Arguments(201)]
    public async Task OnafhankelijkTotaalMoetOvereenkomenMetAlleLeningdelen(int totaal)
    {
        var verzoek = MaakVerzoek(totaal);

        var binding = Dossierbinding.ProbeerVastTeLeggen(verzoek.FinancieringId, verzoek);

        if (totaal == 201)
        {
            await Assert.That(binding).IsNull();
            return;
        }

        var bevestiging = binding!.MaakBevestiging();
        await Assert.That(bevestiging.FinancieringId).IsEqualTo(verzoek.FinancieringId);
        await Assert.That(bevestiging.DossierId).IsEqualTo(verzoek.DossierId);
        await Assert.That(bevestiging.Bronversie).IsEqualTo(1L);
        await Assert.That(bevestiging.Beeld!.TotaalTeFinancieren.Bedrag).IsEqualTo(200m);
        await Assert.That(bevestiging.Beeld.Leningdelen.Length).IsEqualTo(2);
        await Assert.That(bevestiging.Beeld.Leningdelen[0].Einddatum).IsEqualTo(new DateOnly(2036, 1, 15));
    }

    [Test]
    public async Task DubbeleLeningdeelIdMagNietMeetellenOokAlsHetTotaalKlopt()
    {
        var verzoek = MaakVerzoek();
        verzoek.Opzet.Leningdelen[1] = verzoek.Opzet.Leningdelen[1] with
        {
            LeningdeelId = verzoek.Opzet.Leningdelen[0].LeningdeelId
        };
        await Assert.That(Dossierbinding.ProbeerVastTeLeggen(verzoek.FinancieringId, verzoek)).IsNull();
    }

    [Test]
    public async Task BedragenInVerschillendeValutasMogenNietMeetellenOokAlsHetTotaalKlopt()
    {
        var verzoek = MaakVerzoek();
        verzoek.Opzet.Leningdelen[1] = verzoek.Opzet.Leningdelen[1] with { Leenbedrag = new(120m, "USD") };
        await Assert.That(Dossierbinding.ProbeerVastTeLeggen(verzoek.FinancieringId, verzoek)).IsNull();
    }

    internal static FinancieringVoorDossier MaakVerzoek(int totaal = 200) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new(new(totaal, "EUR"),
        [
            new(Guid.NewGuid(), new DateOnly(2026, 1, 15), 120, 60, new(80m, "EUR")),
            new(Guid.NewGuid(), new DateOnly(2026, 1, 15), 240, 120, new(120m, "EUR"))
        ]));
}

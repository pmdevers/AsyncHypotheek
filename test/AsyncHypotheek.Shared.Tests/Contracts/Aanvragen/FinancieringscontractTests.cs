using System.Text.Json;
using AsyncHypotheek.Shared.Contracts.Aanvragen;

namespace AsyncHypotheek.Shared.Tests.Contracts.Aanvragen;

public class FinancieringscontractTests
{
    private const string Bevestiging = """
        {
          "Schemaversie": 1,
          "Bronversie": 4,
          "DossierId": "11a5c217-5019-42bd-a2cd-c99124f1b1e2",
          "FinancieringId": "8915c960-3bef-4c33-9d5a-4a760959caf6",
          "Beschikbaar": true,
          "Beeld": {
            "FinancieringId": "8915c960-3bef-4c33-9d5a-4a760959caf6",
            "TotaalTeFinancieren": { "Bedrag": 180000.25, "Valuta": "EUR" },
            "Leningdelen": [{
              "LeningdeelId": "dee07c1c-0678-4efb-988a-4422b6fcd218",
              "FinancieringId": "8915c960-3bef-4c33-9d5a-4a760959caf6",
              "Startdatum": "2026-01-31",
              "Einddatum": "2056-01-31",
              "LooptijdInMaanden": 360,
              "RentevasteperiodeInMaanden": 120,
              "Leenbedrag": { "Bedrag": 180000.25, "Valuta": "EUR" }
            }]
          },
          "ToekomstigVeld": true
        }
        """;

    [Test]
    public async Task BevestigingLeestExacteBedragenEnAccepteertAdditieveVelden()
    {
        var bericht = JsonSerializer.Deserialize<BevestigdeFinanciering>(Bevestiging)!;

        await Assert.That(bericht.Beeld!.TotaalTeFinancieren.Bedrag).IsEqualTo(180000.25m);
        await Assert.That(bericht.Beeld.Leningdelen.Single().Einddatum).IsEqualTo(new DateOnly(2056, 1, 31));
        await Assert.That(Financieringscontrole.IsVolledig(bericht.Beeld)).IsTrue();
    }

    [Test]
    [Arguments("\"Bedrag\": 180000.25", "\"Bedrag\": 179999.25")]
    [Arguments("\"Einddatum\": \"2056-01-31\"", "\"Einddatum\": \"2056-02-01\"")]
    public async Task InconsistentDossierbeeldUitDeBronIsNietVolledig(string oorspronkelijk, string afwijkend)
    {
        var index = Bevestiging.LastIndexOf(oorspronkelijk, StringComparison.Ordinal);
        var json = string.Concat(Bevestiging.AsSpan(0, index), afwijkend, Bevestiging.AsSpan(index + oorspronkelijk.Length));
        var bericht = JsonSerializer.Deserialize<BevestigdeFinanciering>(json)!;

        await Assert.That(Financieringscontrole.IsVolledig(bericht.Beeld)).IsFalse();
    }
}

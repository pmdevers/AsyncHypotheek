using AsyncHypotheek.Shared.Contracts.Aanvragen;
using System.Text.Json;

namespace AsyncHypotheek.FinancielePositie.Domain;

public sealed class Dossierbinding
{
    private Dossierbinding() { }

    public Guid FinancieringId { get; private init; }
    public Guid DossierId { get; private init; }
    public Guid VerzoekId { get; private init; }
    public int Schemaversie { get; private init; }
    public long Bronversie { get; private init; }
    internal string BeeldJson { get; private init; } = null!;
    internal bool Gepubliceerd { get; private set; }

    public static Dossierbinding? ProbeerVastTeLeggen(Guid sleutel, FinancieringVoorDossier? verzoek)
    {
        if (verzoek is null || verzoek.VerzoekId == Guid.Empty || verzoek.DossierId == Guid.Empty
            || sleutel != verzoek.FinancieringId
            || !Financieringscontrole.ProbeerBevestigen(sleutel, verzoek.Opzet, out var beeld))
            return null;

        return new Dossierbinding
        {
            FinancieringId = sleutel,
            DossierId = verzoek.DossierId,
            VerzoekId = verzoek.VerzoekId,
            Schemaversie = 1,
            Bronversie = 1,
            BeeldJson = JsonSerializer.Serialize(beeld)
        };
    }

    public BevestigdeFinanciering MaakBevestiging() =>
        new(Schemaversie, Bronversie, DossierId, FinancieringId, true,
            JsonSerializer.Deserialize<Financieringsbeeld>(BeeldJson));

    internal void MarkeerGepubliceerd() => Gepubliceerd = true;
}

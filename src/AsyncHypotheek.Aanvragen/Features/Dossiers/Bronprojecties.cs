using System.Text.Json;
using AsyncHypotheek.Aanvragen.Infrastructure.Storage;
using AsyncHypotheek.Shared.Contracts.Aanvragen;

namespace AsyncHypotheek.Aanvragen.Features.Dossiers;

public sealed class Bronprojecties(AanvragenTransacties transacties)
{
    public Task VerwerkFinancieringAsync(BevestigdeFinanciering bron, CancellationToken ct)
    {
        if (bron.FinancieringId == Guid.Empty || bron.Bronversie < 1)
            return Task.CompletedTask;

        return transacties.VoerUitAsync(async (db, token) =>
        {
            var bestaand = await db.Financieringen.FindAsync([bron.FinancieringId], token);
            if (bestaand is not null && bron.Bronversie <= bestaand.Bronversie)
                return;

            if (bestaand is null)
            {
                if (bron.DossierId == Guid.Empty)
                    return;
                bestaand = new() { Id = bron.FinancieringId, DossierId = bron.DossierId };
                db.Financieringen.Add(bestaand);
            }

            // Even a newer unusable revision supersedes the earlier snapshot. A source
            // cannot move the fixed binding to another dossier by sending a newer revision.
            bestaand.Bronversie = bron.Bronversie;
            bestaand.Schemaversie = bron.Schemaversie;
            bestaand.Beschikbaar = bron.Schemaversie == 1 && bestaand.DossierId == bron.DossierId && bron.Beschikbaar;
            bestaand.BeeldJson = bestaand.Beschikbaar && bron.Beeld?.FinancieringId == bron.FinancieringId
                && Financieringscontrole.IsVolledig(bron.Beeld) ? JsonSerializer.Serialize(bron.Beeld) : null;
        }, ct);
    }

    public Task VerwerkMedewerkerAsync(Guid id, MedewerkerStand? bron, int partitie, long offset, CancellationToken ct)
        => VerwerkPersoonAsync(InkomendePersoon(Persoonsoort.Medewerker, id, bron, partitie, offset), ct);

    public Task VerwerkHypotheekgeverAsync(Guid id, HypotheekgeverStand? bron, int partitie, long offset, CancellationToken ct)
        => VerwerkPersoonAsync(InkomendePersoon(Persoonsoort.Hypotheekgever, id,
            bron is null ? null : new(id, bron.Voornaam, bron.Achternaam, null), partitie, offset), ct);

    private static Persoon InkomendePersoon(Persoonsoort soort, Guid id, MedewerkerStand? bron, int partitie, long offset)
        => new()
        {
            Soort = soort, Id = id, Partitie = partitie, Offset = offset, Verwijderd = bron is null,
            Voornaam = bron?.Voornaam, Achternaam = bron?.Achternaam, Email = bron?.Email
        };

    private Task VerwerkPersoonAsync(Persoon stand, CancellationToken ct)
        => transacties.VoerUitAsync(async (db, token) =>
        {
            var persoon = await db.Personen.FindAsync([stand.Soort, stand.Id], token);
            if (persoon is null)
            {
                db.Personen.Add(stand);
                return;
            }
            if (persoon.Partitie == stand.Partitie && persoon.Offset < stand.Offset)
                db.Entry(persoon).CurrentValues.SetValues(stand);
        }, ct);
}

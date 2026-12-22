using AsyncHypotheek.Adviseur.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

/// <summary>
/// Write side of the Dossier read model: idempotent upserts by id from the <c>dossiers</c>,
/// <c>medewerkers</c> and <c>hypotheekgevers</c> state topics. Delivery is at-least-once and topics are
/// not ordered relative to each other, so every method is last-write-wins on the entity's own key and
/// safe to replay, and names are reconciled in both directions (name arrives first / Dossier arrives first).
/// Every committed write bumps <see cref="DossierOverzicht.Versie"/> and then publishes a realtime event
/// (at-most-once, best effort; a failed publish never fails the write). A Dossier that changes Regiseur
/// publishes a removal to the old Regiseur and an update to the new one.
/// </summary>
public sealed class DossierReadModel(AdviseurDbContext db, DossierPublisher publisher,
    DossierFinancieringen financieringen, ILogger<DossierReadModel> logger)
{
    public async Task UpsertDossierAsync(DossierState state, CancellationToken cancellationToken)
    {
        if (state.Id == Guid.Empty || string.IsNullOrWhiteSpace(state.Dossiernummer))
        {
            // Poison message: retrying cannot help.
            logger.LogWarning("Dossier state skipped: missing id or dossiernummer (id {DossierId}).", state.Id);
            return;
        }

        var duplicateNumber = await db.Dossiers.AsNoTracking()
            .AnyAsync(x => x.Dossiernummer == state.Dossiernummer && x.Id != state.Id, cancellationToken);
        if (duplicateNumber)
        {
            logger.LogError("Dossier {DossierId} skipped: its dossiernummer is already used by another Dossier.", state.Id);
            return;
        }

        var row = await db.Dossiers.FirstOrDefaultAsync(x => x.Id == state.Id, cancellationToken);
        Guid? oudeRegiseurId = row?.RegiseurId;
        if (row is null)
        {
            row = new DossierOverzicht { Id = state.Id };
            db.Dossiers.Add(row);
        }

        var hypotheekgeverId = state.HypotheekgeverId == Guid.Empty ? (Guid?)null : state.HypotheekgeverId;
        row.Dossiernummer = state.Dossiernummer;
        row.AangemaaktOp = state.AangemaaktOp;
        row.RegiseurId = state.RegiseurId;
        row.HypotheekgeverId = hypotheekgeverId;
        row.AantalFinancieringen = state.Financieringen?.Count ?? 0;
        row.Status = state.OfferteAangevraagdDoor == Guid.Empty ? DossierStatus.Open : DossierStatus.OfferteAangevraagd;
        await ApplyNamesAsync(row, cancellationToken);
        row.Versie++;
        // A failed Redis write must not commit an unseen handover or publish an SSE update.
        await financieringen.ProjecteerAsync(state, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // A name may have been committed between our lookup and this commit; its refresh would then
        // have missed this (uncommitted) row. Re-check after the write so the row cannot stay stale.
        if (await ApplyNamesAsync(row, cancellationToken))
        {
            row.Versie++;
            await db.SaveChangesAsync(cancellationToken);
        }

        if (oudeRegiseurId is { } oud && oud != row.RegiseurId)
            await publisher.PublishAsync(DossierWijziging.Verwijderd(oud, row.Id, row.Versie), cancellationToken);
        await publisher.PublishAsync(DossierWijziging.Bijgewerkt(row), cancellationToken);
    }

    public async Task UpsertMedewerkerAsync(MedewerkerState state, CancellationToken cancellationToken)
    {
        if (state.Id == Guid.Empty)
        {
            logger.LogWarning("Medewerker state skipped: missing id.");
            return;
        }

        var naam = Combine(state.Voornaam, state.Achternaam);
        var entry = await db.MedewerkerNamen.FirstOrDefaultAsync(x => x.Id == state.Id, cancellationToken);
        if (entry is null)
            db.MedewerkerNamen.Add(new MedewerkerNaam { Id = state.Id, Naam = naam });
        else
            entry.Naam = naam;
        await db.SaveChangesAsync(cancellationToken);

        var rows = await db.Dossiers.Where(x => x.RegiseurId == state.Id && x.RegiseurNaam != naam).ToListAsync(cancellationToken);
        foreach (var row in rows)
        {
            row.RegiseurNaam = naam;
            row.Versie++;
        }
        if (rows.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
        foreach (var row in rows)
            await publisher.PublishAsync(DossierWijziging.Bijgewerkt(row), cancellationToken);
    }

    public async Task UpsertHypotheekgeverAsync(HypotheekgeverState state, CancellationToken cancellationToken)
    {
        if (state.Id == Guid.Empty)
        {
            logger.LogWarning("Hypotheekgever state skipped: missing id.");
            return;
        }

        var naam = Combine(state.Voornaam, state.Achternaam);
        var achternaam = state.Achternaam?.Trim() ?? "";
        var entry = await db.HypotheekgeverNamen.FirstOrDefaultAsync(x => x.Id == state.Id, cancellationToken);
        if (entry is null)
            db.HypotheekgeverNamen.Add(new HypotheekgeverNaam { Id = state.Id, Naam = naam, Achternaam = achternaam });
        else
        {
            entry.Naam = naam;
            entry.Achternaam = achternaam;
        }
        await db.SaveChangesAsync(cancellationToken);

        var rows = await db.Dossiers
            .Where(x => x.HypotheekgeverId == state.Id && (x.HypotheekgeverNaam != naam || x.HypotheekgeverAchternaam != achternaam))
            .ToListAsync(cancellationToken);
        foreach (var row in rows)
        {
            row.HypotheekgeverNaam = naam;
            row.HypotheekgeverAchternaam = achternaam;
            row.Versie++;
        }
        if (rows.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
        foreach (var row in rows)
            await publisher.PublishAsync(DossierWijziging.Bijgewerkt(row), cancellationToken);
    }

    /// <summary>Copies the known names onto the row; returns whether anything changed.</summary>
    private async Task<bool> ApplyNamesAsync(DossierOverzicht row, CancellationToken cancellationToken)
    {
        var regiseurNaam = await db.MedewerkerNamen.AsNoTracking()
            .Where(x => x.Id == row.RegiseurId).Select(x => x.Naam).FirstOrDefaultAsync(cancellationToken) ?? "";
        var hypotheekgever = row.HypotheekgeverId is { } id
            ? await db.HypotheekgeverNamen.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            : null;
        var naam = hypotheekgever?.Naam ?? "";
        var achternaam = hypotheekgever?.Achternaam ?? "";

        var changed = row.RegiseurNaam != regiseurNaam
            || row.HypotheekgeverNaam != naam
            || row.HypotheekgeverAchternaam != achternaam;
        row.RegiseurNaam = regiseurNaam;
        row.HypotheekgeverNaam = naam;
        row.HypotheekgeverAchternaam = achternaam;
        return changed;
    }

    private static string Combine(string? voornaam, string? achternaam)
        => $"{voornaam?.Trim()} {achternaam?.Trim()}".Trim();
}

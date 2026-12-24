using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Infrastructure.Storage;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using Microsoft.EntityFrameworkCore;
using MinimalKafka;

namespace AsyncHypotheek.Adviseur.Features.Profielen;

/// <summary>
/// Consumes the compacted <c>user-rollen</c> topic and upserts the <see cref="AdviseurProfiel"/> (ADR 0013).
/// Last snapshot wins and the upsert is idempotent, so duplicate delivery and replays are harmless (at-least-once;
/// never assumed exactly-once). A snapshot without the Adviseur role (empty set, other roles, tombstone) deactivates an
/// existing profile and never creates one. Invalid snapshots are logged and skipped (no DLQ); unknown roles are ignored.
/// A changed name or activity is copied onto the Dossier rows of that Regiseur (denormalised, no joins at read time),
/// bumping <see cref="DossierOverzicht.Versie"/> and publishing a realtime update, like any other read-model write.
/// </summary>
public sealed class AdviseurProfielen(AdviseurDbContext db, DossierPublisher publisher, TimeProvider time,
    ILogger<AdviseurProfielen> logger)
{
    public const string Rol = GebruikerRollen.Adviseur;

    public static Task Consume(KafkaContext context)
        => context.RequestServices.GetRequiredService<AdviseurProfielen>().VerwerkAsync(
            UserRollenBericht.LeesSleutel(context.Key),
            context.Value is null ? null : UserRollenBericht.Lees(context),
            tombstone: context.Value is null,
            context.CancellationToken);

    public async Task VerwerkAsync(Guid? sleutel, UserRollen? bericht, bool tombstone, CancellationToken cancellationToken)
    {
        if (tombstone)
        {
            if (sleutel is { } verwijderd && verwijderd != Guid.Empty)
                await DeactiveerAsync(verwijderd, null, cancellationToken);
            else
                logger.LogWarning("user-rollen snapshot skipped: key missing.");
            return;
        }

        if (!UserRollenSnapshot.TryEvaluate(sleutel, bericht, Rol, out var snapshot, out var reden))
        {
            logger.LogWarning("user-rollen snapshot skipped: {Reason}.", reden);
            return;
        }

        if (!snapshot!.Actief)
        {
            await DeactiveerAsync(snapshot.UserId, snapshot, cancellationToken);
            return;
        }

        var id = AdviseurId.From(snapshot.UserId);
        var profiel = await db.AdviseurProfielen.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (profiel is null)
        {
            profiel = new AdviseurProfiel { Id = id };
            db.AdviseurProfielen.Add(profiel);
        }
        Toepassen(profiel, snapshot, actief: true);
        await db.SaveChangesAsync(cancellationToken);
        await VernieuwDossiersAsync(profiel, cancellationToken);
    }

    private async Task DeactiveerAsync(Guid userId, ProfielSnapshot? snapshot, CancellationToken cancellationToken)
    {
        var id = AdviseurId.From(userId);
        var profiel = await db.AdviseurProfielen.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (profiel is null)
            return;

        Toepassen(profiel, snapshot, actief: false);
        await db.SaveChangesAsync(cancellationToken);
        await VernieuwDossiersAsync(profiel, cancellationToken);
    }

    private void Toepassen(AdviseurProfiel profiel, ProfielSnapshot? snapshot, bool actief)
    {
        if (snapshot is not null)
        {
            profiel.Email = snapshot.Email;
            profiel.Voornaam = snapshot.Voornaam;
            profiel.Achternaam = snapshot.Achternaam;
        }
        profiel.Actief = actief;
        profiel.Bijgewerkt = time.GetUtcNow();
    }

    private async Task VernieuwDossiersAsync(AdviseurProfiel profiel, CancellationToken cancellationToken)
    {
        var id = (Guid)profiel.Id;
        var naam = profiel.Naam;
        var inactief = !profiel.Actief;
        var rows = await db.Dossiers
            .Where(x => x.RegiseurId == id && (x.RegiseurNaam != naam || x.RegiseurInactief != inactief))
            .ToListAsync(cancellationToken);
        foreach (var row in rows)
        {
            row.RegiseurNaam = naam;
            row.RegiseurInactief = inactief;
            row.Versie++;
        }
        if (rows.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
        foreach (var row in rows)
            await publisher.PublishAsync(DossierWijziging.Bijgewerkt(row), cancellationToken);
    }

    /// <summary>Whether this Adviseur has an active profile (write-time check; unknown means not active).</summary>
    public Task<bool> IsActiefAsync(Guid id, CancellationToken cancellationToken)
    {
        var adviseurId = AdviseurId.From(id);
        return db.AdviseurProfielen.AsNoTracking().AnyAsync(x => x.Id == adviseurId && x.Actief, cancellationToken);
    }

    public async Task<AdviseurProfiel?> VindAsync(Guid id, CancellationToken cancellationToken)
    {
        var adviseurId = AdviseurId.From(id);
        return await db.AdviseurProfielen.AsNoTracking().FirstOrDefaultAsync(x => x.Id == adviseurId, cancellationToken);
    }

    public const int MaxResultaten = 20;

    /// <summary>Active Adviseurs by name, for the Regiseur picker.</summary>
    public async Task<IReadOnlyList<AdviseurItem>> ZoekAsync(string? zoek, CancellationToken cancellationToken)
    {
        var query = db.AdviseurProfielen.AsNoTracking().Where(x => x.Actief);
        if (!string.IsNullOrWhiteSpace(zoek))
        {
            var term = zoek.Trim().ToLower();
            query = query.Where(x => (x.Voornaam + " " + x.Achternaam).ToLower().Contains(term));
        }
        var rows = await query.OrderBy(x => x.Voornaam).ThenBy(x => x.Achternaam).ThenBy(x => x.Id)
            .Take(MaxResultaten).ToListAsync(cancellationToken);
        return rows.Select(x => new AdviseurItem(x.Id, x.Naam)).ToList();
    }
}

public sealed record AdviseurItem(Guid Id, string Naam);

using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

public enum DossierSortering
{
    Achternaam = 0,
    Aangemaakt = 1,
}

public sealed record DossierPagina(IReadOnlyList<DossierOverzicht> Items, int Pagina, int Grootte, int Totaal);

/// <summary>
/// Read side of the Dossier read model. Every query is scoped to the current Regiseur
/// (<see cref="IRegiseurContext"/>, i.e. the JWT <c>sub</c>); the scope is not a parameter and
/// cannot be bypassed through this type. A Dossier of another Regiseur is indistinguishable from an unknown one.
/// </summary>
public sealed class DossierQueries(AdviseurDbContext db, IRegiseurContext regiseur, DossierFinancieringen financieringen)
{
    public const int StandaardGrootte = 25;
    public const int MaxGrootte = 100;

    private IQueryable<DossierOverzicht> Scoped => db.Dossiers.AsNoTracking().Where(x => x.RegiseurId == regiseur.RegiseurId);

    public Task<DossierOverzicht?> FindAsync(Guid id, CancellationToken cancellationToken)
        => Scoped.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    /// <summary>
    /// Lookup for reassignment (ADR 0013): the caller's own Dossier, or a Dossier whose Regiseur is inactive (flag
    /// "Regiseur inactief"), which any active Adviseur may take over. The caller's own activity is the caller's check.
    /// Every other Dossier is indistinguishable from an unknown one.
    /// </summary>
    public Task<DossierOverzicht?> FindVoorOvernameAsync(Guid id, CancellationToken cancellationToken)
        => db.Dossiers.AsNoTracking().FirstOrDefaultAsync(
            x => x.Id == id && (x.RegiseurId == regiseur.RegiseurId || x.RegiseurInactief), cancellationToken);

    public async Task<GetDossier.Response?> FindDetailAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await FindAsync(id, cancellationToken);
        return row is null ? null : GetDossier.Response.From(row) with
        {
            FinancieringIds = await financieringen.LeesAsync(row, cancellationToken),
        };
    }

    public async Task<DossierPagina> ListAsync(
        string? zoek, DossierSortering sortering, DossierStatus? status, int pagina, int grootte,
        CancellationToken cancellationToken)
    {
        var query = Scoped;

        if (!string.IsNullOrWhiteSpace(zoek))
        {
            var term = zoek.Trim().ToLower();
            query = query.Where(x => x.HypotheekgeverNaam.ToLower().Contains(term) || x.Dossiernummer.ToLower().Contains(term));
        }

        if (status is { } s)
            query = query.Where(x => x.Status == s);

        var totaal = await query.CountAsync(cancellationToken);

        // Dossiernummer is unique, so it is a total tiebreak and offset paging never skips or repeats rows.
        var ordered = sortering == DossierSortering.Aangemaakt
            ? query.OrderByDescending(x => x.AangemaaktOp).ThenBy(x => x.Dossiernummer)
            : query.OrderBy(x => x.HypotheekgeverAchternaam.ToLower()).ThenBy(x => x.Dossiernummer);

        var items = await ordered.Skip((pagina - 1) * grootte).Take(grootte).ToListAsync(cancellationToken);
        return new DossierPagina(items, pagina, grootte, totaal);
    }
}

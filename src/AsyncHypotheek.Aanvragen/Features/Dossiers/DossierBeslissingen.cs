using AsyncHypotheek.Shared.Contracts.Aanvragen;

namespace AsyncHypotheek.Aanvragen.Features.Dossiers;

public static class DossierBeslissingen
{
    public static DossierBesluit Beslis(DossierVerzoek verzoek, DossierStand? dossier, Dossierbronnen bronnen,
        DateTimeOffset nu, string? dossiernummer = null, DateTimeOffset? ingediendOp = null)
    {
        if (verzoek.VerzoekId == Guid.Empty || verzoek.DossierId == Guid.Empty || verzoek.ActorId == Guid.Empty)
            return Resultaat(verzoek, false, "ongeldige-invoer");
        if (!bronnen.ActorBekend)
            return Resultaat(verzoek, false, "niet-toegestaan");

        if (verzoek.Actie == DossierActie.Aanmaken)
            return Aanmaken(verzoek, dossier, bronnen, nu, dossiernummer);

        if (dossier is null || dossier.RegiseurId != verzoek.ActorId)
            return Resultaat(verzoek, false, "niet-toegestaan");

        if (verzoek.Actie == DossierActie.RegisseurWijzigen)
            return RegisseurWijzigen(verzoek, dossier, bronnen);

        if (!GeldigId(verzoek.FinancieringId))
            return Resultaat(verzoek, false, "ongeldige-invoer");

        var financieringId = verzoek.FinancieringId!.Value;
        if (dossier.OfferteAangevraagdDoor != Guid.Empty)
        {
            return verzoek.Actie == DossierActie.OfferteAanvragen && bronnen.IngediendeFinancieringId == financieringId
                ? Resultaat(verzoek, true, "offerte-aangevraagd", oorspronkelijkIngediendOp: ingediendOp)
                : Resultaat(verzoek, false, "dossier-gesloten");
        }

        return verzoek.Actie switch
        {
            DossierActie.FinancieringVoorbereiden => Voorbereiden(verzoek, financieringId),
            DossierActie.FinancieringKoppelen or DossierActie.OfferteAanvragen => MetFinanciering(verzoek, dossier, bronnen, nu, financieringId),
            _ => Resultaat(verzoek, false, "ongeldige-invoer")
        };
    }

    private static DossierBesluit Aanmaken(DossierVerzoek verzoek, DossierStand? dossier, Dossierbronnen bronnen,
        DateTimeOffset nu, string? dossiernummer)
    {
        if (dossier is not null)
            return Resultaat(verzoek, false, "dossier-bestaat");
        if (!GeldigId(verzoek.RegisseurId) || !GeldigId(verzoek.HypotheekgeverId))
            return Resultaat(verzoek, false, "ongeldige-invoer");
        if (bronnen.Regisseur?.Id != verzoek.RegisseurId)
            return Resultaat(verzoek, false, "regisseur-onbekend");
        if (bronnen.Hypotheekgever?.Id != verzoek.HypotheekgeverId)
            return Resultaat(verzoek, false, "hypotheekgever-onbekend");

        ArgumentException.ThrowIfNullOrWhiteSpace(dossiernummer);
        var stand = new DossierStand(verzoek.DossierId, dossiernummer, nu.ToUniversalTime(),
            verzoek.RegisseurId!.Value, verzoek.HypotheekgeverId!.Value, [], Guid.Empty);
        return Resultaat(verzoek, true, "aangemaakt", stand);
    }

    private static DossierBesluit RegisseurWijzigen(DossierVerzoek verzoek, DossierStand dossier, Dossierbronnen bronnen)
    {
        if (!GeldigId(verzoek.RegisseurId))
            return Resultaat(verzoek, false, "ongeldige-invoer");
        if (bronnen.Regisseur?.Id != verzoek.RegisseurId)
            return Resultaat(verzoek, false, "regisseur-onbekend");
        return Resultaat(verzoek, true, "regisseur-gewijzigd", dossier with { RegiseurId = verzoek.RegisseurId!.Value });
    }

    private static DossierBesluit Voorbereiden(DossierVerzoek verzoek, Guid financieringId)
        => Financieringscontrole.ProbeerBevestigen(financieringId, verzoek.Opzet, out _)
            ? Resultaat(verzoek, true, "financiering-aangevraagd",
                opdracht: new(verzoek.VerzoekId, verzoek.DossierId, financieringId, verzoek.Opzet!))
            : Resultaat(verzoek, false, "ongeldige-financieringsopzet");

    private static DossierBesluit MetFinanciering(DossierVerzoek verzoek, DossierStand dossier,
        Dossierbronnen bronnen, DateTimeOffset nu, Guid financieringId)
    {
        if (bronnen.Financiering is not { Schemaversie: 1, Beschikbaar: true } bron
            || bron.DossierId != dossier.Id || bron.FinancieringId != financieringId)
            return Resultaat(verzoek, false, "financiering-niet-beschikbaar");

        var gekoppeld = dossier.Financieringen.Contains(financieringId);
        if (verzoek.Actie == DossierActie.FinancieringKoppelen)
            return Resultaat(verzoek, true, "financiering-gekoppeld", gekoppeld ? null
                : dossier with { Financieringen = [.. dossier.Financieringen, financieringId] });

        return gekoppeld ? Indienen(verzoek, dossier, bronnen, nu, bron.Beeld)
            : Resultaat(verzoek, false, "financiering-niet-gekoppeld");
    }

    private static DossierBesluit Indienen(DossierVerzoek verzoek, DossierStand dossier, Dossierbronnen bronnen,
        DateTimeOffset nu, Financieringsbeeld? financiering)
    {
        if (financiering?.FinancieringId != verzoek.FinancieringId || !Financieringscontrole.IsVolledig(financiering)
            || bronnen.Regisseur is not { } regisseur || regisseur.Id != verzoek.ActorId
            || bronnen.Hypotheekgever is not { } hypotheekgever || hypotheekgever.Id != dossier.HypotheekgeverId
            || !Volledig(regisseur.Voornaam, regisseur.Achternaam, regisseur.Email,
                hypotheekgever.Voornaam, hypotheekgever.Achternaam))
            return Resultaat(verzoek, false, "brongegevens-onvolledig");

        return Resultaat(verzoek, true, "offerte-aangevraagd", dossier with { OfferteAangevraagdDoor = verzoek.ActorId },
            new(1, dossier.Id, dossier.Dossiernummer, nu.ToUniversalTime(),
                new(hypotheekgever.Id, hypotheekgever.Voornaam!, hypotheekgever.Achternaam!),
                new(regisseur.Id, regisseur.Voornaam!, regisseur.Achternaam!, regisseur.Email!), financiering!));
    }

    private static DossierBesluit Resultaat(DossierVerzoek verzoek, bool geslaagd, string code, DossierStand? stand = null,
        DossierbeeldBijIndiening? beeld = null, FinancieringVoorDossier? opdracht = null,
        DateTimeOffset? oorspronkelijkIngediendOp = null)
        => new(new(verzoek.VerzoekId, verzoek.DossierId, verzoek.ActorId, verzoek.Actie, geslaagd, code,
            geslaagd ? verzoek.FinancieringId : null, oorspronkelijkIngediendOp ?? beeld?.IngediendOp), stand, beeld, opdracht);

    private static bool GeldigId(Guid? id) => id.HasValue && id.Value != Guid.Empty;

    private static bool Volledig(params string?[] waarden) => waarden.All(x => !string.IsNullOrWhiteSpace(x));
}

public sealed record DossierBesluit(DossierUitkomst Uitkomst, DossierStand? NieuweStand,
    DossierbeeldBijIndiening? Indiening, FinancieringVoorDossier? Financieringsopdracht);

public sealed record Dossierbronnen(bool ActorBekend, MedewerkerStand? Regisseur = null,
    HypotheekgeverStand? Hypotheekgever = null, BevestigdeFinanciering? Financiering = null,
    Guid? IngediendeFinancieringId = null);

public sealed record MedewerkerStand(Guid Id, string? Voornaam, string? Achternaam, string? Email);
public sealed record HypotheekgeverStand(Guid Id, string? Voornaam, string? Achternaam);

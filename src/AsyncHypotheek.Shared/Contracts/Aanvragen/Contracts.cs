namespace AsyncHypotheek.Shared.Contracts.Aanvragen;

public static class AanvraagTopics
{
    public const string Verzoeken = "dossier-verzoeken";
    public const string Uitkomsten = "dossier-uitkomsten";
    public const string Dossiers = "dossiers";
    public const string Aanvragen = "dossier-aanvragen";
    public const string Financieringsverzoeken = "dossier-financieringsverzoeken";
    public const string Financieringsbeelden = "dossier-financieringsbeelden";
}

public enum DossierActie
{
    Aanmaken = 1,
    RegisseurWijzigen,
    FinancieringKoppelen,
    OfferteAanvragen,
    FinancieringVoorbereiden
}

/// <summary>
/// Signed command from the Adviseur portal. The portal has already validated the Regiseurs against its local
/// AdviseurProfiel (ADR 0013); this service trusts the authenticated message and does not consume user-rollen.
/// <see cref="Regiseur"/> is the snapshot (SubjectId, name, email) embedded in an OfferteAanvragen; the portal rejects an
/// inactive Regiseur before sending. <see cref="OvernameVan"/> marks a RegisseurWijzigen by another active Adviseur and names
/// the Regiseur that the portal saw as inactive; it is honoured only while that Regiseur is still the Dossier's Regiseur.
/// </summary>
public sealed record DossierVerzoek(Guid VerzoekId, Guid DossierId, Guid ActorId, DossierActie Actie,
    Guid? RegisseurId = null, Guid? HypotheekgeverId = null, Guid? FinancieringId = null,
    Financieringsopzet? Opzet = null, RegisseurBijIndiening? Regiseur = null, Guid? OvernameVan = null);

public sealed record DossierUitkomst(Guid VerzoekId, Guid DossierId, Guid ActorId, DossierActie Actie,
    bool Geslaagd, string Code, Guid? FinancieringId = null, DateTimeOffset? IngediendOp = null);

public sealed record DossierStand(Guid Id, string Dossiernummer, DateTimeOffset AangemaaktOp,
    Guid RegiseurId, Guid HypotheekgeverId, Guid[] Financieringen, Guid OfferteAangevraagdDoor);

public sealed record FinancieringVoorDossier(Guid VerzoekId, Guid DossierId, Guid FinancieringId,
    Financieringsopzet Opzet);

public sealed record Geldbedrag(decimal Bedrag, string Valuta);

public sealed record LeningdeelInvoer(Guid LeningdeelId, DateOnly Startdatum, int LooptijdInMaanden,
    int RentevasteperiodeInMaanden, Geldbedrag Leenbedrag);

public sealed record Financieringsopzet(Geldbedrag TotaalTeFinancieren, LeningdeelInvoer[] Leningdelen);

public sealed record Leningdeelbeeld(Guid LeningdeelId, Guid FinancieringId, DateOnly Startdatum,
    DateOnly Einddatum, int LooptijdInMaanden, int RentevasteperiodeInMaanden, Geldbedrag Leenbedrag);

public sealed record Financieringsbeeld(Guid FinancieringId, Geldbedrag TotaalTeFinancieren,
    Leningdeelbeeld[] Leningdelen);

public sealed record BevestigdeFinanciering(int Schemaversie, long Bronversie, Guid DossierId,
    Guid FinancieringId, bool Beschikbaar, Financieringsbeeld? Beeld);

public sealed record HypotheekgeverBijIndiening(Guid HypotheekgeverId, string Voornaam, string Achternaam);

public sealed record RegisseurBijIndiening(Guid RegiseurId, string Voornaam, string Achternaam, string Email);

public sealed record DossierbeeldBijIndiening(int Schemaversie, Guid DossierId, string Dossiernummer,
    DateTimeOffset IngediendOp, HypotheekgeverBijIndiening Hypotheekgever, RegisseurBijIndiening Regisseur,
    Financieringsbeeld Financiering);

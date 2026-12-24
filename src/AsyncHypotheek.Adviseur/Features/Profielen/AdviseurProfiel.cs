using AsyncHypotheek.Adviseur.Domain;

namespace AsyncHypotheek.Adviseur.Features.Profielen;

/// <summary>
/// The Adviseur portal's profile of a Gebruiker, built from <c>user-rollen</c> snapshots (ADR 0013).
/// Email, voornaam and achternaam are shared copies, never edited here. <see cref="Actief"/> is true while the
/// snapshot holds the Adviseur role. Table <c>adviseur_profielen</c>; fully rebuildable from the compacted topic.
/// </summary>
public class AdviseurProfiel
{
    public AdviseurId Id { get; set; }
    public string Email { get; set; } = "";
    public string Voornaam { get; set; } = "";
    public string Achternaam { get; set; } = "";
    public bool Actief { get; set; }

    /// <summary>When the last accepted snapshot was applied.</summary>
    public DateTimeOffset Bijgewerkt { get; set; }

    public string Naam => $"{Voornaam} {Achternaam}".Trim();
}

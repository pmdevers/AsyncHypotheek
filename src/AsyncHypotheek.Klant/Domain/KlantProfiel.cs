using AsyncHypotheek.Domain.Abstractions;

namespace AsyncHypotheek.Klant.Domain;

/// <summary>
/// The Klant portal's profile of a Gebruiker, built from <c>user-rollen</c> snapshots (ADR 0013).
/// Email, voornaam and achternaam are shared copies, never edited here. <see cref="Actief"/> is true while the
/// snapshot holds the Klant role. Holds no credentials.
/// </summary>
public class KlantProfiel : IIdentifiable<KlantId>
{
    public required KlantId UserId { get; init; }
    public required string Email { get; init; }
    public required string Voornaam { get; init; }
    public string Achternaam { get; init; } = "";
    public required bool Actief { get; init; }

    /// <summary>When the last accepted snapshot was applied.</summary>
    public required DateTimeOffset Bijgewerkt { get; init; }

    KlantId IIdentifiable<KlantId>.Id => UserId;
}

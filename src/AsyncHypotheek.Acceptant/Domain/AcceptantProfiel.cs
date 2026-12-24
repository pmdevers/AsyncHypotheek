using AsyncHypotheek.Acceptant.Domain.Abstractions;

namespace AsyncHypotheek.Acceptant.Domain;

/// <summary>
/// The Acceptant portal's profile of a Gebruiker, built from <c>user-rollen</c> snapshots (ADR 0013).
/// Email, voornaam and achternaam are shared copies, never edited here. <see cref="Actief"/> is true while the
/// snapshot holds the Acceptant role. Holds no credentials.
/// </summary>
public class AcceptantProfiel : IIdentifiable<AcceptantId>
{
    public required AcceptantId UserId { get; init; }
    public required string Email { get; init; }
    public required string Voornaam { get; init; }
    public string Achternaam { get; init; } = "";
    public required bool Actief { get; init; }

    /// <summary>When the last accepted snapshot was applied.</summary>
    public required DateTimeOffset Bijgewerkt { get; init; }

    AcceptantId IIdentifiable<AcceptantId>.Id => UserId;
}

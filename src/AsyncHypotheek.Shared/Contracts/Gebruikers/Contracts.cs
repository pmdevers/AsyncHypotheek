namespace AsyncHypotheek.Shared.Contracts.Gebruikers;

/// <summary>Topics of the Gebruiker/Profiel contracts (ADR 0013). Names and keys are compatibility-sensitive.</summary>
public static class GebruikerTopics
{
    /// <summary>Compacted. Key: the Gebruiker's <c>SubjectId</c> (Guid). Value: <see cref="UserRollen"/>.</summary>
    public const string UserRollen = "user-rollen";

    /// <summary>Request topic. Key: HypotheekgeverId (Guid). Value: <see cref="HypotheekgeverUitnodiging"/>. Produced by Adviseur.</summary>
    public const string HypotheekgeverUitnodigingen = "hypotheekgever-uitnodigingen";

    /// <summary>Link event. Key: HypotheekgeverId (Guid). Value: <see cref="HypotheekgeverKlantGekoppeld"/>. Produced by Security.</summary>
    public const string HypotheekgeverKoppelingen = "hypotheekgever-koppelingen";
}

/// <summary>Role names on the wire. Consumers ignore names they do not know.</summary>
public static class GebruikerRollen
{
    public const string Klant = "Klant";
    public const string Adviseur = "Adviseur";
    public const string Acceptant = "Acceptant";
    public const string Beheerder = "Beheerder";
}

/// <summary>
/// Snapshot of one Gebruiker with the full role set (ADR 0013). A deactivated Gebruiker is published with an empty
/// <see cref="Rollen"/>. Never carries credentials. Properties are nullable only so a consumer can reject a
/// malformed message instead of failing on deserialization.
/// </summary>
public sealed record UserRollen(Guid UserId, string[]? Rollen, string? Email, string? Voornaam, string? Achternaam);

/// <summary>Request by an Adviseur to invite the person behind a Hypotheekgever as Klant.</summary>
public sealed record HypotheekgeverUitnodiging(
    Guid HypotheekgeverId, string? Email, string? Voornaam, string? Achternaam, Guid AdviseurId);

/// <summary>The Hypotheekgever is linked to the Klant with this Security <c>SubjectId</c>; set only by this explicit event.</summary>
public sealed record HypotheekgeverKlantGekoppeld(Guid HypotheekgeverId, Guid KlantSubjectId);

/// <summary>What a portal profile takes from a <see cref="UserRollen"/> snapshot.</summary>
public sealed record ProfielSnapshot(Guid UserId, string Email, string Voornaam, string Achternaam, bool Actief);

public static class UserRollenSnapshot
{
    /// <summary>
    /// Validates <paramref name="bericht"/> against its Kafka key and evaluates it for <paramref name="rol"/>.
    /// Invalid: no UserId or a UserId different from the key, missing role array, blank email or voornaam
    /// (an empty achternaam is allowed for single-word names). An empty role array is valid and means
    /// "holds no role" (deactivated). Unknown role names are ignored. <c>Actief</c> is true only when the
    /// snapshot holds <paramref name="rol"/>.
    /// </summary>
    public static bool TryEvaluate(Guid? key, UserRollen? bericht, string rol, out ProfielSnapshot? snapshot, out string? reden)
    {
        snapshot = null;
        reden = null;
        if (bericht is null) { reden = "geen waarde"; return false; }
        if (bericht.UserId == Guid.Empty) { reden = "UserId ontbreekt"; return false; }
        if (key is not { } sleutel || sleutel != bericht.UserId) { reden = "sleutel ontbreekt of komt niet overeen met UserId"; return false; }
        if (bericht.Rollen is null) { reden = "Rollen ontbreekt"; return false; }
        if (string.IsNullOrWhiteSpace(bericht.Email)) { reden = "Email ontbreekt"; return false; }
        if (string.IsNullOrWhiteSpace(bericht.Voornaam)) { reden = "Voornaam ontbreekt"; return false; }

        var actief = bericht.Rollen.Any(x => string.Equals(x, rol, StringComparison.Ordinal));
        snapshot = new ProfielSnapshot(bericht.UserId, bericht.Email.Trim(), bericht.Voornaam.Trim(),
            (bericht.Achternaam ?? "").Trim(), actief);
        return true;
    }
}

namespace AsyncHypotheek.Security.Features.Auth;

/// <summary>JSON error body; <see cref="Code"/> is the stable, machine-readable part.</summary>
public sealed record ApiError(string Code, string Message);

public static class ErrorCodes
{
    public const string OnjuisteGegevens = "onjuiste_gegevens";
    public const string TeVeelPogingen = "te_veel_pogingen";
    public const string NietIngelogd = "niet_ingelogd";
    public const string TokenVerlopen = "token_verlopen";
    public const string TokenOngeldig = "token_ongeldig";
    public const string SessieOngeldig = "sessie_ongeldig";
    public const string SessieVerlopen = "sessie_verlopen";
    public const string UitnodigingOngeldig = "uitnodiging_ongeldig";
    public const string WachtwoordOngeldig = "wachtwoord_ongeldig";
    public const string AntiforgeryOngeldig = "antiforgery_ongeldig";
    public const string GeenToegang = "geen_toegang";
    public const string OngeldigeInvoer = "ongeldige_invoer";
    public const string GebruikerBestaat = "gebruiker_bestaat";
    public const string GebruikerNietGevonden = "gebruiker_niet_gevonden";
    public const string EigenRollenOnwijzigbaar = "eigen_rollen_onwijzigbaar";
    public const string SysteemgebruikerOnwijzigbaar = "systeemgebruiker_onwijzigbaar";
    public const string LaatsteRol = "laatste_rol";
}

public static class AuthResults
{
    public static IResult Unauthorized(string code, string message)
        => TypedResults.Json(new ApiError(code, message), statusCode: StatusCodes.Status401Unauthorized);
}

/// <summary>Body returned by login, refresh and me.</summary>
public sealed record SessionResponse(Guid SubjectId, string[] Roles, string Email, string Name, DateTimeOffset ExpiresAt);

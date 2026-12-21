namespace AsyncHypotheek.Adviseur.Features.Auth;

/// <summary>JSON error body; <see cref="Code"/> is the stable, machine-readable part (same shape as Security's).</summary>
public sealed record ApiError(string Code, string Message);

public static class ErrorCodes
{
    public const string NietIngelogd = "niet_ingelogd";
    public const string TokenVerlopen = "token_verlopen";
    public const string TokenOngeldig = "token_ongeldig";
    public const string GeenToegang = "geen_toegang";
}

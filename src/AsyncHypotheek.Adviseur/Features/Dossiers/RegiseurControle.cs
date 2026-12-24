using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Profielen;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

/// <summary>
/// Write-time validation of a Regiseur (ADR 0013): the target must have an active <c>AdviseurProfiel</c>. Answers 422
/// otherwise. Write-time only: deactivation never moves existing Dossiers (the overview flags "Regiseur inactief").
/// </summary>
public static class RegiseurControle
{
    /// <summary>Null when the Adviseur is active; otherwise the 422 to return.</summary>
    public static async Task<IResult?> ValideerAsync(AdviseurProfielen profielen, Guid regiseurId, CancellationToken cancellationToken)
        => Beoordeel(await profielen.VindAsync(regiseurId, cancellationToken));

    /// <summary>Null when the profile is an active Adviseur; otherwise the 422 to return.</summary>
    public static IResult? Beoordeel(AdviseurProfiel? profiel)
    {
        if (profiel is null)
            return Onverwerkbaar(DossierErrorCodes.RegiseurOnbekend, "Onbekende Regiseur.");
        if (!profiel.Actief)
            return Onverwerkbaar(DossierErrorCodes.RegiseurInactief, "De Regiseur is niet meer actief.");
        return null;
    }

    private static IResult Onverwerkbaar(string code, string message)
        => TypedResults.Json(new ApiError(code, message), statusCode: StatusCodes.Status422UnprocessableEntity);
}

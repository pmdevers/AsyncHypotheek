using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>Shared rules of the Beheerder-only role-management commands.</summary>
public static class GebruikerBeheer
{
    public sealed record GebruikerResponse(
        Guid SubjectId, string Email, string Name, string[] Roles, string Status, bool IsSystem);

    public static GebruikerResponse ToResponse(User user)
        => new(user.SubjectId, user.UserId.Email.Value, user.Name.Value,
            [.. user.Rollen.Select(x => x.ToString())], user.Status.ToString(), user.IsSystem);

    public static IResult Error(int statusCode, string code, string message)
        => TypedResults.Json(new ApiError(code, message), statusCode: statusCode);

    public static IResult InvalidInput(string message)
        => Error(StatusCodes.Status400BadRequest, ErrorCodes.OngeldigeInvoer, message);

    /// <summary>
    /// Finds the target of a command and applies the protections: the Gebruiker must exist, must not be
    /// the acting Beheerder and must not be the Hoofdbeheerder (system user).
    /// </summary>
    public static async Task<(User? Target, IResult? Error)> ResolveTargetAsync(
        AppDbContext context, Guid subjectId, Beheerder actor, CancellationToken cancellationToken)
    {
        var target = await context.Users.AsNoTracking()
            .FirstOrDefaultAsync(x => x.SubjectId == subjectId, cancellationToken);
        if (target is null)
            return (null, Error(StatusCodes.Status404NotFound,
                ErrorCodes.GebruikerNietGevonden, "Gebruiker niet gevonden."));

        if (target.IsSystem)
            return (null, Error(StatusCodes.Status403Forbidden,
                ErrorCodes.SysteemgebruikerOnwijzigbaar, "De Hoofdbeheerder kan niet worden gewijzigd."));

        if (target.SubjectId == actor.SubjectId)
            return (null, Error(StatusCodes.Status403Forbidden,
                ErrorCodes.EigenRollenOnwijzigbaar, "Je kunt je eigen account niet wijzigen."));

        return (target, null);
    }

    public static bool TryParseRol(string? value, out Rol rol)
        => Enum.TryParse(value, ignoreCase: true, out rol)
            && Enum.IsDefined(rol)
            && !int.TryParse(value, out _);
}

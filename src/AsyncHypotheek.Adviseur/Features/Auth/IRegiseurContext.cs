using System.Security.Claims;

namespace AsyncHypotheek.Adviseur.Features.Auth;

/// <summary>
/// The Regiseur scope of the current request: the authenticated Medewerker (token <c>sub</c>).
/// Repository predicates scope their data with <see cref="MedewerkerId"/>.
/// </summary>
public interface IRegiseurContext
{
    /// <summary>The MedewerkerId of the signed-in Adviseur.</summary>
    Guid MedewerkerId { get; }
}

public sealed class HttpRegiseurContext(IHttpContextAccessor accessor) : IRegiseurContext
{
    public Guid MedewerkerId
    {
        get
        {
            var principal = accessor.HttpContext?.User;
            return principal?.Identity?.IsAuthenticated == true
                && Guid.TryParse(principal.FindFirstValue(AuthClaims.Subject), out var id)
                ? id
                : throw new InvalidOperationException("No authenticated Medewerker in the current request.");
        }
    }
}

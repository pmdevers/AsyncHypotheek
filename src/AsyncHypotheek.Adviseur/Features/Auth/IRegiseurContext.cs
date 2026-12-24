using System.Security.Claims;

namespace AsyncHypotheek.Adviseur.Features.Auth;

/// <summary>
/// The Regiseur scope of the current request: the authenticated Adviseur (token <c>sub</c>).
/// Repository predicates scope their data with <see cref="RegiseurId"/>.
/// </summary>
public interface IRegiseurContext
{
    /// <summary>The Security SubjectId of the signed-in Adviseur.</summary>
    Guid RegiseurId { get; }
}

public sealed class HttpRegiseurContext(IHttpContextAccessor accessor) : IRegiseurContext
{
    public Guid RegiseurId
    {
        get
        {
            var principal = accessor.HttpContext?.User;
            return principal?.Identity?.IsAuthenticated == true
                && Guid.TryParse(principal.FindFirstValue(AuthClaims.Subject), out var id)
                ? id
                : throw new InvalidOperationException("No authenticated Adviseur in the current request.");
        }
    }
}

using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>The authenticated, currently active Beheerder performing a role-management command.</summary>
public sealed record Beheerder(Guid SubjectId, UserKey Key);

/// <summary>
/// Endpoint filter for the Beheerder-only role-management API. Validates the access cookie
/// (signature, expiry, revoked session), requires the <c>Beheerder</c> role in the token and
/// re-checks against the projected user that it is still an active Beheerder, so a removed role or a
/// deactivation takes effect before the access token expires.
/// </summary>
public sealed class RequireBeheerder(
    SigningKeyRing keys,
    SessionService sessions,
    AppDbContext context,
    TimeProvider time,
    IOptions<AuthOptions> options) : IEndpointFilter
{
    private const string ItemKey = "ah.beheerder";

    public static Beheerder GetBeheerder(HttpContext httpContext)
        => (Beheerder)httpContext.Items[ItemKey]!;

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext invocation, EndpointFilterDelegate next)
    {
        var httpContext = invocation.HttpContext;
        var cancellationToken = httpContext.RequestAborted;

        var token = httpContext.Request.Cookies[options.Value.AccessCookieName];
        if (string.IsNullOrEmpty(token))
            return AuthResults.Unauthorized(ErrorCodes.NietIngelogd, "Niet ingelogd.");

        var result = JwtTokenService.Validate(
            token, await keys.GetPublishedKeysAsync(cancellationToken), time.GetUtcNow(), options.Value);
        switch (result.Status)
        {
            case TokenStatus.Valid:
                break;
            case TokenStatus.Expired:
                return AuthResults.Unauthorized(ErrorCodes.TokenVerlopen, "Token verlopen.");
            default:
                return AuthResults.Unauthorized(ErrorCodes.TokenOngeldig, "Token ongeldig.");
        }

        var claims = result.Claims!;
        if (await sessions.IsRevokedAsync(claims.SessionId, cancellationToken))
            return AuthResults.Unauthorized(ErrorCodes.SessieOngeldig, "Sessie ongeldig.");

        var forbidden = TypedResults.Json(
            new ApiError(ErrorCodes.GeenToegang, "Geen toegang."), statusCode: StatusCodes.Status403Forbidden);
        if (!claims.Roles.Contains(Rol.Beheerder))
            return forbidden;

        var user = await context.Users.AsNoTracking()
            .FirstOrDefaultAsync(x => x.SubjectId == claims.Subject, cancellationToken);
        if (user is null || user.Gedeactiveerd || !user.HasRol(Rol.Beheerder))
            return forbidden;

        httpContext.Items[ItemKey] = new Beheerder(user.SubjectId, user.UserId);
        return await next(invocation);
    }
}

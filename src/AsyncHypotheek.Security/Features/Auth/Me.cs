using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Security.Features.Auth;

public static class Me
{
    public const string Route = "/me";

    public static async Task<IResult> HandleAsync(
        [FromServices] SessionService sessions,
        [FromServices] SigningKeyRing keys,
        [FromServices] TimeProvider time,
        [FromServices] IOptions<AuthOptions> options,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var token = httpContext.Request.Cookies[options.Value.AccessCookieName];
        if (string.IsNullOrEmpty(token))
            return AuthResults.Unauthorized(ErrorCodes.NietIngelogd, "Niet ingelogd.");

        var result = JwtTokenService.Validate(
            token, await keys.GetPublishedKeysAsync(cancellationToken), time.GetUtcNow(), options.Value);

        switch (result.Status)
        {
            case TokenStatus.Valid:
                if (await sessions.IsRevokedAsync(result.Claims!.SessionId, cancellationToken))
                    return AuthResults.Unauthorized(ErrorCodes.SessieOngeldig, "Sessie ongeldig.");
                return TypedResults.Ok(AuthCookies.ToResponse(result.Claims));
            case TokenStatus.Expired:
                return AuthResults.Unauthorized(ErrorCodes.TokenVerlopen, "Token verlopen.");
            default:
                return AuthResults.Unauthorized(ErrorCodes.TokenOngeldig, "Token ongeldig.");
        }
    }
}

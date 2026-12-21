using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Security.Features.Auth;

public static class Logout
{
    public const string Route = "/logout";

    public static async Task<IResult> HandleAsync(
        [FromServices] SessionService sessions,
        [FromServices] SigningKeyRing keys,
        [FromServices] TimeProvider time,
        [FromServices] IOptions<AuthOptions> options,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var sessionId = (Guid?)null;

        var refreshToken = httpContext.Request.Cookies[options.Value.RefreshCookieName];
        if (!string.IsNullOrEmpty(refreshToken))
            sessionId = await sessions.FindSessionAsync(refreshToken, cancellationToken);

        var accessToken = httpContext.Request.Cookies[options.Value.AccessCookieName];
        if (sessionId is null && !string.IsNullOrEmpty(accessToken))
        {
            var validation = JwtTokenService.Validate(
                accessToken, await keys.GetPublishedKeysAsync(cancellationToken), time.GetUtcNow(), options.Value);
            sessionId = validation.Claims?.SessionId;
        }

        if (sessionId is { } id)
            await sessions.RevokeAsync(id, cancellationToken);

        AuthCookies.Clear(httpContext.Response, options.Value);
        return TypedResults.NoContent();
    }
}

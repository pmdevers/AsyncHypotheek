using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Security.Features.Auth;

public static class Refresh
{
    public const string Route = "/refresh";

    public static async Task<IResult> HandleAsync(
        [FromServices] SessionService sessions,
        [FromServices] IOptions<AuthOptions> options,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var refreshToken = httpContext.Request.Cookies[options.Value.RefreshCookieName];
        if (string.IsNullOrEmpty(refreshToken))
            return AuthResults.Unauthorized(ErrorCodes.NietIngelogd, "Niet ingelogd.");

        var result = await sessions.RefreshAsync(refreshToken, cancellationToken);
        if (result.Status != RefreshStatus.Refreshed)
        {
            AuthCookies.Clear(httpContext.Response, options.Value);
            return result.Status == RefreshStatus.Expired
                ? AuthResults.Unauthorized(ErrorCodes.SessieVerlopen, "Sessie verlopen.")
                : AuthResults.Unauthorized(ErrorCodes.SessieOngeldig, "Sessie ongeldig.");
        }

        AuthCookies.Set(httpContext.Response, result.Session!, options.Value);
        return TypedResults.Ok(AuthCookies.ToResponse(result.Session!.Claims));
    }
}

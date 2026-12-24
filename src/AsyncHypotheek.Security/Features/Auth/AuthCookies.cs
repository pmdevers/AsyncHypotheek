using AsyncHypotheek.Security.Infrastructure.Tokens;

namespace AsyncHypotheek.Security.Features.Auth;

public static class AuthCookies
{
    public static void Set(HttpResponse response, IssuedSession session, AuthOptions options)
    {
        response.Cookies.Append(options.AccessCookieName, session.AccessToken, Build("/", session.Claims.ExpiresAt));
        response.Cookies.Append(options.RefreshCookieName, session.RefreshToken, Build(options.RefreshCookiePath, session.SessionExpiresAt));
    }

    public static void Clear(HttpResponse response, AuthOptions options)
    {
        response.Cookies.Delete(options.AccessCookieName, Build("/", null));
        response.Cookies.Delete(options.RefreshCookieName, Build(options.RefreshCookiePath, null));
    }

    private static CookieOptions Build(string path, DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = path,
        Expires = expires,
    };

    public static SessionResponse ToResponse(AccessTokenClaims claims)
        => new(claims.Subject, [.. claims.Roles.Select(x => x.ToString())], claims.Email, claims.Name, claims.ExpiresAt);
}

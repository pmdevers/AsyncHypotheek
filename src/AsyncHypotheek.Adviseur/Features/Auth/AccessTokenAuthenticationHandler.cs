using System.Security.Claims;
using System.Text.Encodings.Web;
using AsyncHypotheek.Adviseur.Infrastructure.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Adviseur.Features.Auth;

public static class AuthClaims
{
    public const string Subject = "sub";
    public const string Role = "role";
    public const string Email = "email";
    public const string Name = "name";
    public const string SessionId = "sid";
    public const string Expires = "exp";
    public const string AdviseurRole = "Adviseur";
}

/// <summary>
/// Authenticates the <c>ah_access</c> cookie JWT locally. Unauthenticated requests get a
/// 401 JSON <see cref="ApiError"/> (no redirect); a valid token of another domain gets 403.
/// </summary>
public sealed class AccessTokenAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> schemeOptions,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    AccessTokenValidator validator,
    IOptions<AuthOptions> authOptions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(schemeOptions, loggerFactory, encoder)
{
    public const string SchemeName = "AccessToken";
    private const string ErrorItemKey = "ah.auth.error";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = Request.Cookies[authOptions.Value.AccessCookieName];
        if (string.IsNullOrEmpty(token))
            return AuthenticateResult.NoResult();

        var result = await validator.ValidateAsync(token, Context.RequestAborted);
        if (result.Status != TokenStatus.Valid)
        {
            Context.Items[ErrorItemKey] = result.Status == TokenStatus.Expired
                ? ErrorCodes.TokenVerlopen
                : ErrorCodes.TokenOngeldig;
            return AuthenticateResult.Fail($"Token {result.Status}");
        }

        var claims = result.Claims!;
        var identity = new ClaimsIdentity(
        [
            new Claim(AuthClaims.Subject, claims.Subject.ToString()),
            new Claim(AuthClaims.Email, claims.Email),
            new Claim(AuthClaims.Name, claims.Name),
            new Claim(AuthClaims.SessionId, claims.SessionId.ToString()),
            .. claims.Roles.Select(role => new Claim(AuthClaims.Role, role)),
            new Claim(AuthClaims.Expires, claims.ExpiresAt.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64),
        ], SchemeName, AuthClaims.Name, roleType: null);

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        var code = Context.Items[ErrorItemKey] as string ?? ErrorCodes.NietIngelogd;
        var message = code switch
        {
            ErrorCodes.TokenVerlopen => "Token verlopen.",
            ErrorCodes.TokenOngeldig => "Token ongeldig.",
            _ => "Niet ingelogd.",
        };
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Response.WriteAsJsonAsync(new ApiError(code, message));
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return Response.WriteAsJsonAsync(new ApiError(ErrorCodes.GeenToegang, "Geen toegang."));
    }
}

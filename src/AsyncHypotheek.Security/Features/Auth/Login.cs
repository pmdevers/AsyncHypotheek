using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace AsyncHypotheek.Security.Features.Auth;

public static class Login
{
    public const string Route = "/login";

    public record Request([Required] string Email, [Required] string Password, [Required] Portal Portal);

    // Verified against when the user does not exist, so timing does not reveal existence.
    private static readonly string DummyHash = new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString());

    public static async Task<IResult> HandleAsync(
        [FromBody] Request request,
        [FromServices] SessionService sessions,
        [FromServices] LoginRateLimiter limiter,
        [FromServices] IPasswordHasher<User> hasher,
        [FromServices] IOptions<AuthOptions> options,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var invalid = AuthResults.Unauthorized(ErrorCodes.OnjuisteGegevens, "Onjuiste gegevens.");

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password)
            || !Enum.IsDefined(request.Portal))
            return invalid;

        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!limiter.TryAcquire(ip, request.Email, out var retryAfter))
        {
            httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
            return TypedResults.Json(
                new ApiError(ErrorCodes.TeVeelPogingen, "Te veel pogingen, probeer het later opnieuw."),
                statusCode: StatusCodes.Status429TooManyRequests);
        }

        if (!UserKey.TryParse(request.Email, null, out var key))
            return invalid;

        var user = await sessions.FindUserAsync(key, cancellationToken);
        var hash = user?.PasswordHash ?? DummyHash;
        var verification = hasher.VerifyHashedPassword(user!, hash, request.Password);
        // A user without a password (still invited) can never log in.
        if (user?.PasswordHash is null || verification == PasswordVerificationResult.Failed)
            return invalid;

        // A deactivated user is indistinguishable from a wrong password.
        if (user.Gedeactiveerd)
            return invalid;

        // Credentials are proven; the user may learn that this portal is not available to them.
        if (!user.HasRol(request.Portal.RequiredRol()))
            return TypedResults.Json(
                new ApiError(ErrorCodes.GeenToegang, "Geen toegang tot dit portaal."),
                statusCode: StatusCodes.Status403Forbidden);

        var session = await sessions.StartAsync(user, cancellationToken);
        AuthCookies.Set(httpContext.Response, session, options.Value);
        return TypedResults.Ok(AuthCookies.ToResponse(session.Claims));
    }
}

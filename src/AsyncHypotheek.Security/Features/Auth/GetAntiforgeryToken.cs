using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Security.Features.Auth;

public static class GetAntiforgeryToken
{
    public const string Route = "/antiforgery/token";

    /// <summary>Sets the antiforgery cookie and returns the request token for the <c>X-XSRF-TOKEN</c> header.</summary>
    public static IResult Handle([FromServices] IAntiforgery antiforgery, HttpContext httpContext)
        => TypedResults.Content(antiforgery.GetAndStoreTokens(httpContext).RequestToken, "text/plain");
}

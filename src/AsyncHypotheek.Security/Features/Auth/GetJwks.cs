using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Security.Features.Auth;

public sealed record JwksResponse(IReadOnlyList<object> Keys);

public static class GetJwks
{
    public const string Route = "/.well-known/jwks.json";

    public static async Task<IResult> HandleAsync(
        [FromServices] SigningKeyRing keys,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var published = await keys.GetPublishedKeysAsync(cancellationToken);

        // Shorter than the key overlap margin so verifiers see a new key before it signs.
        httpContext.Response.Headers.CacheControl = "public, max-age=60";
        return TypedResults.Json(new JwksResponse(published.Select(SigningKeyRing.ToJwk).ToArray()));
    }
}

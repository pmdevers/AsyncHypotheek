using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Adviseur.Infrastructure.Auth;

public sealed record AccessTokenClaims(
    Guid Subject,
    IReadOnlyList<string> Roles,
    string Email,
    string Name,
    Guid SessionId,
    DateTimeOffset ExpiresAt);

public enum TokenStatus
{
    Valid,
    Malformed,
    UnknownKey,
    InvalidSignature,
    Expired,
}

public sealed record TokenValidationResult(TokenStatus Status, AccessTokenClaims? Claims);

/// <summary>Validates the RS256 access JWT locally: signature (via JWKS), issuer, audience and expiry.</summary>
public sealed class AccessTokenValidator(IJwksKeyProvider keys, TimeProvider time, IOptions<AuthOptions> options)
{
    public async Task<TokenValidationResult> ValidateAsync(string? token, CancellationToken cancellationToken)
    {
        var malformed = new TokenValidationResult(TokenStatus.Malformed, null);
        var parts = token?.Split('.');
        if (parts is not { Length: 3 })
            return malformed;

        try
        {
            using var header = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[0]));
            if (header.RootElement.GetProperty("alg").GetString() != "RS256")
                return malformed;

            var kid = header.RootElement.GetProperty("kid").GetString();
            if (string.IsNullOrEmpty(kid))
                return malformed;

            var key = await keys.GetKeyAsync(kid, cancellationToken);
            if (key is null)
                return new TokenValidationResult(TokenStatus.UnknownKey, null);

            var signatureOk = key.VerifyData(
                Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"),
                Base64Url.DecodeFromChars(parts[2]),
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);
            if (!signatureOk)
                return new TokenValidationResult(TokenStatus.InvalidSignature, null);

            using var payload = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[1]));
            var root = payload.RootElement;
            if (root.GetProperty("iss").GetString() != options.Value.Issuer
                || root.GetProperty("aud").GetString() != options.Value.Audience)
                return malformed;

            var claims = new AccessTokenClaims(
                Guid.Parse(root.GetProperty("sub").GetString()!),
                ParseRoles(root.GetProperty("role")),
                root.GetProperty("email").GetString()!,
                root.GetProperty("name").GetString()!,
                Guid.Parse(root.GetProperty("sid").GetString()!),
                DateTimeOffset.FromUnixTimeSeconds(root.GetProperty("exp").GetInt64()));

            return time.GetUtcNow() >= claims.ExpiresAt
                ? new TokenValidationResult(TokenStatus.Expired, claims)
                : new TokenValidationResult(TokenStatus.Valid, claims);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidOperationException
            or KeyNotFoundException or ArgumentException or CryptographicException or NullReferenceException)
        {
            return malformed;
        }
    }

    // The role claim is repeated: a JSON array (or a single string).
    private static string[] ParseRoles(JsonElement element)
        => element.ValueKind == JsonValueKind.Array
            ? [.. element.EnumerateArray().Select(x => x.GetString()!)]
            : [element.GetString()!];
}

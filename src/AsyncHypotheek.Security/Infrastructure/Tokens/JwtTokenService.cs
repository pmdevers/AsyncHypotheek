using AsyncHypotheek.Security.Domain;
using Microsoft.AspNetCore.WebUtilities;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AsyncHypotheek.Security.Infrastructure.Tokens;

public sealed record AccessTokenClaims(
    Guid Subject,
    IReadOnlyList<Rol> Roles,
    string Email,
    string Name,
    Guid SessionId,
    DateTimeOffset IssuedAt,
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

/// <summary>Issues and validates RS256 JWTs. Stateless; keys are supplied by the caller.</summary>
public static class JwtTokenService
{
    public static string Issue(AccessTokenClaims claims, SigningKey key, AuthOptions options)
    {
        var header = new JsonObject { ["alg"] = "RS256", ["typ"] = "JWT", ["kid"] = key.Kid };
        var payload = new JsonObject
        {
            ["iss"] = options.Issuer,
            ["aud"] = options.Audience,
            ["sub"] = claims.Subject.ToString(),
            ["iat"] = claims.IssuedAt.ToUnixTimeSeconds(),
            ["nbf"] = claims.IssuedAt.ToUnixTimeSeconds(),
            ["exp"] = claims.ExpiresAt.ToUnixTimeSeconds(),
            ["jti"] = Guid.NewGuid().ToString(),
            ["sid"] = claims.SessionId.ToString(),
            ["email"] = claims.Email,
            ["name"] = claims.Name,
            // Repeated claim: a JSON array, also for a single role.
            ["role"] = new JsonArray([.. claims.Roles.Select(x => (JsonNode?)JsonValue.Create(x.ToString()))]),
        };

        var signingInput = $"{Encode(header.ToJsonString())}.{Encode(payload.ToJsonString())}";
        using var rsa = RSA.Create();
        rsa.ImportPkcs8PrivateKey(key.PrivateKeyPkcs8, out _);
        var signature = rsa.SignData(Encoding.ASCII.GetBytes(signingInput), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{signingInput}.{WebEncoders.Base64UrlEncode(signature)}";
    }

    /// <summary>
    /// Validates signature, issuer, audience and expiry. For <see cref="TokenStatus.Expired"/> the
    /// claims are still returned (the signature was valid), so logout can find the session.
    /// </summary>
    public static TokenValidationResult Validate(string? token, IEnumerable<SigningKey> publishedKeys, DateTimeOffset now, AuthOptions options)
    {
        var malformed = new TokenValidationResult(TokenStatus.Malformed, null);
        var parts = token?.Split('.');
        if (parts is not { Length: 3 })
            return malformed;

        try
        {
            var header = JsonNode.Parse(Decode(parts[0]))?.AsObject();
            if (header?["alg"]?.GetValue<string>() != "RS256")
                return malformed;

            var kid = header["kid"]?.GetValue<string>();
            var key = publishedKeys.FirstOrDefault(k => k.Kid == kid);
            if (key is null)
                return new TokenValidationResult(TokenStatus.UnknownKey, null);

            using var rsa = RSA.Create();
            rsa.ImportPkcs8PrivateKey(key.PrivateKeyPkcs8, out _);
            var signatureOk = rsa.VerifyData(
                Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"),
                WebEncoders.Base64UrlDecode(parts[2]),
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);
            if (!signatureOk)
                return new TokenValidationResult(TokenStatus.InvalidSignature, null);

            var payload = JsonNode.Parse(Decode(parts[1]))?.AsObject();
            if (payload is null
                || payload["iss"]?.GetValue<string>() != options.Issuer
                || payload["aud"]?.GetValue<string>() != options.Audience)
                return malformed;

            var claims = new AccessTokenClaims(
                Guid.Parse(payload["sub"]!.GetValue<string>()),
                ParseRoles(payload["role"]),
                payload["email"]!.GetValue<string>(),
                payload["name"]!.GetValue<string>(),
                Guid.Parse(payload["sid"]!.GetValue<string>()),
                DateTimeOffset.FromUnixTimeSeconds(payload["iat"]!.GetValue<long>()),
                DateTimeOffset.FromUnixTimeSeconds(payload["exp"]!.GetValue<long>()));

            return now >= claims.ExpiresAt
                ? new TokenValidationResult(TokenStatus.Expired, claims)
                : new TokenValidationResult(TokenStatus.Valid, claims);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidOperationException
            or ArgumentException or NullReferenceException or CryptographicException)
        {
            return malformed;
        }
    }

    private static Rol[] ParseRoles(JsonNode? node)
    {
        var roles = node switch
        {
            JsonArray array => array.Select(x => x!.GetValue<string>()),
            JsonValue value => [value.GetValue<string>()],
            _ => throw new FormatException("The role claim is missing."),
        };

        var parsed = RolSet.Normalize(roles.Select(x => Enum.Parse<Rol>(x)));
        return parsed.Length > 0 ? parsed : throw new FormatException("The role claim is empty.");
    }

    private static string Encode(string json) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(json));
    private static string Decode(string part) => Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(part));
}

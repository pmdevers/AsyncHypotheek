using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.WebUtilities;
using System.Security.Cryptography;

namespace AsyncHypotheek.Security.Infrastructure.Tokens;

/// <summary>Database-backed signing keys; rotates lazily according to <see cref="SigningKeyPolicy"/>.</summary>
public class SigningKeyRing(AppDbContext context, TimeProvider time, IOptions<AuthOptions> options)
{
    public async Task<SigningKey> GetSigningKeyAsync(CancellationToken cancellationToken)
    {
        var evaluation = await EnsureAsync(cancellationToken);
        return evaluation.Signing ?? throw new InvalidOperationException("No signing key available.");
    }

    public async Task<IReadOnlyList<SigningKey>> GetPublishedKeysAsync(CancellationToken cancellationToken)
        => (await EnsureAsync(cancellationToken)).Published;

    private async Task<SigningKeyEvaluation> EnsureAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var keys = await context.SigningKeys.ToListAsync(cancellationToken);
        var evaluation = SigningKeyPolicy.Evaluate(keys, now, options.Value);

        if (!evaluation.NeedsNewKey && evaluation.Retirements.Count == 0)
            return evaluation;

        foreach (var (key, retiredAt) in evaluation.Retirements)
            key.RetiredAt = retiredAt;

        if (evaluation.NeedsNewKey)
            keys.Add(context.SigningKeys.Add(CreateKey(now)).Entity);

        await context.SaveChangesAsync(cancellationToken);
        return SigningKeyPolicy.Evaluate(keys, now, options.Value);
    }

    public static SigningKey CreateKey(DateTimeOffset now)
    {
        using var rsa = RSA.Create(2048);
        return new SigningKey
        {
            Kid = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(12)),
            PrivateKeyPkcs8 = rsa.ExportPkcs8PrivateKey(),
            CreatedAt = now,
        };
    }

    /// <summary>The public part of a key as a JWK (RFC 7517).</summary>
    public static object ToJwk(SigningKey key)
    {
        using var rsa = RSA.Create();
        rsa.ImportPkcs8PrivateKey(key.PrivateKeyPkcs8, out _);
        var parameters = rsa.ExportParameters(false);
        return new
        {
            kty = "RSA",
            use = "sig",
            alg = "RS256",
            kid = key.Kid,
            n = WebEncoders.Base64UrlEncode(parameters.Modulus!),
            e = WebEncoders.Base64UrlEncode(parameters.Exponent!),
        };
    }
}

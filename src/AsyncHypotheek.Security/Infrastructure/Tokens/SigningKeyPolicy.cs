using AsyncHypotheek.Security.Domain;

namespace AsyncHypotheek.Security.Infrastructure.Tokens;

public sealed record SigningKeyEvaluation(
    SigningKey? Signing,
    IReadOnlyList<SigningKey> Published,
    IReadOnlyDictionary<SigningKey, DateTimeOffset> Retirements,
    bool NeedsNewKey);

/// <summary>
/// Key rotation with overlap. A new key is published at once but only signs after one token
/// lifetime plus a margin, so verifiers have fetched it. The key it replaces keeps being
/// published for one more token lifetime plus margin so tokens it signed stay valid.
/// </summary>
public static class SigningKeyPolicy
{
    public static SigningKeyEvaluation Evaluate(IReadOnlyCollection<SigningKey> keys, DateTimeOffset now, AuthOptions options)
    {
        var overlap = options.AccessTokenLifetime + options.KeyOverlapMargin;
        var live = keys
            .Where(k => k.RetiredAt is null || k.RetiredAt > now)
            .OrderByDescending(k => k.CreatedAt)
            .ToList();

        // Newest key that has been published long enough; otherwise (bootstrap) the oldest one.
        var signing = live.FirstOrDefault(k => k.CreatedAt + overlap <= now)
            ?? live.LastOrDefault();

        var retirements = new Dictionary<SigningKey, DateTimeOffset>();
        var published = new List<SigningKey>();
        foreach (var key in live)
        {
            if (signing is not null && key.CreatedAt < signing.CreatedAt)
            {
                var retiredAt = key.RetiredAt ?? signing.CreatedAt + overlap + overlap;
                if (key.RetiredAt is null)
                    retirements[key] = retiredAt;
                if (retiredAt <= now)
                    continue;
            }
            published.Add(key);
        }

        var needsNewKey = live.Count == 0 || live[0].CreatedAt + options.KeyRotationInterval <= now;
        return new SigningKeyEvaluation(signing, published, retirements, needsNewKey);
    }
}

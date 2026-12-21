using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Infrastructure.Tokens;

namespace AsyncHypotheek.Security.Tests.Infrastructure.Tokens;

public class SigningKeyPolicyTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly AuthOptions Options = new(); // 15 min + 5 min overlap, rotate after 30 days
    private static readonly TimeSpan Overlap = TimeSpan.FromMinutes(20);

    private static SigningKey Key(string kid, DateTimeOffset createdAt, DateTimeOffset? retiredAt = null)
        => new() { Kid = kid, PrivateKeyPkcs8 = [1], CreatedAt = createdAt, RetiredAt = retiredAt };

    [Test]
    public async Task RequestsFirstKeyWhenNoneExist()
    {
        var result = SigningKeyPolicy.Evaluate([], Start, Options);
        await Assert.That(result.NeedsNewKey).IsTrue();
        await Assert.That(result.Signing).IsNull();
    }

    [Test]
    public async Task SignsWithOnlyKeyImmediately()
    {
        var first = Key("a", Start);
        var result = SigningKeyPolicy.Evaluate([first], Start, Options);
        await Assert.That(result.Signing).IsSameReferenceAs(first);
        await Assert.That(result.NeedsNewKey).IsFalse();
    }

    [Test]
    public async Task PublishesNewKeyButKeepsSigningWithOldKeyDuringOverlap()
    {
        var old = Key("old", Start);
        var now = Start + Options.KeyRotationInterval;
        var fresh = Key("new", now);

        var result = SigningKeyPolicy.Evaluate([old, fresh], now + Overlap - TimeSpan.FromSeconds(1), Options);

        await Assert.That(result.Signing).IsSameReferenceAs(old);
        await Assert.That(result.Published.Count).IsEqualTo(2);
    }

    [Test]
    public async Task SwitchesToNewKeyAfterOverlapAndKeepsOldKeyPublishedForOneMoreOverlap()
    {
        var old = Key("old", Start);
        var created = Start + Options.KeyRotationInterval;
        var fresh = Key("new", created);

        var switched = SigningKeyPolicy.Evaluate([old, fresh], created + Overlap, Options);
        await Assert.That(switched.Signing).IsSameReferenceAs(fresh);
        await Assert.That(switched.Published.Count).IsEqualTo(2);
        await Assert.That(switched.Retirements[old]).IsEqualTo(created + Overlap + Overlap);

        old.RetiredAt = created + Overlap + Overlap;
        var retired = SigningKeyPolicy.Evaluate([old, fresh], created + Overlap + Overlap, Options);
        await Assert.That(retired.Published.Select(k => k.Kid).ToArray()).IsEquivalentTo(new[] { "new" });
    }

    [Test]
    public async Task RotatesWhenNewestKeyReachesRotationInterval()
    {
        var key = Key("a", Start);
        await Assert.That(SigningKeyPolicy.Evaluate([key], Start + Options.KeyRotationInterval - TimeSpan.FromSeconds(1), Options).NeedsNewKey).IsFalse();
        await Assert.That(SigningKeyPolicy.Evaluate([key], Start + Options.KeyRotationInterval, Options).NeedsNewKey).IsTrue();
    }
}

using AsyncHypotheek.Adviseur.Tests.Support;

namespace AsyncHypotheek.Adviseur.Tests.Infrastructure.Auth;

public class JwksKeyProviderTests
{
    [Test]
    public async Task UsesCacheWithinRefreshInterval()
    {
        var harness = new TokenHarness();
        harness.AddKey("k1");
        var provider = harness.Provider;

        await provider.GetKeyAsync("k1", CancellationToken.None);
        await provider.GetKeyAsync("k1", CancellationToken.None);

        await Assert.That(harness.JwksRequests).IsEqualTo(1);
    }

    [Test]
    public async Task UnknownKidRefetchIsRateLimited()
    {
        var harness = new TokenHarness();
        harness.AddKey("k1");
        var provider = harness.Provider;
        await provider.GetKeyAsync("k1", CancellationToken.None);

        var first = await provider.GetKeyAsync("unknown", CancellationToken.None);
        var second = await provider.GetKeyAsync("unknown", CancellationToken.None);

        await Assert.That(first).IsNull();
        await Assert.That(second).IsNull();
        await Assert.That(harness.JwksRequests).IsEqualTo(1); // within the min interval of the first fetch
    }

    [Test]
    public async Task RefetchesOnTimerAndDropsRetiredKeys()
    {
        var harness = new TokenHarness();
        harness.AddKey("k1");
        var provider = harness.Provider;
        await provider.GetKeyAsync("k1", CancellationToken.None);
        harness.AddKey("k2");
        harness.Time.Advance(harness.Options.JwksRefreshInterval);

        await Assert.That(await provider.GetKeyAsync("k2", CancellationToken.None)).IsNotNull();
        await Assert.That(harness.JwksRequests).IsEqualTo(2);
    }

    [Test]
    public async Task KeepsValidatingFromCacheWhenSecurityIsDown()
    {
        var harness = new TokenHarness();
        harness.AddKey("k1");
        var validator = harness.Validator(harness.Provider);
        await validator.ValidateAsync(harness.Issue("k1"), CancellationToken.None);

        harness.SecurityDown = true;
        harness.Time.Advance(harness.Options.JwksRefreshInterval + TimeSpan.FromSeconds(1));
        var result = await validator.ValidateAsync(harness.Issue("k1"), CancellationToken.None);

        await Assert.That(result.Status).IsEqualTo(Adviseur.Infrastructure.Auth.TokenStatus.Valid);
        await Assert.That(harness.JwksRequests).IsEqualTo(2); // the refresh was attempted and failed
    }

    [Test]
    public async Task UnknownKeyWhenSecurityIsDownAndCacheEmpty()
    {
        var harness = new TokenHarness { SecurityDown = true };
        harness.AddKey("k1");

        var key = await harness.Provider.GetKeyAsync("k1", CancellationToken.None);

        await Assert.That(key).IsNull();
    }
}

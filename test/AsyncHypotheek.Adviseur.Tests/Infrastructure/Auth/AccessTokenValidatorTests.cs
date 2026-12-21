using AsyncHypotheek.Adviseur.Infrastructure.Auth;
using AsyncHypotheek.Adviseur.Tests.Support;

namespace AsyncHypotheek.Adviseur.Tests.Infrastructure.Auth;

public class AccessTokenValidatorTests
{
    private static (TokenHarness Harness, AccessTokenValidator Validator) Create(string kid = "k1")
    {
        var harness = new TokenHarness();
        harness.AddKey(kid);
        return (harness, harness.Validator(harness.Provider));
    }

    [Test]
    public async Task AcceptsValidTokenAndExposesMedewerkerId()
    {
        var (harness, validator) = Create();

        var result = await validator.ValidateAsync(harness.Issue("k1"), CancellationToken.None);

        await Assert.That(result.Status).IsEqualTo(TokenStatus.Valid);
        await Assert.That(result.Claims!.Subject).IsEqualTo(harness.MedewerkerId);
        await Assert.That(result.Claims.Domain).IsEqualTo("Adviseur");
    }

    [Test]
    public async Task RejectsExpiredToken()
    {
        var (harness, validator) = Create();
        var token = harness.Issue("k1");
        harness.Time.Advance(TimeSpan.FromMinutes(15));

        var result = await validator.ValidateAsync(token, CancellationToken.None);

        await Assert.That(result.Status).IsEqualTo(TokenStatus.Expired);
    }

    [Test]
    public async Task RejectsTamperedPayload()
    {
        var (harness, validator) = Create();
        var parts = harness.Issue("k1").Split('.');
        var forged = System.Text.Encoding.UTF8.GetString(System.Buffers.Text.Base64Url.DecodeFromChars(parts[1]))
            .Replace(harness.MedewerkerId.ToString(), Guid.NewGuid().ToString());
        var token = $"{parts[0]}.{System.Buffers.Text.Base64Url.EncodeToString(System.Text.Encoding.UTF8.GetBytes(forged))}.{parts[2]}";

        var result = await validator.ValidateAsync(token, CancellationToken.None);

        await Assert.That(result.Status).IsEqualTo(TokenStatus.InvalidSignature);
    }

    [Test]
    public async Task RejectsTokenSignedWithAnotherKeyUnderKnownKid()
    {
        var (_, validator) = Create();
        var other = new TokenHarness();
        other.AddKey("k1");

        var result = await validator.ValidateAsync(other.Issue("k1"), CancellationToken.None);

        await Assert.That(result.Status).IsEqualTo(TokenStatus.InvalidSignature);
    }

    [Test]
    public async Task RejectsGarbage()
    {
        var (_, validator) = Create();

        await Assert.That((await validator.ValidateAsync("nope", CancellationToken.None)).Status).IsEqualTo(TokenStatus.Malformed);
        await Assert.That((await validator.ValidateAsync(null, CancellationToken.None)).Status).IsEqualTo(TokenStatus.Malformed);
    }

    [Test]
    public async Task WrongKidTriggersRefetchAndThenValidates()
    {
        var (harness, validator) = Create();
        await validator.ValidateAsync(harness.Issue("k1"), CancellationToken.None); // warm cache
        harness.AddKey("k2");
        var token = harness.Issue("k2");
        harness.Time.Advance(TimeSpan.FromMinutes(1)); // past min refetch interval

        var result = await validator.ValidateAsync(token, CancellationToken.None);

        await Assert.That(result.Status).IsEqualTo(TokenStatus.Valid);
        await Assert.That(harness.JwksRequests).IsEqualTo(2);
    }
}

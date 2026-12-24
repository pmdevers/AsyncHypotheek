using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Infrastructure.Tokens;

namespace AsyncHypotheek.Security.Tests.Infrastructure.Tokens;

public class JwtTokenServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);
    private static readonly AuthOptions Options = new();
    private static readonly SigningKey Key = SigningKeyRing.CreateKey(Now);

    private static AccessTokenClaims Claims(DateTimeOffset? expiresAt = null) => new(
        Guid.NewGuid(), [Rol.Klant, Rol.Adviseur], "jane@example.com", "Jane", Guid.NewGuid(), Now, expiresAt ?? Now.AddMinutes(15));

    [Test]
    public async Task AcceptsTokenSignedWithPublishedKey()
    {
        var claims = Claims();
        var token = JwtTokenService.Issue(claims, Key, Options);

        var result = JwtTokenService.Validate(token, [Key], Now.AddMinutes(1), Options);

        await Assert.That(result.Status).IsEqualTo(TokenStatus.Valid);
        await Assert.That(result.Claims!.Subject).IsEqualTo(claims.Subject);
        await Assert.That(result.Claims.Roles).IsEquivalentTo(new[] { Rol.Klant, Rol.Adviseur });
        await Assert.That(result.Claims.SessionId).IsEqualTo(claims.SessionId);
    }

    [Test]
    public async Task IssuesRepeatedRoleClaimAndNoDomainClaim()
    {
        var token = JwtTokenService.Issue(Claims(), Key, Options);

        var payload = System.Text.Json.Nodes.JsonNode.Parse(
            System.Text.Encoding.UTF8.GetString(Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlDecode(token.Split('.')[1])))!.AsObject();

        await Assert.That(payload.ContainsKey("domain")).IsFalse();
        await Assert.That(payload["role"]!.AsArray().Select(x => x!.GetValue<string>()).ToArray())
            .IsEquivalentTo(new[] { "Klant", "Adviseur" });
        foreach (var claim in new[] { "sub", "sid", "email", "name" })
            await Assert.That(payload.ContainsKey(claim)).IsTrue();
    }

    [Test]
    public async Task ReportsExpiredTokenButKeepsClaims()
    {
        var token = JwtTokenService.Issue(Claims(), Key, Options);

        var result = JwtTokenService.Validate(token, [Key], Now.AddMinutes(15), Options);

        await Assert.That(result.Status).IsEqualTo(TokenStatus.Expired);
        await Assert.That(result.Claims).IsNotNull();
    }

    [Test]
    public async Task RejectsTamperedPayload()
    {
        var parts = JwtTokenService.Issue(Claims(), Key, Options).Split('.');
        var forged = JwtTokenService.Issue(Claims(), Key, Options).Split('.');
        var token = $"{parts[0]}.{forged[1]}.{parts[2]}";

        var result = JwtTokenService.Validate(token, [Key], Now, Options);

        await Assert.That(result.Status).IsEqualTo(TokenStatus.InvalidSignature);
        await Assert.That(result.Claims).IsNull();
    }

    [Test]
    public async Task RejectsTokenSignedByOtherKeyWithSameKid()
    {
        var other = SigningKeyRing.CreateKey(Now);
        other.Kid = Key.Kid;
        var token = JwtTokenService.Issue(Claims(), other, Options);

        var result = JwtTokenService.Validate(token, [Key], Now, Options);

        await Assert.That(result.Status).IsEqualTo(TokenStatus.InvalidSignature);
    }

    [Test]
    public async Task RejectsUnknownKid()
    {
        var token = JwtTokenService.Issue(Claims(), Key, Options);
        var result = JwtTokenService.Validate(token, [], Now, Options);
        await Assert.That(result.Status).IsEqualTo(TokenStatus.UnknownKey);
    }

    [Test]
    public async Task RejectsOtherAudience()
    {
        var token = JwtTokenService.Issue(Claims(), Key, new AuthOptions { Audience = "elders" });
        var result = JwtTokenService.Validate(token, [Key], Now, Options);
        await Assert.That(result.Status).IsEqualTo(TokenStatus.Malformed);
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("abc")]
    [Arguments("a.b.c")]
    [Arguments("eyJhbGciOiJub25lIn0.e30.")]
    public async Task RejectsMalformedToken(string? token)
    {
        var result = JwtTokenService.Validate(token, [Key], Now, Options);
        await Assert.That(result.Status).IsEqualTo(TokenStatus.Malformed);
    }
}

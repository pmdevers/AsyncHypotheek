using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Tests.Support;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Text.Json;

namespace AsyncHypotheek.Security.Tests.Features.Auth;

public class GetJwksTests
{
    private static async Task<string[]> KidsAsync(IdentityHarness h)
    {
        var result = await GetJwks.HandleAsync(h.Keys, IdentityHarness.NewContext(), CancellationToken.None);
        var json = JsonSerializer.SerializeToElement(((JsonHttpResult<JwksResponse>)result).Value, JsonSerializerOptions.Web);
        return json.GetProperty("keys").EnumerateArray().Select(k => k.GetProperty("kid").GetString()!).ToArray();
    }

    [Test]
    public async Task PublishesPublicKeyOnlyAndRotatesWithOverlap()
    {
        using var h = new IdentityHarness();
        var first = await KidsAsync(h);
        await Assert.That(first.Length).IsEqualTo(1);

        var raw = JsonSerializer.Serialize(
            ((JsonHttpResult<JwksResponse>)await GetJwks.HandleAsync(h.Keys, IdentityHarness.NewContext(), CancellationToken.None)).Value,
            JsonSerializerOptions.Web);
        await Assert.That(raw).Contains("\"n\":");
        await Assert.That(raw).DoesNotContain("\"d\":");

        // After the rotation interval a second key is published next to the first.
        h.Time.Advance(h.Options.KeyRotationInterval);
        var overlapping = await KidsAsync(h);
        await Assert.That(overlapping.Length).IsEqualTo(2);
        await Assert.That(overlapping).Contains(first[0]);

        // Once the new key signs and one more token lifetime passed, the old key is retired.
        h.Time.Advance(TimeSpan.FromMinutes(40));
        var rotated = await KidsAsync(h);
        await Assert.That(rotated.Length).IsEqualTo(1);
        await Assert.That(rotated[0]).IsNotEqualTo(first[0]);
    }
}

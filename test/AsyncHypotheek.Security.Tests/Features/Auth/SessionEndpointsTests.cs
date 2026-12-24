using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Security.Tests.Features.Auth;

public class SessionEndpointsTests
{
    private static IOptions<AsyncHypotheek.Security.Infrastructure.Tokens.AuthOptions> Opts(IdentityHarness h)
        => Options.Create(h.Options);

    private static async Task<(string Access, string Refresh)> LoginAsync(IdentityHarness h)
    {
        var context = IdentityHarness.NewContext();
        await h.LoginAsync(context, Portal.Adviseur, "jane@example.com", IdentityHarness.Password);
        return (
            IdentityHarness.CookieValue(IdentityHarness.SetCookie(context, "ah_access")!),
            IdentityHarness.CookieValue(IdentityHarness.SetCookie(context, "ah_refresh")!));
    }

    private static Task<IResult> MeAsync(IdentityHarness h, string? cookies)
        => Me.HandleAsync(h.Sessions, h.Keys, h.Time, Opts(h), IdentityHarness.NewContext(cookies), CancellationToken.None);

    [Test]
    public async Task MeReturnsSubjectAndExpiryForValidCookie()
    {
        using var h = new IdentityHarness();
        var user = await h.AddUserAsync();
        var (access, _) = await LoginAsync(h);

        var result = (Ok<SessionResponse>)await MeAsync(h, $"ah_access={access}");

        await Assert.That(result.Value!.SubjectId).IsEqualTo(user.SubjectId);
        await Assert.That(result.Value.Roles).IsEquivalentTo(new[] { "Adviseur" });
        await Assert.That(result.Value.ExpiresAt).IsEqualTo(h.Time.GetUtcNow().AddMinutes(15));
    }

    [Test]
    public async Task MeAnswers401WithoutCookie()
    {
        using var h = new IdentityHarness();
        var result = (JsonHttpResult<ApiError>)await MeAsync(h, null);
        await Assert.That(result.StatusCode).IsEqualTo(401);
        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.NietIngelogd);
    }

    [Test]
    public async Task MeAnswers401ForExpiredToken()
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync();
        var (access, _) = await LoginAsync(h);
        h.Time.Advance(TimeSpan.FromMinutes(15));

        var result = (JsonHttpResult<ApiError>)await MeAsync(h, $"ah_access={access}");

        await Assert.That(result.StatusCode).IsEqualTo(401);
        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.TokenVerlopen);
    }

    [Test]
    public async Task MeAnswers401ForGarbageToken()
    {
        using var h = new IdentityHarness();
        var result = (JsonHttpResult<ApiError>)await MeAsync(h, "ah_access=rommel");
        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.TokenOngeldig);
    }

    [Test]
    public async Task RefreshIssuesNewPairAndRejectsReplay()
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync();
        var (_, refresh) = await LoginAsync(h);
        h.Time.Advance(TimeSpan.FromMinutes(14));

        var context = IdentityHarness.NewContext($"ah_refresh={refresh}");
        var ok = (Ok<SessionResponse>)await Refresh.HandleAsync(h.Sessions, Opts(h), context, CancellationToken.None);
        await Assert.That(ok.Value!.ExpiresAt).IsEqualTo(h.Time.GetUtcNow().AddMinutes(15));
        await Assert.That(IdentityHarness.CookieValue(IdentityHarness.SetCookie(context, "ah_refresh")!)).IsNotEqualTo(refresh);

        var replay = IdentityHarness.NewContext($"ah_refresh={refresh}");
        var rejected = (JsonHttpResult<ApiError>)await Refresh.HandleAsync(h.Sessions, Opts(h), replay, CancellationToken.None);
        await Assert.That(rejected.StatusCode).IsEqualTo(401);
        await Assert.That(rejected.Value!.Code).IsEqualTo(ErrorCodes.SessieOngeldig);
        await Assert.That(IdentityHarness.SetCookie(replay, "ah_refresh")).Contains("expires=Thu, 01 Jan 1970");
    }

    [Test]
    public async Task RefreshAnswers401WithoutCookie()
    {
        using var h = new IdentityHarness();
        var result = (JsonHttpResult<ApiError>)await Refresh.HandleAsync(
            h.Sessions, Opts(h), IdentityHarness.NewContext(), CancellationToken.None);
        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.NietIngelogd);
    }

    [Test]
    public async Task LogoutRevokesSessionSoMeAndRefreshFail()
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync();
        var (access, refresh) = await LoginAsync(h);

        var context = IdentityHarness.NewContext($"ah_access={access}; ah_refresh={refresh}");
        var result = await Logout.HandleAsync(h.Sessions, h.Keys, h.Time, Opts(h), context, CancellationToken.None);

        await Assert.That(result).IsTypeOf<NoContent>();
        await Assert.That(IdentityHarness.SetCookie(context, "ah_access")).Contains("expires=Thu, 01 Jan 1970");

        var me = (JsonHttpResult<ApiError>)await MeAsync(h, $"ah_access={access}");
        await Assert.That(me.Value!.Code).IsEqualTo(ErrorCodes.SessieOngeldig);

        var refreshed = (JsonHttpResult<ApiError>)await Refresh.HandleAsync(
            h.Sessions, Opts(h), IdentityHarness.NewContext($"ah_refresh={refresh}"), CancellationToken.None);
        await Assert.That(refreshed.StatusCode).IsEqualTo(401);
    }
}

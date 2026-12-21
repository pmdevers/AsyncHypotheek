using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AsyncHypotheek.Security.Tests.Features.Auth;

public class LoginTests
{
    [Test]
    public async Task SetsHttpOnlySecureLaxCookiesWithRefreshOnAuthPath()
    {
        using var h = new IdentityHarness();
        var user = await h.AddUserAsync();
        var context = IdentityHarness.NewContext();

        var result = await h.LoginAsync(context, UserDomain.Adviseur, "jane@example.com", IdentityHarness.Password);

        var ok = (Ok<SessionResponse>)result;
        await Assert.That(ok.Value!.SubjectId).IsEqualTo(user.SubjectId);
        await Assert.That(ok.Value.ExpiresAt).IsEqualTo(h.Time.GetUtcNow().AddMinutes(15));

        var access = IdentityHarness.SetCookie(context, "ah_access")!;
        var refresh = IdentityHarness.SetCookie(context, "ah_refresh")!;
        foreach (var cookie in new[] { access, refresh })
        {
            await Assert.That(cookie).Contains("httponly");
            await Assert.That(cookie).Contains("secure");
            await Assert.That(cookie).Contains("samesite=lax");
        }

        await Assert.That(access).Contains("path=/;");
        await Assert.That(refresh).Contains("path=/auth");
    }

    [Test]
    [Arguments("jane@example.com", "fout-wachtwoord")]
    [Arguments("niemand@example.com", IdentityHarness.Password)]
    public async Task AnswersGenericErrorForWrongCredentials(string email, string password)
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync();
        var context = IdentityHarness.NewContext();

        var result = (JsonHttpResult<ApiError>)await h.LoginAsync(context, UserDomain.Adviseur, email, password);

        await Assert.That(result.StatusCode).IsEqualTo(401);
        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.OnjuisteGegevens);
        await Assert.That(IdentityHarness.SetCookie(context, "ah_access")).IsNull();
    }

    [Test]
    public async Task DoesNotLogInUserOfOtherDomain()
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync(UserDomain.Klant);

        var result = (JsonHttpResult<ApiError>)await h.LoginAsync(
            IdentityHarness.NewContext(), UserDomain.Adviseur, "jane@example.com", IdentityHarness.Password);

        await Assert.That(result.StatusCode).IsEqualTo(401);
    }

    [Test]
    public async Task RateLimitsPerEmailAfterFiveAttemptsAndRecoversAfterWindow()
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync();

        for (var i = 0; i < 5; i++)
        {
            // Different IPs: the email limit alone must trigger.
            var attempt = (JsonHttpResult<ApiError>)await h.LoginAsync(
                IdentityHarness.NewContext(ip: $"10.0.0.{i + 1}"), UserDomain.Adviseur, "jane@example.com", "fout");
            await Assert.That(attempt.StatusCode).IsEqualTo(401);
        }

        var context = IdentityHarness.NewContext(ip: "10.0.0.99");
        var blocked = (JsonHttpResult<ApiError>)await h.LoginAsync(
            context, UserDomain.Adviseur, "jane@example.com", IdentityHarness.Password);
        await Assert.That(blocked.StatusCode).IsEqualTo(429);
        await Assert.That(blocked.Value!.Code).IsEqualTo(ErrorCodes.TeVeelPogingen);
        await Assert.That(context.Response.Headers.RetryAfter.ToString()).IsNotEmpty();

        h.Time.Advance(TimeSpan.FromMinutes(1));
        var recovered = await h.LoginAsync(
            IdentityHarness.NewContext(ip: "10.0.0.99"), UserDomain.Adviseur, "jane@example.com", IdentityHarness.Password);
        await Assert.That(recovered).IsTypeOf<Ok<SessionResponse>>();
    }

    [Test]
    public async Task RateLimitsPerIpAcrossEmails()
    {
        using var h = new IdentityHarness();
        for (var i = 0; i < 5; i++)
            await h.LoginAsync(IdentityHarness.NewContext(), UserDomain.Adviseur, $"user{i}@example.com", "fout");

        var blocked = (JsonHttpResult<ApiError>)await h.LoginAsync(
            IdentityHarness.NewContext(), UserDomain.Adviseur, "ander@example.com", "fout");

        await Assert.That(blocked.StatusCode).IsEqualTo(429);
    }
}

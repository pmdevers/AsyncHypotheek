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

        var result = await h.LoginAsync(context, Portal.Adviseur, "jane@example.com", IdentityHarness.Password);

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

        var result = (JsonHttpResult<ApiError>)await h.LoginAsync(context, Portal.Adviseur, email, password);

        await Assert.That(result.StatusCode).IsEqualTo(401);
        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.OnjuisteGegevens);
        await Assert.That(IdentityHarness.SetCookie(context, "ah_access")).IsNull();
    }

    [Test]
    [Arguments(Rol.Klant, Portal.Klant)]
    [Arguments(Rol.Adviseur, Portal.Adviseur)]
    [Arguments(Rol.Acceptant, Portal.Acceptant)]
    [Arguments(Rol.Beheerder, Portal.Beheer)]
    public async Task LogsInWhenUserHoldsThePortalsRole(Rol rol, Portal portal)
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync(rol);

        var result = await h.LoginAsync(IdentityHarness.NewContext(), portal, "jane@example.com", IdentityHarness.Password);

        var ok = (Ok<SessionResponse>)result;
        await Assert.That(ok.Value!.Roles).IsEquivalentTo(new[] { rol.ToString() });
    }

    [Test]
    [Arguments(Rol.Klant, Portal.Adviseur)]
    [Arguments(Rol.Adviseur, Portal.Beheer)]
    [Arguments(Rol.Adviseur, Portal.Klant)]
    [Arguments(Rol.Beheerder, Portal.Adviseur)]
    public async Task RefusesPortalWithoutTheRequiredRoleAndSetsNoCookies(Rol rol, Portal portal)
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync(rol);
        var context = IdentityHarness.NewContext();

        var result = (JsonHttpResult<ApiError>)await h.LoginAsync(context, portal, "jane@example.com", IdentityHarness.Password);

        await Assert.That(result.StatusCode).IsEqualTo(403);
        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.GeenToegang);
        await Assert.That(IdentityHarness.SetCookie(context, "ah_access")).IsNull();
    }

    [Test]
    public async Task UserWithSeveralRolesLogsInToEachPortalAndTokenCarriesAllRoles()
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync("jane@example.com", Rol.Klant, Rol.Adviseur);

        var klant = (Ok<SessionResponse>)await h.LoginAsync(IdentityHarness.NewContext(), Portal.Klant, "Jane@Example.com", IdentityHarness.Password);
        var adviseur = await h.LoginAsync(IdentityHarness.NewContext(), Portal.Adviseur, "jane@example.com", IdentityHarness.Password);
        var acceptant = (JsonHttpResult<ApiError>)await h.LoginAsync(IdentityHarness.NewContext(), Portal.Acceptant, "jane@example.com", IdentityHarness.Password);

        await Assert.That(klant.Value!.Roles).IsEquivalentTo(new[] { "Klant", "Adviseur" });
        await Assert.That(adviseur).IsTypeOf<Ok<SessionResponse>>();
        await Assert.That(acceptant.StatusCode).IsEqualTo(403);
    }

    [Test]
    public async Task DeactivatedUserCannotLogInAndGetsTheGenericError()
    {
        using var h = new IdentityHarness();
        var user = await h.AddUserAsync();
        user.Gedeactiveerd = true;
        await h.Db.SaveChangesAsync();

        var result = (JsonHttpResult<ApiError>)await h.LoginAsync(
            IdentityHarness.NewContext(), Portal.Adviseur, "jane@example.com", IdentityHarness.Password);

        await Assert.That(result.StatusCode).IsEqualTo(401);
        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.OnjuisteGegevens);
    }

    [Test]
    public async Task WrongPasswordForMissingRoleStaysGenericSoRolesDoNotLeak()
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync(Rol.Klant);

        var result = (JsonHttpResult<ApiError>)await h.LoginAsync(
            IdentityHarness.NewContext(), Portal.Beheer, "jane@example.com", "fout-wachtwoord");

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
                IdentityHarness.NewContext(ip: $"10.0.0.{i + 1}"), Portal.Adviseur, "jane@example.com", "fout");
            await Assert.That(attempt.StatusCode).IsEqualTo(401);
        }

        var context = IdentityHarness.NewContext(ip: "10.0.0.99");
        var blocked = (JsonHttpResult<ApiError>)await h.LoginAsync(
            context, Portal.Adviseur, "jane@example.com", IdentityHarness.Password);
        await Assert.That(blocked.StatusCode).IsEqualTo(429);
        await Assert.That(blocked.Value!.Code).IsEqualTo(ErrorCodes.TeVeelPogingen);
        await Assert.That(context.Response.Headers.RetryAfter.ToString()).IsNotEmpty();

        h.Time.Advance(TimeSpan.FromMinutes(1));
        var recovered = await h.LoginAsync(
            IdentityHarness.NewContext(ip: "10.0.0.99"), Portal.Adviseur, "jane@example.com", IdentityHarness.Password);
        await Assert.That(recovered).IsTypeOf<Ok<SessionResponse>>();
    }

    [Test]
    public async Task RateLimitsPerIpAcrossEmails()
    {
        using var h = new IdentityHarness();
        for (var i = 0; i < 5; i++)
            await h.LoginAsync(IdentityHarness.NewContext(), Portal.Adviseur, $"user{i}@example.com", "fout");

        var blocked = (JsonHttpResult<ApiError>)await h.LoginAsync(
            IdentityHarness.NewContext(), Portal.Adviseur, "ander@example.com", "fout");

        await Assert.That(blocked.StatusCode).IsEqualTo(429);
    }
}

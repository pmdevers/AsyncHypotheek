using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net;
using System.Net.Http.Json;

namespace AsyncHypotheek.Security.Tests.Features.Auth;

/// <summary>Runs the real endpoints in-process (Kestrel on a free loopback port, in-memory database).</summary>
public class AuthEndpointsTests
{
    private const string Password = "Correct-Horse-1";

    private static async Task<(WebApplication App, HttpClient Client)> StartAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var services = builder.Services;
        var dbName = Guid.NewGuid().ToString();
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.Configure<AuthOptions>(_ => { });
        services.AddAntiforgery(o => o.HeaderName = "X-XSRF-TOKEN");
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<LoginRateLimiter>();
        services.AddScoped<SigningKeyRing>();
        services.AddScoped<SessionService>();
        services.AddTransient<RequireAntiforgery>();

        var app = builder.Build();
        app.UseAntiforgery();
        app.MapAuth();

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = new User { UserId = UserKey.Create("jane@example.com"), SubjectId = Guid.NewGuid(), Name = "Jane", Rollen = [Rol.Adviseur] };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Password);
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        await app.StartAsync();
        var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
        // Cookies are Secure; the loopback test server speaks plain HTTP, so keep them manually.
        handler.UseCookies = false;
        return (app, new HttpClient(handler) { BaseAddress = new Uri(app.Urls.First()) });
    }

    private static string CookieHeader(HttpResponseMessage response, params string[] names)
        => string.Join("; ", response.Headers.GetValues("Set-Cookie")
            .Select(c => c.Split(';')[0])
            .Where(c => names.Any(n => c.StartsWith(n, StringComparison.Ordinal))));

    private static async Task<(string Token, string Cookie)> AntiforgeryAsync(HttpClient client)
    {
        var response = await client.GetAsync("/auth/antiforgery/token");
        return (await response.Content.ReadAsStringAsync(), CookieHeader(response, ".AspNetCore.Antiforgery"));
    }

    private static HttpRequestMessage Post(string url, string token, string cookie, object? body = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("X-XSRF-TOKEN", token);
        request.Headers.Add("Cookie", cookie);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return request;
    }

    [Test]
    public async Task RejectsStateChangingRequestsWithoutAntiforgeryToken()
    {
        var (app, client) = await StartAsync();
        await using var _ = app;
        using var __ = client;

        foreach (var route in new[] { "/auth/login", "/auth/logout", "/auth/refresh" })
        {
            var response = await client.PostAsJsonAsync(route, new { portal = "adviseur", email = "jane@example.com", password = Password });
            var error = await response.Content.ReadFromJsonAsync<ApiError>();

            await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
            await Assert.That(error!.Code).IsEqualTo(ErrorCodes.AntiforgeryOngeldig);
        }
    }

    [Test]
    public async Task LogsInReadsMeRefreshesAndLogsOut()
    {
        var (app, client) = await StartAsync();
        await using var _ = app;
        using var __ = client;
        var (token, antiforgeryCookie) = await AntiforgeryAsync(client);

        var login = await client.SendAsync(Post("/auth/login", token, antiforgeryCookie,
            new { portal = "adviseur", email = "Jane@Example.com", password = Password }));
        await Assert.That(login.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var sessionCookies = CookieHeader(login, "ah_access", "ah_refresh");

        var me = new HttpRequestMessage(HttpMethod.Get, "/auth/me");
        me.Headers.Add("Cookie", sessionCookies);
        var meResponse = await client.SendAsync(me);
        await Assert.That(meResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var body = await meResponse.Content.ReadFromJsonAsync<SessionResponse>();
        await Assert.That(body!.Email).IsEqualTo("jane@example.com");

        var refreshed = await client.SendAsync(Post("/auth/refresh", token, $"{antiforgeryCookie}; {sessionCookies}"));
        await Assert.That(refreshed.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var replay = await client.SendAsync(Post("/auth/refresh", token, $"{antiforgeryCookie}; {sessionCookies}"));
        await Assert.That(replay.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);

        var jwks = await client.GetStringAsync("/.well-known/jwks.json");
        await Assert.That(jwks).Contains("\"kid\"");

        var anonymous = await client.GetAsync("/auth/me");
        await Assert.That(anonymous.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        await Assert.That(anonymous.Content.Headers.ContentType!.MediaType).IsEqualTo("application/json");
    }
}

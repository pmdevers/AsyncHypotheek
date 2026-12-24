using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Security.Tests.Support;

/// <summary>Wires the identity services over an in-memory database and a controllable clock.</summary>
public sealed class IdentityHarness : IDisposable
{
    public const string Password = "Correct-Horse-1";

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.Zero));
    public AuthOptions Options { get; } = new();
    public AppDbContext Db { get; }
    public IPasswordHasher<User> Hasher { get; } = new PasswordHasher<User>();
    public SigningKeyRing Keys { get; }
    public SessionService Sessions { get; }
    public LoginRateLimiter Limiter { get; }

    public IdentityHarness()
    {
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        var options = Microsoft.Extensions.Options.Options.Create(Options);
        Keys = new SigningKeyRing(Db, Time, options);
        Sessions = new SessionService(Db, Keys, Time, options);
        Limiter = new LoginRateLimiter(Time, options);
    }

    public Task<User> AddUserAsync(Rol rol = Rol.Adviseur, string email = "jane@example.com")
        => AddUserAsync(email, rol);

    public async Task<User> AddUserAsync(string email, params Rol[] roles)
    {
        var user = new User
        {
            UserId = UserKey.Create(email),
            SubjectId = Guid.NewGuid(),
            Name = "Jane",
            Rollen = RolSet.Normalize(roles),
        };
        user.PasswordHash = Hasher.HashPassword(user, Password);
        Db.Users.Add(user);
        await Db.SaveChangesAsync();
        return user;
    }

    public Task<IResult> LoginAsync(HttpContext httpContext, Portal portal, string email, string password)
        => Login.HandleAsync(
            new Login.Request(email, password, portal), Sessions, Limiter, Hasher,
            Microsoft.Extensions.Options.Options.Create(Options), httpContext, CancellationToken.None);

    public static DefaultHttpContext NewContext(string? cookies = null, string ip = "10.0.0.1")
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse(ip);
        if (cookies is not null)
            context.Request.Headers.Cookie = cookies;
        return context;
    }

    /// <summary>Value of a cookie from the Set-Cookie headers of a response, or null.</summary>
    public static string? SetCookie(HttpContext context, string name)
        => context.Response.Headers.SetCookie.FirstOrDefault(x => x!.StartsWith(name + "=", StringComparison.Ordinal));

    public static string CookieValue(string setCookie)
        => setCookie.Split(';')[0].Split('=', 2)[1];

    public void Dispose() => Db.Dispose();
}

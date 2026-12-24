using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Security.Tests.Support;

/// <summary>
/// Runs Beheerder-only handlers behind the real <see cref="RequireBeheerder"/> filter: the actor logs in, the
/// access cookie goes on the request, and the handler only runs when the filter lets the request through.
/// </summary>
public sealed class BeheerHarness : IDisposable
{
    public IdentityHarness Identity { get; } = new();
    public RecordingProducer Producer { get; } = new();
    public PasswordTokenService Tokens { get; }
    public IOptions<AsyncHypotheek.Security.Infrastructure.Tokens.AuthOptions> Options { get; }
    public User Actor { get; private set; } = default!;

    public BeheerHarness()
    {
        Options = Microsoft.Extensions.Options.Options.Create(Identity.Options);
        Tokens = new PasswordTokenService(Identity.Db, Identity.Time, Options);
    }

    /// <summary>Creates the acting Beheerder (email beheer@example.com).</summary>
    public static async Task<BeheerHarness> CreateAsync()
    {
        var harness = new BeheerHarness();
        harness.Actor = await harness.Identity.AddUserAsync(Rol.Beheerder, "beheer@example.com");
        return harness;
    }

    public async Task<User> AddUserAsync(string email, params Rol[] roles)
        => await Identity.AddUserAsync(email, roles);

    /// <summary>Logs in <paramref name="user"/> (default: the Beheerder) and returns its access cookie header.</summary>
    public async Task<string> CookieAsync(User? user = null, Portal portal = Portal.Beheer)
    {
        user ??= Actor;
        var context = IdentityHarness.NewContext();
        var result = await Identity.LoginAsync(context, portal, user.UserId.Email.Value, IdentityHarness.Password);
        if (IdentityHarness.SetCookie(context, "ah_access") is not { } cookie)
            throw new InvalidOperationException($"Login failed: {result}");
        return $"ah_access={IdentityHarness.CookieValue(cookie)}";
    }

    public RequireBeheerder Filter() => new(Identity.Keys, Identity.Sessions, Identity.Db, Identity.Time, Options);

    /// <summary>Runs the filter, then <paramref name="handler"/>; returns the filter's or handler's result.</summary>
    public async Task<IResult> RunAsync(string? cookie, Func<HttpContext, Task<IResult>> handler)
    {
        var httpContext = IdentityHarness.NewContext(cookie);
        var result = await Filter().InvokeAsync(
            new DefaultEndpointFilterInvocationContext(httpContext),
            async _ => await handler(httpContext));
        return (IResult)result!;
    }

    public void Dispose() => Identity.Dispose();
}

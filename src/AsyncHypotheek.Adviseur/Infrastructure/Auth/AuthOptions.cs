namespace AsyncHypotheek.Adviseur.Infrastructure.Auth;

/// <summary>
/// Settings for validating the access JWT issued by Security (configuration section <c>Auth</c>).
/// Issuer, audience and cookie name must match Security's <c>Auth</c> section.
/// </summary>
public class AuthOptions
{
    public const string SectionName = "Auth";

    public string Issuer { get; set; } = "AsyncHypotheek.Security";
    public string Audience { get; set; } = "AsyncHypotheek";
    public string AccessCookieName { get; set; } = "ah_access";

    /// <summary>
    /// Base address of Security. Optional override; normally resolved from the Aspire
    /// <c>services:security:*</c> configuration set by <c>WithReference(security)</c>.
    /// </summary>
    public string? SecurityBaseAddress { get; set; }

    public string JwksPath { get; set; } = "/.well-known/jwks.json";

    /// <summary>Keys are refetched on this timer (also picks up rotation and retirement).</summary>
    public TimeSpan JwksRefreshInterval { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>Minimum time between two fetch attempts, e.g. for unknown <c>kid</c>s or while Security is down.</summary>
    public TimeSpan JwksMinRefetchInterval { get; set; } = TimeSpan.FromSeconds(30);

    public TimeSpan JwksFetchTimeout { get; set; } = TimeSpan.FromSeconds(5);
}

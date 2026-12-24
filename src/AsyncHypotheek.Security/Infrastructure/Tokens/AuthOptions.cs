namespace AsyncHypotheek.Security.Infrastructure.Tokens;

/// <summary>Settings for the identity provider (configuration section <c>Auth</c>).</summary>
public class AuthOptions
{
    public const string SectionName = "Auth";

    public string Issuer { get; set; } = "AsyncHypotheek.Security";
    public string Audience { get; set; } = "AsyncHypotheek";

    /// <summary>Lifetime of the signed access JWT.</summary>
    public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>Absolute lifetime of a session, regardless of rotation.</summary>
    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromHours(12);

    /// <summary>Age after which a new signing key is published.</summary>
    public TimeSpan KeyRotationInterval { get; set; } = TimeSpan.FromDays(30);

    /// <summary>Extra time added to one token lifetime before a key starts signing / is retired.</summary>
    public TimeSpan KeyOverlapMargin { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>How long a set-password (invite) token is valid.</summary>
    public TimeSpan InviteLifetime { get; set; } = TimeSpan.FromHours(48);

    /// <summary>Path (relative to the portal origin) of the set-password page that the invite link points to.</summary>
    public string InviteLinkPath { get; set; } = "/adviseur/wachtwoord";

    public int MinimumPasswordLength { get; set; } = 12;

    public int LoginAttemptsPerWindow { get; set; } = 5;
    public TimeSpan LoginWindow { get; set; } = TimeSpan.FromMinutes(1);

    public string AccessCookieName { get; set; } = "ah_access";
    public string RefreshCookieName { get; set; } = "ah_refresh";
    public string RefreshCookiePath { get; set; } = "/auth";
    public string AntiforgeryHeaderName { get; set; } = "X-XSRF-TOKEN";
}

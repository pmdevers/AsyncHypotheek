namespace AsyncHypotheek.Security.Domain;

/// <summary>
/// One opaque refresh token of a session. Only its SHA-256 hash is stored. A token is
/// consumed when rotated; presenting a consumed or revoked token revokes the whole session.
/// </summary>
public class RefreshToken
{
    public string TokenHash { get; set; } = default!;
    public Guid SessionId { get; set; }
    public UserKey UserId { get; set; }
    public DateTimeOffset IssuedAt { get; set; }

    /// <summary>Absolute end of the session; copied unchanged to every rotated token.</summary>
    public DateTimeOffset SessionExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

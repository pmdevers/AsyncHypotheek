namespace AsyncHypotheek.Security.Domain;

/// <summary>
/// Single-use set-password (invite) token of a user. Only its SHA-256 hash is stored;
/// the token itself travels once, in the <c>UserInvited</c> event.
/// </summary>
public class PasswordToken
{
    public string TokenHash { get; set; } = default!;
    public UserKey UserId { get; set; }
    public DateTimeOffset IssuedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
}

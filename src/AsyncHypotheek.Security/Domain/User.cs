using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Security.Domain;

public record class User
{
    public UserKey UserId { get; set; }

    /// <summary>Token subject: the MedewerkerId for <see cref="UserDomain.Adviseur"/>.</summary>
    public Guid SubjectId { get; set; }
    public NonEmptyString Name { get; set; } = default!;

    /// <summary>Null until the invited user sets a password.</summary>
    public string? PasswordHash { get; set; }

    public UserStatus Status => PasswordHash is null ? UserStatus.Uitgenodigd : UserStatus.Actief;
}

public enum UserStatus
{
    /// <summary>Created from a Medewerker, no password set yet.</summary>
    Uitgenodigd = 1,

    /// <summary>Has a password and can log in.</summary>
    Actief = 2,
}

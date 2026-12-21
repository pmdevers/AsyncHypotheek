using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Security.Domain;

public record class User
{
    public UserKey UserId { get; set; }

    /// <summary>Token subject: the MedewerkerId for <see cref="UserDomain.Adviseur"/>.</summary>
    public Guid SubjectId { get; set; }
    public NonEmptyString Name { get; set; } = default!;
    public NonEmptyString PasswordHash { get; set; } = default!;
}

using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Security.Domain;

public record class User
{
    public Email UserId { get; set; } = default!;
    public NonEmptyString Name { get; set; } = default!;
    public NonEmptyString PasswordHash { get; set; } = default!;
}

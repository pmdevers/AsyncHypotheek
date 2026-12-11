using AsyncHypotheek.Domain.ValueObjects;

namespace AsyncHypotheek.Domain.Entities;

public record class User
{
    public string UserId { get; set; } = string.Empty;
    public NonEmptyString Name { get; set; }
    public NonEmptyString PasswordHash { get; set; }
}

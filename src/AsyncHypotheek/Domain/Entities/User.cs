using AsyncHypotheek.Domain.ValueObjects;

namespace AsyncHypotheek.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public NonEmptyString Name { get; set; }
    public NonEmptyString PasswordHash { get; internal set; }
}


using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Klant.Domain;

public class User : IIdentifiable<Email>
{
    public required Email UserId { get; init; }
    public required string Name { get; init; }
    public required string PasswordHash { get; init; }

    Email IIdentifiable<Email>.Id => UserId;
}

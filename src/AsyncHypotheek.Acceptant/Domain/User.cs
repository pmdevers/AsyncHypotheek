using AsyncHypotheek.Acceptant.Domain.Abstractions;

namespace AsyncHypotheek.Acceptant.Domain;

public class User : IIdentifiable<string>
{
    public required string UserId { get; init; }
    public required string Name { get; init; }
    public required string PasswordHash { get; init; }

    string IIdentifiable<string>.Id => UserId;
}

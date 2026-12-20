using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Klant.Domain;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Klant.Tests;

public class UserTests
{
    [Test]
    public async Task IdentifiableIdIsTheUserId()
    {
        var user = new User { UserId = Email.Create("jane@example.com"), Name = "Jane", PasswordHash = "hash" };
        await Assert.That(((IIdentifiable<Email>)user).Id).IsEqualTo(user.UserId);
    }
}

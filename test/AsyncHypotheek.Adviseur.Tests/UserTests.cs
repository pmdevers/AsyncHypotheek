using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Domain.Abstractions;

namespace AsyncHypotheek.Adviseur.Tests;

public class UserTests
{
    [Test]
    public async Task IdentifiableIdIsTheUserId()
    {
        var user = new User { UserId = "jane@example.com", Name = "Jane", PasswordHash = "hash" };
        await Assert.That(((IIdentifiable<string>)user).Id).IsEqualTo("jane@example.com");
    }
}

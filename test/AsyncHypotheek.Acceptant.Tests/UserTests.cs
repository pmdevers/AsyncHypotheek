using AsyncHypotheek.Acceptant.Domain;
using AsyncHypotheek.Acceptant.Domain.Abstractions;

namespace AsyncHypotheek.Acceptant.Tests;

public class UserTests
{
    [Test]
    public async Task IdentifiableIdIsTheUserId()
    {
        var user = new User { UserId = "jane@example.com", Name = "Jane", PasswordHash = "hash" };
        await Assert.That(((IIdentifiable<string>)user).Id).IsEqualTo("jane@example.com");
    }
}

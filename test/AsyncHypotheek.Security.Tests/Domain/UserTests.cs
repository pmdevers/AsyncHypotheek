using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Security.Tests.Domain;

public class UserTests
{
    [Test]
    public async Task UserKeepsAssignedValues()
    {
        var user = new User { UserId = UserKey.Create(UserDomain.Adviseur, "jane@example.com"), Name = "Jane", PasswordHash = "hash" };
        await Assert.That(user.UserId.Email.Value).IsEqualTo("jane@example.com");
        await Assert.That(user.Name.ToString()).IsEqualTo("Jane");
    }
}

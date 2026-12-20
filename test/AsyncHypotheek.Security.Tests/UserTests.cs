using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Security.Tests;

public class UserTests
{
    [Test]
    public async Task UserKeepsAssignedValues()
    {
        var user = new User { UserId = Email.Create("jane@example.com"), Name = "Jane", PasswordHash = "hash" };
        await Assert.That(user.UserId.Value).IsEqualTo("jane@example.com");
        await Assert.That(user.Name.ToString()).IsEqualTo("Jane");
    }
}

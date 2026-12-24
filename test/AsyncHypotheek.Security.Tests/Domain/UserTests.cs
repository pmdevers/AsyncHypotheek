using AsyncHypotheek.Security.Domain;

namespace AsyncHypotheek.Security.Tests.Domain;

public class UserTests
{
    [Test]
    public async Task UserKeepsAssignedValues()
    {
        var user = new User
        {
            UserId = UserKey.Create("jane@example.com"), Name = "Jane", PasswordHash = "hash", Rollen = [Rol.Klant],
        };
        await Assert.That(user.UserId.Email.Value).IsEqualTo("jane@example.com");
        await Assert.That(user.Name.ToString()).IsEqualTo("Jane");
        await Assert.That(user.HasRol(Rol.Klant)).IsTrue();
        await Assert.That(user.HasRol(Rol.Beheerder)).IsFalse();
    }

    [Test]
    [Arguments(Portal.Klant, Rol.Klant)]
    [Arguments(Portal.Adviseur, Rol.Adviseur)]
    [Arguments(Portal.Acceptant, Rol.Acceptant)]
    [Arguments(Portal.Beheer, Rol.Beheerder)]
    public async Task PortalRequiresItsRole(Portal portal, Rol expected)
    {
        await Assert.That(portal.RequiredRol()).IsEqualTo(expected);
    }

    [Test]
    public async Task RolSetNormalizesAndRejectsEmptyOrUndefined()
    {
        await Assert.That(RolSet.Normalize([Rol.Beheerder, Rol.Klant, Rol.Klant])).IsEquivalentTo(new[] { Rol.Klant, Rol.Beheerder });
        await Assert.That(RolSet.IsValid([])).IsFalse();
        await Assert.That(RolSet.IsValid([(Rol)99])).IsFalse();
        await Assert.That(RolSet.IsValid([Rol.Acceptant])).IsTrue();
    }
}

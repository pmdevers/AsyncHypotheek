using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Users;

namespace AsyncHypotheek.Security.Tests.Features.Users;

public class UserProjectorTests
{
    private static readonly UserKey Key = UserKey.Create("jane@example.com");

    [Test]
    public async Task UserCreatedWithoutPasswordIsUitgenodigd()
    {
        var subject = Guid.NewGuid();

        var result = UserProjector.Apply(Key, null, new UserCreated(subject, "Jane", null, [Rol.Adviseur]));

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.State!.PasswordHash).IsNull();
        await Assert.That(result.State.Status).IsEqualTo(UserStatus.Uitgenodigd);
        await Assert.That(result.State.SubjectId).IsEqualTo(subject);
    }

    [Test]
    public async Task DuplicateUserCreatedFails()
    {
        var existing = UserProjector.Apply(Key, null, new UserCreated(Guid.NewGuid(), "Jane", null, [Rol.Adviseur])).State!;

        var result = UserProjector.Apply(Key, existing, new UserCreated(Guid.NewGuid(), "Andere", null, [Rol.Adviseur]));

        await Assert.That(result.Success).IsFalse();
    }

    [Test]
    public async Task PasswordChangedMakesUserActief()
    {
        var existing = UserProjector.Apply(Key, null, new UserCreated(Guid.NewGuid(), "Jane", null, [Rol.Adviseur])).State!;

        var result = UserProjector.Apply(existing, new UserPasswordChanged("hash"));

        await Assert.That(result.State!.Status).IsEqualTo(UserStatus.Actief);
    }

    [Test]
    public async Task UserInvitedKeepsStateAndFailsForUnknownUser()
    {
        var invited = new UserInvited("token", DateTimeOffset.UnixEpoch);
        var existing = UserProjector.Apply(Key, null, new UserCreated(Guid.NewGuid(), "Jane", null, [Rol.Adviseur])).State!;

        await Assert.That(UserProjector.Apply(existing, invited).State).IsEqualTo(existing);
        await Assert.That(UserProjector.Apply(null, invited).Success).IsFalse();
    }

    private static User Existing(params Rol[] roles)
        => UserProjector.Apply(Key, null, new UserCreated(Guid.NewGuid(), "Jane", null, roles)).State!;

    [Test]
    public async Task UserCreatedWithoutValidRolesFails()
    {
        await Assert.That(UserProjector.Apply(Key, null, new UserCreated(Guid.NewGuid(), "Jane", null, [])).Success).IsFalse();
        await Assert.That(UserProjector.Apply(Key, null, new UserCreated(Guid.NewGuid(), "Jane", null, [(Rol)99])).Success).IsFalse();
    }

    [Test]
    public async Task RolToegewezenAddsRoleAndIsIdempotent()
    {
        var existing = Existing(Rol.Klant);

        var added = UserProjector.Apply(existing, new UserRolToegewezen(Rol.Adviseur, Guid.NewGuid())).State!;
        var again = UserProjector.Apply(added, new UserRolToegewezen(Rol.Adviseur, Guid.NewGuid())).State!;

        await Assert.That(added.Rollen).IsEquivalentTo(new[] { Rol.Klant, Rol.Adviseur });
        await Assert.That(again.Rollen).IsEquivalentTo(new[] { Rol.Klant, Rol.Adviseur });
    }

    [Test]
    public async Task RolVerwijderdRemovesRoleButNeverTheLastOne()
    {
        var existing = Existing(Rol.Klant, Rol.Adviseur);

        var removed = UserProjector.Apply(existing, new UserRolVerwijderd(Rol.Klant, Guid.NewGuid()));
        var last = UserProjector.Apply(removed.State!, new UserRolVerwijderd(Rol.Adviseur, Guid.NewGuid()));
        var absent = UserProjector.Apply(removed.State!, new UserRolVerwijderd(Rol.Klant, Guid.NewGuid()));

        await Assert.That(removed.State!.Rollen).IsEquivalentTo(new[] { Rol.Adviseur });
        await Assert.That(last.Success).IsFalse();
        await Assert.That(absent.Success).IsTrue();
    }

    [Test]
    public async Task SystemUserIsReadOnly()
    {
        var system = UserProjector.Apply(Key, null,
            new UserCreated(Guid.NewGuid(), "Hoofd", "hash", [Rol.Beheerder], IsSystem: true)).State!;

        await Assert.That(system.IsSystem).IsTrue();
        await Assert.That(UserProjector.Apply(system, new UserRolToegewezen(Rol.Klant, Guid.NewGuid())).Success).IsFalse();
        await Assert.That(UserProjector.Apply(system, new UserRolVerwijderd(Rol.Beheerder, Guid.NewGuid())).Success).IsFalse();
        await Assert.That(UserProjector.Apply(system, new UserDeactivated(Guid.NewGuid())).Success).IsFalse();
    }

    [Test]
    public async Task DeactivateAndReactivateToggleStatusAndKeepRoles()
    {
        var existing = UserProjector.Apply(Existing(Rol.Klant), new UserPasswordChanged("hash")).State!;

        var deactivated = UserProjector.Apply(existing, new UserDeactivated(Guid.NewGuid())).State!;
        var reactivated = UserProjector.Apply(deactivated, new UserReactivated(Guid.NewGuid())).State!;

        await Assert.That(deactivated.Status).IsEqualTo(UserStatus.Gedeactiveerd);
        await Assert.That(deactivated.Rollen).IsEquivalentTo(new[] { Rol.Klant });
        await Assert.That(reactivated.Status).IsEqualTo(UserStatus.Actief);
    }

    [Test]
    public async Task RolesChangedIsAnAuditEventWithoutStateChange()
    {
        var existing = Existing(Rol.Klant);

        var result = UserProjector.Apply(existing, new RolesChanged(Guid.NewGuid(), [Rol.Klant], false));

        await Assert.That(result.State).IsEqualTo(existing);
        await Assert.That(UserProjector.Apply(null, new RolesChanged(Guid.NewGuid(), [Rol.Klant], false)).Success).IsFalse();
    }
}

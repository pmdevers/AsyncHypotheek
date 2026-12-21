using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Users;

namespace AsyncHypotheek.Security.Tests.Features.Users;

public class UserProjectorTests
{
    private static readonly UserKey Key = UserKey.Create(UserDomain.Adviseur, "jane@example.com");

    [Test]
    public async Task UserCreatedWithoutPasswordIsUitgenodigd()
    {
        var subject = Guid.NewGuid();

        var result = UserProjector.Apply(Key, null, new UserCreated(subject, "Jane", null));

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.State!.PasswordHash).IsNull();
        await Assert.That(result.State.Status).IsEqualTo(UserStatus.Uitgenodigd);
        await Assert.That(result.State.SubjectId).IsEqualTo(subject);
    }

    [Test]
    public async Task DuplicateUserCreatedFails()
    {
        var existing = UserProjector.Apply(Key, null, new UserCreated(Guid.NewGuid(), "Jane", null)).State!;

        var result = UserProjector.Apply(Key, existing, new UserCreated(Guid.NewGuid(), "Andere", null));

        await Assert.That(result.Success).IsFalse();
    }

    [Test]
    public async Task PasswordChangedMakesUserActief()
    {
        var existing = UserProjector.Apply(Key, null, new UserCreated(Guid.NewGuid(), "Jane", null)).State!;

        var result = UserProjector.Apply(existing, new UserPasswordChanged("hash"));

        await Assert.That(result.State!.Status).IsEqualTo(UserStatus.Actief);
    }

    [Test]
    public async Task UserInvitedKeepsStateAndFailsForUnknownUser()
    {
        var invited = new UserInvited("token", DateTimeOffset.UnixEpoch);
        var existing = UserProjector.Apply(Key, null, new UserCreated(Guid.NewGuid(), "Jane", null)).State!;

        await Assert.That(UserProjector.Apply(existing, invited).State).IsEqualTo(existing);
        await Assert.That(UserProjector.Apply(null, invited).Success).IsFalse();
    }
}

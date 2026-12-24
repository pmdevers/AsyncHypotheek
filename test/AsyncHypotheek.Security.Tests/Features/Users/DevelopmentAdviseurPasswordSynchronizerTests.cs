using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using AsyncHypotheek.Security.Tests.Support;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Security.Tests.Features.Users;

public class DevelopmentAdviseurPasswordSynchronizerTests
{
    private const string Email = "dev@example.com";
    private const string Password = "Development-Horse-1";

    [Test]
    public async Task SynchronizesInvitedUserThroughPasswordChangedEvent()
    {
        using var harness = new IdentityHarness();
        var user = new User
        {
            UserId = UserKey.Create(Email),
            SubjectId = Guid.NewGuid(),
            Name = "Dev Adviseur",
        };
        harness.Db.Users.Add(user);
        await harness.Db.SaveChangesAsync();

        var producer = new RecordingProducer();
        var synchronizer = Create(harness, producer);

        var synchronized = await synchronizer.SynchronizeAsync(
            harness.Db, user.UserId, Password, CancellationToken.None);

        await Assert.That(synchronized).IsTrue();
        var message = (UserPasswordChanged)producer.Produced.Single().Value!;
        await Assert.That(message.PasswordHash).IsNotEqualTo(Password);

        var verification = new PasswordHasher<User>().VerifyHashedPassword(user, message.PasswordHash, Password);
        await Assert.That(verification).IsEqualTo(PasswordVerificationResult.Success);
    }

    [Test]
    public async Task DoesNotPublishWhenConfiguredPasswordAlreadyMatches()
    {
        using var harness = new IdentityHarness();
        var user = await harness.AddUserAsync(Rol.Adviseur, Email);
        user.PasswordHash = harness.Hasher.HashPassword(user, Password);
        await harness.Db.SaveChangesAsync();

        var producer = new RecordingProducer();
        var synchronizer = Create(harness, producer);

        var synchronized = await synchronizer.SynchronizeAsync(
            harness.Db, user.UserId, Password, CancellationToken.None);

        await Assert.That(synchronized).IsTrue();
        await Assert.That(producer.Produced).IsEmpty();
    }

    [Test]
    public async Task CreatesMissingUserOnceThroughUserCreatedEvent()
    {
        using var harness = new IdentityHarness();
        var producer = new RecordingProducer();
        var synchronizer = Create(harness, producer);

        var first = await synchronizer.SynchronizeAsync(
            harness.Db, UserKey.Create(Email), Password, CancellationToken.None);
        var second = await synchronizer.SynchronizeAsync(
            harness.Db, UserKey.Create(Email), Password, CancellationToken.None);

        await Assert.That(first).IsFalse();
        await Assert.That(second).IsFalse();
        var created = (UserCreated)producer.Produced.Single().Value!;
        await Assert.That(created.Roles).IsEquivalentTo([Rol.Adviseur]);
        await Assert.That(created.PasswordHash).IsNotEqualTo(Password);
    }

    private static DevelopmentAdviseurPasswordSynchronizer Create(
        IdentityHarness harness,
        RecordingProducer producer)
        => new(
            new TestScopeFactory(harness.Db),
            Options.Create(new AdviseurSeedOptions { Email = Email, Password = Password }),
            Options.Create(harness.Options),
            harness.Hasher,
            producer,
            NullLogger<DevelopmentAdviseurPasswordSynchronizer>.Instance);

    private sealed class TestScopeFactory(AppDbContext context) : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => new TestScope(context);
    }

    private sealed class TestScope(AppDbContext context) : IServiceScope
    {
        public IServiceProvider ServiceProvider { get; } = new TestServiceProvider(context);
        public void Dispose() { }
    }

    private sealed class TestServiceProvider(AppDbContext context) : IServiceProvider
    {
        public object? GetService(Type serviceType)
            => serviceType == typeof(AppDbContext) ? context : null;
    }
}

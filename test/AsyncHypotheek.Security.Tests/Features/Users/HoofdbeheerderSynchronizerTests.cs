using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Tests.Support;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Security.Tests.Features.Users;

public class HoofdbeheerderSynchronizerTests
{
    private const string Email = "hoofd@example.com";
    private const string Password = "Config-Wachtwoord-1";
    private static readonly UserKey Key = UserKey.Create(Email);

    private static HoofdbeheerderOptions Config(string password = Password, string name = "Hoofdbeheerder") => new()
    {
        SubjectId = Guid.Parse("00000000-0000-0000-0000-00000000b001"),
        Email = Email,
        Name = name,
        Password = password,
    };

    private static HoofdbeheerderSynchronizer Create(
        IdentityHarness h, RecordingProducer producer, HoofdbeheerderOptions? options = null, string environment = "Development")
        => new(null!, Options.Create(options ?? Config()), Options.Create(h.Options), h.Hasher, producer,
            new FakeEnvironment(environment), NullLogger<HoofdbeheerderSynchronizer>.Instance);

    private static async Task<User> AddSystemAsync(IdentityHarness h, string password = Password)
    {
        var user = new User
        {
            UserId = Key, SubjectId = Config().SubjectId, Name = "Hoofdbeheerder",
            Rollen = [Rol.Beheerder], IsSystem = true,
        };
        user.PasswordHash = h.Hasher.HashPassword(user, password);
        h.Db.Users.Add(user);
        await h.Db.SaveChangesAsync();
        return user;
    }

    [Test]
    public async Task CreatesTheSystemBeheerderOnceUntilItIsProjected()
    {
        using var h = new IdentityHarness();
        var producer = new RecordingProducer();
        var sync = Create(h, producer);

        var first = await sync.SynchronizeAsync(h.Db, h.Sessions, Key, Config(), CancellationToken.None);
        var second = await sync.SynchronizeAsync(h.Db, h.Sessions, Key, Config(), CancellationToken.None);

        await Assert.That(first).IsFalse();
        await Assert.That(second).IsFalse();
        var (topic, key, value) = producer.Produced.Single();
        var created = (UserCreated)value!;
        await Assert.That(topic).IsEqualTo("user-events");
        await Assert.That((UserKey)key!).IsEqualTo(Key);
        await Assert.That(created.SubjectId).IsEqualTo(Config().SubjectId);
        await Assert.That(created.IsSystem).IsTrue();
        await Assert.That(created.Roles).IsEquivalentTo(new[] { Rol.Beheerder });
        await Assert.That(created.PasswordHash).IsNotNull().And.IsNotEqualTo(Password);
    }

    [Test]
    public async Task IsIdempotentWhenNothingChanged()
    {
        using var h = new IdentityHarness();
        await AddSystemAsync(h);
        var producer = new RecordingProducer();

        var done = await Create(h, producer).SynchronizeAsync(h.Db, h.Sessions, Key, Config(), CancellationToken.None);

        await Assert.That(done).IsTrue();
        await Assert.That(producer.Produced).IsEmpty();
    }

    [Test]
    public async Task ChangedPasswordIsResyncedAndRevokesRefreshSessions()
    {
        using var h = new IdentityHarness();
        var user = await AddSystemAsync(h, password: "Oud-Wachtwoord-123");
        var session = await h.Sessions.StartAsync(user, CancellationToken.None);
        var producer = new RecordingProducer();

        var done = await Create(h, producer).SynchronizeAsync(h.Db, h.Sessions, Key, Config(), CancellationToken.None);

        await Assert.That(done).IsTrue();
        var changed = (UserPasswordChanged)producer.Produced.Single().Value!;
        await Assert.That(h.Hasher.VerifyHashedPassword(user, changed.PasswordHash, Password))
            .IsNotEqualTo(PasswordVerificationResult.Failed);
        await Assert.That(await h.Sessions.IsRevokedAsync(session.Claims.SessionId, CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task ChangedNameIsResyncedWithoutRevokingSessions()
    {
        using var h = new IdentityHarness();
        var user = await AddSystemAsync(h);
        var session = await h.Sessions.StartAsync(user, CancellationToken.None);
        var producer = new RecordingProducer();

        await Create(h, producer).SynchronizeAsync(h.Db, h.Sessions, Key, Config(name: "Nieuwe Naam"), CancellationToken.None);

        await Assert.That(producer.Produced.Single().Value).IsEqualTo(new UserNameChanged("Nieuwe Naam"));
        await Assert.That(await h.Sessions.IsRevokedAsync(session.Claims.SessionId, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task ThrowsWhenTheEmailBelongsToAnotherGebruiker()
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync(Rol.Beheerder, Email);
        var sync = Create(h, new RecordingProducer());

        await Assert.That(async () => await sync.SynchronizeAsync(h.Db, h.Sessions, Key, Config(), CancellationToken.None))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ThrowsWhenTheConfiguredEmailChangedForAnExistingHoofdbeheerder()
    {
        using var h = new IdentityHarness();
        await AddSystemAsync(h);
        var other = Config();
        other.Email = "nieuw@example.com";
        var sync = Create(h, new RecordingProducer());

        await Assert.That(async () => await sync.SynchronizeAsync(
                h.Db, h.Sessions, UserKey.Create("nieuw@example.com"), other, CancellationToken.None))
            .Throws<InvalidOperationException>();
    }

    [Test]
    [Arguments("", Password)]
    [Arguments("geen-email", Password)]
    [Arguments(Email, "")]
    [Arguments(Email, "kort")]
    public async Task FailsFastOutsideDevelopmentWhenConfigurationIsMissingOrInvalid(string email, string password)
    {
        using var h = new IdentityHarness();
        var options = Config(password);
        options.Email = email;
        var sync = Create(h, new RecordingProducer(), options, environment: "Production");

        await Assert.That(async () => await sync.StartAsync(CancellationToken.None)).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task SkipsInDevelopmentWhenConfigurationIsMissing()
    {
        using var h = new IdentityHarness();
        var producer = new RecordingProducer();
        var sync = Create(h, producer, new HoofdbeheerderOptions(), environment: "Development");

        await sync.StartAsync(CancellationToken.None);
        await sync.StopAsync(CancellationToken.None);

        await Assert.That(producer.Produced).IsEmpty();
    }

    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Security";
        public string ContentRootPath { get; set; } = "/";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}

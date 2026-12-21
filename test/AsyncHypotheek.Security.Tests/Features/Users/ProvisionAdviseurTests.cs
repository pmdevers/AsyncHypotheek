using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace AsyncHypotheek.Security.Tests.Features.Users;

public class ProvisionAdviseurTests
{
    private static readonly MedewerkerState Jane = new(Guid.NewGuid(), "Jane", "Jansen", "Jane@Example.com");

    private sealed class Environment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Security";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static Task Provision(IdentityHarness h, RecordingProducer producer, MedewerkerState medewerker)
        => ProvisionAdviseur.HandleAsync(
            producer, h.Db, new PasswordTokenService(h.Db, h.Time, Microsoft.Extensions.Options.Options.Create(h.Options)),
            new Environment("Production"), NullLogger<MedewerkerState>.Instance, medewerker, CancellationToken.None);

    [Test]
    public async Task CreatesAdviseurWithoutPasswordAndInvitesWithHashedToken()
    {
        using var h = new IdentityHarness();
        var producer = new RecordingProducer();

        await Provision(h, producer, Jane);

        var key = UserKey.Create(UserDomain.Adviseur, "jane@example.com");
        await Assert.That(producer.Produced.Count).IsEqualTo(2);
        await Assert.That(producer.Produced.All(x => x.Topic == "user-events" && Equals(x.Key, key))).IsTrue();

        var created = (UserCreated)producer.Produced[0].Value!;
        await Assert.That(created.SubjectId).IsEqualTo(Jane.Id);
        await Assert.That(created.Name).IsEqualTo("Jane Jansen");
        await Assert.That(created.PasswordHash).IsNull();

        var invited = (UserInvited)producer.Produced[1].Value!;
        await Assert.That(invited.ExpiresAt).IsEqualTo(h.Time.GetUtcNow().AddHours(48));

        var stored = await h.Db.PasswordTokens.SingleAsync();
        await Assert.That(stored.TokenHash).IsEqualTo(PasswordTokenService.Hash(invited.Token));
        await Assert.That(stored.TokenHash).IsNotEqualTo(invited.Token);
        await Assert.That(stored.UserId).IsEqualTo(key);
    }

    [Test]
    public async Task DuplicateMedewerkerMessageDoesNotInviteTwice()
    {
        using var h = new IdentityHarness();
        var producer = new RecordingProducer();

        await Provision(h, producer, Jane);
        await Provision(h, producer, Jane);

        await Assert.That(producer.Produced.Count).IsEqualTo(2);
        await Assert.That(await h.Db.PasswordTokens.CountAsync()).IsEqualTo(1);
    }

    [Test]
    public async Task ExistingUserIsLeftAlone()
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync(UserDomain.Adviseur, "jane@example.com");
        var producer = new RecordingProducer();

        await Provision(h, producer, Jane);

        await Assert.That(producer.Produced).IsEmpty();
    }

    [Test]
    public async Task KlantWithSameEmailDoesNotBlockAdviseur()
    {
        using var h = new IdentityHarness();
        await h.AddUserAsync(UserDomain.Klant, "jane@example.com");
        var producer = new RecordingProducer();

        await Provision(h, producer, Jane);

        await Assert.That(producer.Produced.Count).IsEqualTo(2);
    }

    [Test]
    public async Task MedewerkerWithInvalidEmailIsSkipped()
    {
        using var h = new IdentityHarness();
        var producer = new RecordingProducer();

        await Provision(h, producer, Jane with { Email = "geen-email" });

        await Assert.That(producer.Produced).IsEmpty();
        await Assert.That(await h.Db.PasswordTokens.CountAsync()).IsEqualTo(0);
    }
}

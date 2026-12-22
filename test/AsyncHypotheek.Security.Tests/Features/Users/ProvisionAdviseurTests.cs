using System.Text;
using Confluent.Kafka;
using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MinimalKafka;

namespace AsyncHypotheek.Security.Tests.Features.Users;

public class ProvisionAdviseurTests
{
    private static readonly MedewerkerState Jane = new(Guid.NewGuid(), "Jane", "Jansen", "Jane@Example.com");

    private static Task Provision(IdentityHarness h, RecordingProducer producer, MedewerkerState medewerker,
        Headers? headers = null)
        => ProvisionAdviseur.HandleAsync(
            producer, h.Db, new PasswordTokenService(h.Db, h.Time, Microsoft.Extensions.Options.Options.Create(h.Options)),
            NullLogger<MedewerkerState>.Instance, medewerker, Context(producer, headers), CancellationToken.None);

    private static KafkaContext Context(RecordingProducer producer, Headers? headers)
        => new(
            new ConsumeResult<byte[], byte[]>
            {
                Topic = ProvisionAdviseur.Topic,
                Message = new Message<byte[], byte[]> { Headers = headers ?? new Headers() },
            },
            producer,
            new ServiceCollection().BuildServiceProvider(),
            CancellationToken.None);

    [Test]
    public async Task ProvisioningPropagatesCorrelationButNotTheSourceEventType()
    {
        using var h = new IdentityHarness();
        var producer = new RecordingProducer();
        var correlation = Guid.NewGuid().ToString();
        var headers = new Headers
        {
            { "x-correlation-id", Encoding.UTF8.GetBytes(correlation) },
            { "x-event-type", Encoding.UTF8.GetBytes("Medewerker") }
        };

        await Provision(h, producer, Jane, headers);

        await Assert.That(producer.ProducedHeaders.Count).IsEqualTo(2);
        foreach (var produced in producer.ProducedHeaders)
        {
            await Assert.That(produced?.Get("x-correlation-id")).IsEqualTo(correlation);
            await Assert.That(produced?.Get("x-event-type")).IsNull();
        }
    }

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

using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Tests.Support;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using MinimalKafka;

namespace AsyncHypotheek.Security.Tests.Features.Users;

public class UserRollenPublicationTests
{
    private static User Jane(Rol[] rollen, bool gedeactiveerd = false, string name = "Jane van Dam") => new()
    {
        UserId = UserKey.Create("Jane@Example.com"),
        SubjectId = Guid.NewGuid(),
        Name = name,
        PasswordHash = "secret-hash",
        Rollen = rollen,
        Gedeactiveerd = gedeactiveerd,
    };

    private static Task Publish(RecordingProducer producer, User user)
        => PublishUserRollen.HandleAsync(producer, user,
            new KafkaContext(
                new ConsumeResult<byte[], byte[]>
                {
                    Topic = "users",
                    Message = new Message<byte[], byte[]> { Headers = new Headers() },
                },
                producer, new ServiceCollection().BuildServiceProvider(), CancellationToken.None),
            CancellationToken.None);

    [Test]
    public async Task SnapshotCarriesAllRolesKeyedOnSubjectIdWithoutCredentials()
    {
        var producer = new RecordingProducer();
        var user = Jane([Rol.Klant, Rol.Adviseur]);

        await Publish(producer, user);

        var produced = producer.Produced.Single();
        await Assert.That(produced.Topic).IsEqualTo("user-rollen");
        await Assert.That(produced.Key).IsEqualTo(user.SubjectId);
        var snapshot = (UserRollen)produced.Value!;
        await Assert.That(snapshot.UserId).IsEqualTo(user.SubjectId);
        await Assert.That(snapshot.Rollen).IsEquivalentTo(new[] { "Klant", "Adviseur" });
        await Assert.That(snapshot.Email).IsEqualTo("jane@example.com");
        await Assert.That(snapshot.Voornaam).IsEqualTo("Jane");
        await Assert.That(snapshot.Achternaam).IsEqualTo("van Dam");
    }

    [Test]
    public async Task DeactivatedUserIsPublishedWithEmptyRoles()
    {
        var producer = new RecordingProducer();

        await Publish(producer, Jane([Rol.Adviseur], gedeactiveerd: true));

        await Assert.That(((UserRollen)producer.Produced.Single().Value!).Rollen).IsEmpty();
    }

    [Test]
    public async Task ReactivationRestoresTheRoles()
    {
        var producer = new RecordingProducer();
        var user = Jane([Rol.Adviseur], gedeactiveerd: true);

        await Publish(producer, user);
        await Publish(producer, user with { Gedeactiveerd = false });

        await Assert.That(producer.Produced.Count).IsEqualTo(2);
        await Assert.That(((UserRollen)producer.Produced[1].Value!).Rollen).IsEquivalentTo(new[] { "Adviseur" });
    }

    [Test]
    public async Task SingleWordNameGivesEmptyAchternaam()
    {
        var snapshot = PublishUserRollen.ToSnapshot(Jane([Rol.Adviseur], name: "Hoofdbeheerder"));

        await Assert.That(snapshot.Voornaam).IsEqualTo("Hoofdbeheerder");
        await Assert.That(snapshot.Achternaam).IsEqualTo("");
    }

    [Test]
    public async Task RedeliveredStateYieldsIdenticalSnapshot()
    {
        var producer = new RecordingProducer();
        var user = Jane([Rol.Klant]);

        await Publish(producer, user);
        await Publish(producer, user);

        var eerste = (UserRollen)producer.Produced[0].Value!;
        var tweede = (UserRollen)producer.Produced[1].Value!;
        await Assert.That(tweede with { Rollen = eerste.Rollen }).IsEqualTo(eerste);
        await Assert.That(tweede.Rollen).IsEquivalentTo(eerste.Rollen!);
    }
}

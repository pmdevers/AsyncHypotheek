using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Tests.Support;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MinimalKafka;

namespace AsyncHypotheek.Security.Tests.Features.Users;

public class InviteHypotheekgeverTests
{
    private static Task Invite(IdentityHarness h, RecordingProducer producer, HypotheekgeverUitnodiging uitnodiging)
        => InviteHypotheekgever.HandleAsync(
            producer, h.Db, new PasswordTokenService(h.Db, h.Time, Microsoft.Extensions.Options.Options.Create(h.Options)),
            NullLogger<HypotheekgeverUitnodiging>.Instance, uitnodiging,
            new KafkaContext(
                new ConsumeResult<byte[], byte[]>
                {
                    Topic = GebruikerTopics.HypotheekgeverUitnodigingen,
                    Message = new Message<byte[], byte[]> { Headers = new Headers() },
                },
                producer, new ServiceCollection().BuildServiceProvider(), CancellationToken.None),
            CancellationToken.None);

    private static HypotheekgeverUitnodiging Request(User adviseur, string email = "klant@example.com", Guid? id = null)
        => new(id ?? Guid.NewGuid(), email, "Kees", "Klant", adviseur.SubjectId);

    [Test]
    public async Task NewEmailCreatesKlantOnlyInvitesAndLinks()
    {
        using var h = new IdentityHarness();
        var adviseur = await h.AddUserAsync(Rol.Adviseur, "adv@example.com");
        var producer = new RecordingProducer();
        var request = Request(adviseur);

        await Invite(h, producer, request);

        var created = (UserCreated)producer.Produced[0].Value!;
        await Assert.That(created.Roles).IsEquivalentTo(new[] { Rol.Klant });
        await Assert.That(created.PasswordHash).IsNull();
        await Assert.That(created.Name).IsEqualTo("Kees Klant");
        await Assert.That(producer.Produced[1].Value is UserInvited).IsTrue();
        var link = producer.Produced.Single(x => x.Topic == GebruikerTopics.HypotheekgeverKoppelingen);
        await Assert.That(link.Key).IsEqualTo(request.HypotheekgeverId);
        await Assert.That(((HypotheekgeverKlantGekoppeld)link.Value!).KlantSubjectId).IsEqualTo(created.SubjectId);
        await Assert.That(await h.Db.PasswordTokens.CountAsync()).IsEqualTo(1);
    }

    [Test]
    public async Task RedeliveryDoesNotCreateASecondUserOrToken()
    {
        using var h = new IdentityHarness();
        var adviseur = await h.AddUserAsync(Rol.Adviseur, "adv@example.com");
        var producer = new RecordingProducer();
        var request = Request(adviseur);

        await Invite(h, producer, request);
        await Invite(h, producer, request);

        await Assert.That(producer.Produced.Count(x => x.Value is UserCreated)).IsEqualTo(1);
        await Assert.That(await h.Db.PasswordTokens.CountAsync()).IsEqualTo(1);
        var links = producer.Produced.Where(x => x.Topic == GebruikerTopics.HypotheekgeverKoppelingen).Select(x => x.Value).ToList();
        await Assert.That(links.Count).IsEqualTo(2);
        await Assert.That(links[0]).IsEqualTo(links[1]);
    }

    [Test]
    public async Task ExistingEmailGetsKlantRoleAddedAndKeepsOtherRoles()
    {
        using var h = new IdentityHarness();
        var adviseur = await h.AddUserAsync(Rol.Adviseur, "adv@example.com");
        var bestaand = await h.AddUserAsync("klant@example.com", Rol.Acceptant);
        var producer = new RecordingProducer();

        await Invite(h, producer, Request(adviseur));

        await Assert.That(producer.Produced.Any(x => x.Value is UserCreated)).IsFalse();
        var toegewezen = (UserRolToegewezen)producer.Produced.Single(x => x.Value is UserRolToegewezen).Value!;
        await Assert.That(toegewezen.Rol).IsEqualTo(Rol.Klant);
        var changed = (RolesChanged)producer.Produced.Single(x => x.Value is RolesChanged).Value!;
        await Assert.That(changed.Rollen).IsEquivalentTo(new[] { Rol.Klant, Rol.Acceptant });
        var link = (HypotheekgeverKlantGekoppeld)producer.Produced.Single(x => x.Topic == GebruikerTopics.HypotheekgeverKoppelingen).Value!;
        await Assert.That(link.KlantSubjectId).IsEqualTo(bestaand.SubjectId);
        await Assert.That(producer.Produced.Any(x => x.Value is UserInvited)).IsFalse();
    }

    [Test]
    public async Task ExistingKlantOnlyGetsTheLinkEvent()
    {
        using var h = new IdentityHarness();
        var adviseur = await h.AddUserAsync(Rol.Adviseur, "adv@example.com");
        var bestaand = await h.AddUserAsync("klant@example.com", Rol.Klant);
        var producer = new RecordingProducer();

        await Invite(h, producer, Request(adviseur));

        await Assert.That(producer.Produced.Count).IsEqualTo(1);
        await Assert.That(producer.Produced[0].Topic).IsEqualTo(GebruikerTopics.HypotheekgeverKoppelingen);
        await Assert.That(((HypotheekgeverKlantGekoppeld)producer.Produced[0].Value!).KlantSubjectId).IsEqualTo(bestaand.SubjectId);
    }

    [Test]
    public async Task RequesterThatIsNotAnActiveAdviseurIsRejected()
    {
        using var h = new IdentityHarness();
        var klant = await h.AddUserAsync(Rol.Klant, "anders@example.com");
        var gedeactiveerd = await h.AddUserAsync("weg@example.com", Rol.Adviseur);
        gedeactiveerd.Gedeactiveerd = true;
        await h.Db.SaveChangesAsync();
        var producer = new RecordingProducer();

        await Invite(h, producer, Request(klant));
        await Invite(h, producer, Request(gedeactiveerd));
        await Invite(h, producer, new HypotheekgeverUitnodiging(Guid.NewGuid(), "klant@example.com", "K", "K", Guid.NewGuid()));

        await Assert.That(producer.Produced).IsEmpty();
    }

    [Test]
    public async Task InvalidRequestsAreSkipped()
    {
        using var h = new IdentityHarness();
        var adviseur = await h.AddUserAsync(Rol.Adviseur, "adv@example.com");
        var producer = new RecordingProducer();

        await Invite(h, producer, Request(adviseur, email: "geen-email"));
        await Invite(h, producer, Request(adviseur) with { Voornaam = " " });
        await Invite(h, producer, Request(adviseur, id: Guid.Empty));

        await Assert.That(producer.Produced).IsEmpty();
    }

    [Test]
    public async Task SystemUserCannotBeInvited()
    {
        using var h = new IdentityHarness();
        var adviseur = await h.AddUserAsync(Rol.Adviseur, "adv@example.com");
        var systeem = await h.AddUserAsync("klant@example.com", Rol.Beheerder);
        systeem.IsSystem = true;
        await h.Db.SaveChangesAsync();
        var producer = new RecordingProducer();

        await Invite(h, producer, Request(adviseur));

        await Assert.That(producer.Produced).IsEmpty();
    }
}

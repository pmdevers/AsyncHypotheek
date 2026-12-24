using AsyncHypotheek.Acceptant.Domain;
using AsyncHypotheek.Acceptant.Features.Profielen;
using AsyncHypotheek.Acceptant.Tests.Support;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using Microsoft.Extensions.Logging.Abstractions;

namespace AsyncHypotheek.Acceptant.Tests;

public class AcceptantProfielConsumerTests
{
    private static readonly DateTimeOffset Nu = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    private static UserRollen Snapshot(Guid id, params string[] rollen)
        => new(id, rollen, "kees@example.com", "Kees", "Acceptant");

    private static Task Verwerk(InMemoryUnitOfWork uow, Guid? key, UserRollen? bericht, bool tombstone = false, DateTimeOffset? nu = null)
        => AcceptantProfielConsumer.VerwerkAsync(uow.NewScope(), NullLogger.Instance, key, bericht, tombstone, nu ?? Nu, CancellationToken.None);

    private static Task<AcceptantProfiel?> Profiel(InMemoryUnitOfWork uow, Guid id)
        => uow.NewScope().GetRepository<AcceptantProfiel, AcceptantId>().TryFindAsync(AcceptantId.From(id));

    [Test]
    public async Task AcceptantRoleCreatesAnActiveProfile()
    {
        var uow = new InMemoryUnitOfWork();
        var id = Guid.NewGuid();

        await Verwerk(uow, id, Snapshot(id, "Acceptant", "Adviseur"));

        var profiel = await Profiel(uow, id);
        await Assert.That(profiel!.Actief).IsTrue();
        await Assert.That(profiel.Email).IsEqualTo("kees@example.com");
        await Assert.That(profiel.Voornaam).IsEqualTo("Kees");
        await Assert.That(profiel.Achternaam).IsEqualTo("Acceptant");
        await Assert.That(profiel.Bijgewerkt).IsEqualTo(Nu);
    }

    [Test]
    public async Task EmptyRolesDeactivateAndReactivateRestores()
    {
        var uow = new InMemoryUnitOfWork();
        var id = Guid.NewGuid();
        await Verwerk(uow, id, Snapshot(id, "Acceptant"));

        await Verwerk(uow, id, Snapshot(id));
        await Assert.That((await Profiel(uow, id))!.Actief).IsFalse();

        await Verwerk(uow, id, Snapshot(id, "Acceptant"));
        await Assert.That((await Profiel(uow, id))!.Actief).IsTrue();
    }

    [Test]
    public async Task SnapshotWithoutAcceptantRoleDeactivatesButNeverCreates()
    {
        var uow = new InMemoryUnitOfWork();
        var bekend = Guid.NewGuid();
        var onbekend = Guid.NewGuid();
        await Verwerk(uow, bekend, Snapshot(bekend, "Acceptant"));

        await Verwerk(uow, bekend, Snapshot(bekend, "Adviseur"));
        await Verwerk(uow, onbekend, Snapshot(onbekend, "Adviseur"));

        await Assert.That((await Profiel(uow, bekend))!.Actief).IsFalse();
        await Assert.That(await Profiel(uow, onbekend)).IsNull();
    }

    [Test]
    public async Task LastSnapshotWinsAndSharedCopiesFollow()
    {
        var uow = new InMemoryUnitOfWork();
        var id = Guid.NewGuid();
        await Verwerk(uow, id, Snapshot(id, "Acceptant"));

        await Verwerk(uow, id, new UserRollen(id, ["Acceptant"], "nieuw@example.com", "Kees", "Jansen"), nu: Nu.AddHours(1));

        var profiel = await Profiel(uow, id);
        await Assert.That(profiel!.Email).IsEqualTo("nieuw@example.com");
        await Assert.That(profiel.Achternaam).IsEqualTo("Jansen");
        await Assert.That(profiel.Bijgewerkt).IsEqualTo(Nu.AddHours(1));
    }

    [Test]
    public async Task DuplicateDeliveryGivesTheSameProfile()
    {
        var uow = new InMemoryUnitOfWork();
        var id = Guid.NewGuid();

        await Verwerk(uow, id, Snapshot(id, "Acceptant"));
        await Verwerk(uow, id, Snapshot(id, "Acceptant"));

        var profiel = await Profiel(uow, id);
        await Assert.That(profiel!.Actief).IsTrue();
        await Assert.That(profiel.Email).IsEqualTo("kees@example.com");
    }

    [Test]
    public async Task UnknownRolesAreIgnored()
    {
        var uow = new InMemoryUnitOfWork();
        var id = Guid.NewGuid();

        await Verwerk(uow, id, Snapshot(id, "Toekomstrol", "Acceptant"));

        await Assert.That((await Profiel(uow, id))!.Actief).IsTrue();
    }

    [Test]
    [Arguments("geen-guid-key")]
    [Arguments("key-mismatch")]
    [Arguments("missing-rollen")]
    [Arguments("missing-email")]
    [Arguments("missing-voornaam")]
    [Arguments("empty-userid")]
    public async Task InvalidSnapshotIsSkippedAndKeepsTheExistingProfile(string geval)
    {
        var uow = new InMemoryUnitOfWork();
        var id = Guid.NewGuid();
        await Verwerk(uow, id, Snapshot(id, "Acceptant"));

        var (key, bericht) = geval switch
        {
            "geen-guid-key" => ((Guid?)null, Snapshot(id)),
            "key-mismatch" => (Guid.NewGuid(), Snapshot(id)),
            "missing-rollen" => (id, Snapshot(id) with { Rollen = null }),
            "missing-email" => (id, Snapshot(id) with { Email = " " }),
            "missing-voornaam" => (id, Snapshot(id) with { Voornaam = null }),
            _ => (Guid.Empty, Snapshot(Guid.Empty)),
        };
        await Verwerk(uow, key, bericht);

        await Assert.That((await Profiel(uow, id))!.Actief).IsTrue();
    }

    [Test]
    public async Task UnreadableValueIsSkipped()
    {
        var uow = new InMemoryUnitOfWork();
        var id = Guid.NewGuid();

        await Verwerk(uow, id, null);

        await Assert.That(await Profiel(uow, id)).IsNull();
    }

    [Test]
    public async Task TombstoneDeactivatesKnownProfileAndNeverCreates()
    {
        var uow = new InMemoryUnitOfWork();
        var bekend = Guid.NewGuid();
        await Verwerk(uow, bekend, Snapshot(bekend, "Acceptant"));

        await Verwerk(uow, bekend, null, tombstone: true);
        await Verwerk(uow, Guid.NewGuid(), null, tombstone: true);

        await Assert.That((await Profiel(uow, bekend))!.Actief).IsFalse();
    }

    [Test]
    public async Task MessageValueReaderToleratesGarbage()
    {
        await Assert.That(UserRollenBericht.LeesWaarde("niet json"u8.ToArray())).IsNull();
        await Assert.That(UserRollenBericht.LeesSleutel("\"3f2504e0-4f89-11d3-9a0c-0305e82c3301\""u8.ToArray())).IsNotNull();
        await Assert.That(UserRollenBericht.LeesSleutel("x"u8.ToArray())).IsNull();
    }
}

using AsyncHypotheek.Adviseur.Features.Profielen;
using AsyncHypotheek.Adviseur.Tests.Support;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Adviseur.Tests.Features.Profielen;

public class AdviseurProfielenTests
{
    private static Task<AdviseurProfiel?> Profiel(DossierHarness h, Guid id) => h.Profielen.VindAsync(id, default);

    [Test]
    public async Task SnapshotWithAdviseurRoleCreatesActiveProfile()
    {
        using var h = new DossierHarness();
        var id = Guid.NewGuid();

        await h.Snapshot(id, [GebruikerRollen.Adviseur, "Klant"], "Piet", "Pieters");

        var profiel = (await Profiel(h, id))!;
        await Assert.That(profiel.Actief).IsTrue();
        await Assert.That(profiel.Naam).IsEqualTo("Piet Pieters");
        await Assert.That(profiel.Email).IsEqualTo("piet@example.test");
    }

    [Test]
    public async Task SnapshotWithoutAdviseurRoleDeactivatesAndNeverCreates()
    {
        using var h = new DossierHarness();
        var onbekend = Guid.NewGuid();
        var bekend = Guid.NewGuid();
        await h.ActiefeAdviseur(bekend);

        await h.Snapshot(onbekend, ["Klant"]);
        await h.Snapshot(bekend, []);

        await Assert.That(await Profiel(h, onbekend)).IsNull();
        await Assert.That((await Profiel(h, bekend))!.Actief).IsFalse();
    }

    [Test]
    public async Task ReactivationAndLastSnapshotWins()
    {
        using var h = new DossierHarness();
        var id = Guid.NewGuid();
        await h.Snapshot(id, [GebruikerRollen.Adviseur], "Piet", "Pieters");
        await h.Snapshot(id, [], "Piet", "Pieters");
        await h.Snapshot(id, [GebruikerRollen.Adviseur], "Pieter", "Pieters");
        await h.Snapshot(id, [GebruikerRollen.Adviseur], "Pieter", "Pieters"); // duplicate delivery

        var profiel = (await Profiel(h, id))!;
        await Assert.That(profiel.Actief).IsTrue();
        await Assert.That(profiel.Naam).IsEqualTo("Pieter Pieters");
        await Assert.That(await h.Db.AdviseurProfielen.CountAsync()).IsEqualTo(1);
    }

    [Test]
    public async Task UnknownRolesAreIgnored()
    {
        using var h = new DossierHarness();
        var id = Guid.NewGuid();

        await h.Snapshot(id, ["Onbekend", GebruikerRollen.Adviseur]);

        await Assert.That((await Profiel(h, id))!.Actief).IsTrue();
    }

    [Test]
    public async Task InvalidSnapshotsAreSkippedWithoutThrowing()
    {
        using var h = new DossierHarness();
        var id = Guid.NewGuid();

        await h.Profielen.VerwerkAsync(null, new UserRollen(id, [GebruikerRollen.Adviseur], "a@b.nl", "A", "B"), false, default); // no key
        await h.Profielen.VerwerkAsync(Guid.NewGuid(), new UserRollen(id, [GebruikerRollen.Adviseur], "a@b.nl", "A", "B"), false, default); // key != UserId
        await h.Profielen.VerwerkAsync(id, new UserRollen(id, null, "a@b.nl", "A", "B"), false, default); // roles missing
        await h.Profielen.VerwerkAsync(id, new UserRollen(id, [GebruikerRollen.Adviseur], "", "A", "B"), false, default); // email missing
        await h.Profielen.VerwerkAsync(id, null, false, default); // unreadable value

        await Assert.That(await h.Db.AdviseurProfielen.CountAsync()).IsEqualTo(0);
    }

    [Test]
    public async Task TombstoneDeactivatesExistingProfile()
    {
        using var h = new DossierHarness();
        var id = Guid.NewGuid();
        await h.ActiefeAdviseur(id);

        await h.Profielen.VerwerkAsync(id, null, tombstone: true, default);

        await Assert.That((await Profiel(h, id))!.Actief).IsFalse();
    }

    [Test]
    public async Task DeactivationFlagsRegiseurInactiefOnDossiersAndBumpsVersion()
    {
        using var h = new DossierHarness();
        var dossier = Guid.NewGuid();
        await h.ActiefeAdviseur(h.Me, "Piet", "Pieters");
        await h.Dossier("2026-1-000001", id: dossier);
        var voor = (await h.Queries.FindAsync(dossier, default))!;
        await Assert.That(voor.RegiseurInactief).IsFalse();

        await h.Snapshot(h.Me, []);

        var na = (await h.Queries.FindAsync(dossier, default))!;
        await Assert.That(na.RegiseurInactief).IsTrue();
        await Assert.That(na.Versie).IsGreaterThan(voor.Versie);

        await h.ActiefeAdviseur(h.Me, "Piet", "Pieters");
        await Assert.That((await h.Queries.FindAsync(dossier, default))!.RegiseurInactief).IsFalse();
    }

    [Test]
    public async Task UnknownProfileIsNotFlaggedInactive()
    {
        using var h = new DossierHarness();
        var dossier = Guid.NewGuid();
        await h.Dossier("2026-1-000001", id: dossier);

        await Assert.That((await h.Queries.FindAsync(dossier, default))!.RegiseurInactief).IsFalse();
    }

    [Test]
    public async Task PickerListsOnlyActiveAdviseurs()
    {
        using var h = new DossierHarness();
        await h.ActiefeAdviseur(Guid.NewGuid(), "Piet", "Pieters");
        var weg = Guid.NewGuid();
        await h.ActiefeAdviseur(weg, "Klaas", "Weg");
        await h.Snapshot(weg, []);

        var lijst = await h.Profielen.ZoekAsync(null, default);

        await Assert.That(lijst.Single().Naam).IsEqualTo("Piet Pieters");
    }
}

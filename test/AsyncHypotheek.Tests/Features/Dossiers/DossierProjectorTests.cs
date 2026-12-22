using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Features.Dossiers;

namespace AsyncHypotheek.Tests.Features.Dossiers;

public class DossierProjectorTests
{
    [Test]
    public async Task DossierCreatedKopieertDossiernummerEnAangemaaktOp()
    {
        var aangemaaktOp = new DateTimeOffset(2026, 3, 5, 10, 0, 0, TimeSpan.Zero);
        var regiseur = MedewerkerId.New();

        var result = new DossierProjector().Apply(DossierId.New(), null,
            new DossierCreated(regiseur, "2026-000042", aangemaaktOp));

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.State!.Dossiernummer).IsEqualTo("2026-000042");
        await Assert.That(result.State.AangemaaktOp).IsEqualTo(aangemaaktOp);
        await Assert.That(result.State.RegiseurId).IsEqualTo(regiseur);
    }

    [Test]
    public async Task DossierCreatedZetHypotheekgeverId()
    {
        var gever = HypotheekgeverId.New();

        var result = new DossierProjector().Apply(DossierId.New(), null,
            new DossierCreated(MedewerkerId.New(), "2026-000042", DateTimeOffset.UtcNow, gever));

        await Assert.That(result.State!.HypotheekgeverId).IsEqualTo(gever);
    }

    [Test]
    public async Task ReplayGeeftDezelfdeWaarden()
    {
        var id = DossierId.New();
        var message = new DossierCreated(MedewerkerId.New(), "2026-000042", new DateTimeOffset(2026, 3, 5, 10, 0, 0, TimeSpan.Zero));
        var projector = new DossierProjector();

        var eerste = projector.Apply(id, null, message).State!;
        var tweede = projector.Apply(id, null, message).State!;

        await Assert.That(tweede.Dossiernummer).IsEqualTo(eerste.Dossiernummer);
        await Assert.That(tweede.AangemaaktOp).IsEqualTo(eerste.AangemaaktOp);
    }
}

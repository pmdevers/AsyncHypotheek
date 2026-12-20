using AsyncHypotheek.FinancieringsOpzet.Domain;
using AsyncHypotheek.FinancieringsOpzet.Features.Leningdelen;

namespace AsyncHypotheek.FinancieringsOpzet.Tests;

public class LeningdeelProjectorTests
{
    [Test]
    public async Task ValidEventProducesState()
    {
        var id = LeningdeelId.New();
        var financieringId = FinancieringId.New();
        var date = new DateOnly(2026, 1, 1);
        var result = LeningdeelProjector.Apply(id, null, new LeningdeelCreated(id, financieringId, date, 120, 60));

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.State!.FinancieringId).IsEqualTo(financieringId);
        await Assert.That(result.State.Startdatum).IsEqualTo(date);
        await Assert.That(result.State.Looptijd).IsEqualTo(120);
        await Assert.That(result.State.Rentevasteperiode).IsEqualTo(60);
    }

    [Test]
    public async Task EventWithWrongKeyIsRejected()
    {
        var result = LeningdeelProjector.Apply(LeningdeelId.New(), null,
            new LeningdeelCreated(LeningdeelId.New(), FinancieringId.New(), new DateOnly(2026, 1, 1), 120, 60));
        await Assert.That(result.Success).IsFalse();
    }

    [Test]
    public async Task CreatingExistingLeningdeelIsRejected()
    {
        var id = LeningdeelId.New();
        var message = new LeningdeelCreated(id, FinancieringId.New(), new DateOnly(2026, 1, 1), 120, 60);
        var first = LeningdeelProjector.Apply(id, null, message);
        var duplicate = LeningdeelProjector.Apply(id, first.State, message);
        await Assert.That(duplicate.Success).IsFalse();
    }
}

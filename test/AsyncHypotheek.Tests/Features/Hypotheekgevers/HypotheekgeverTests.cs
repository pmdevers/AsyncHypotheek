using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Features.Hypotheekgevers;
using AsyncHypotheek.Tests.Support;

namespace AsyncHypotheek.Tests.Features.Hypotheekgevers;

public class HypotheekgeverTests
{
    [Test]
    public async Task ProjectorKopieertNamenNaarState()
    {
        var id = HypotheekgeverId.New();

        var result = HypotheekgeverProjector.Apply(id, null, new HypotheekgeverCreated(id, "Jan", "Jansen"));

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.State!.Voornaam).IsEqualTo("Jan");
        await Assert.That(result.State.Achternaam).IsEqualTo("Jansen");
    }

    [Test]
    public async Task OudEventZonderNamenBlijftGeldig()
    {
        var id = HypotheekgeverId.New();

        var result = HypotheekgeverProjector.Apply(id, null, new HypotheekgeverCreated(id));

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.State!.Voornaam).IsNull();
    }

    [Test]
    public async Task CreateProduceertEventMetNamen()
    {
        var producer = new RecordingProducer();

        await CreateHypotheekgever.HandleAsync(producer, new CreateHypotheekgever.Request(" Jan ", "Jansen"), CancellationToken.None);

        var created = (HypotheekgeverCreated)producer.Produced[0].Value!;
        await Assert.That(producer.Produced[0].Topic).IsEqualTo(HypotheekgeverProjector.EventsTopic);
        await Assert.That(created.Voornaam).IsEqualTo("Jan");
        await Assert.That(created.Achternaam).IsEqualTo("Jansen");
    }
}

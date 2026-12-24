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

    [Test]
    public async Task KlantGekoppeldZetKlantSubjectId()
    {
        var id = HypotheekgeverId.New();
        var klant = Guid.NewGuid();
        var gever = HypotheekgeverProjector.Apply(id, null, new HypotheekgeverCreated(id, "Jan", "Jansen")).State!;

        var result = HypotheekgeverProjector.Apply(id, gever, new KlantGekoppeld(id, klant));

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.State!.KlantSubjectId).IsEqualTo(klant);
    }

    [Test]
    public async Task KlantGekoppeldIsIdempotentVoorDezelfdeKlant()
    {
        var id = HypotheekgeverId.New();
        var klant = Guid.NewGuid();
        var gever = HypotheekgeverProjector.Apply(id, null, new HypotheekgeverCreated(id, "Jan", "Jansen")).State!;
        gever = HypotheekgeverProjector.Apply(id, gever, new KlantGekoppeld(id, klant)).State!;

        var dubbel = HypotheekgeverProjector.Apply(id, gever, new KlantGekoppeld(id, klant));

        await Assert.That(dubbel.Success).IsTrue();
        await Assert.That(dubbel.State!.KlantSubjectId).IsEqualTo(klant);
    }

    [Test]
    public async Task KlantGekoppeldWijstAnderBestaandeKoppelingAf()
    {
        var id = HypotheekgeverId.New();
        var gever = HypotheekgeverProjector.Apply(id, null, new HypotheekgeverCreated(id, "Jan", "Jansen")).State!;
        var eerste = Guid.NewGuid();
        gever = HypotheekgeverProjector.Apply(id, gever, new KlantGekoppeld(id, eerste)).State!;

        var result = HypotheekgeverProjector.Apply(id, gever, new KlantGekoppeld(id, Guid.NewGuid()));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(gever.KlantSubjectId).IsEqualTo(eerste);
    }

    [Test]
    public async Task KlantGekoppeldWijstOntbrekendeHypotheekgeverEnLegeIdAf()
    {
        var id = HypotheekgeverId.New();
        var gever = HypotheekgeverProjector.Apply(id, null, new HypotheekgeverCreated(id, "Jan", "Jansen")).State!;

        var ontbreekt = HypotheekgeverProjector.Apply(id, null, new KlantGekoppeld(id, Guid.NewGuid()));
        var leeg = HypotheekgeverProjector.Apply(id, gever, new KlantGekoppeld(id, Guid.Empty));

        await Assert.That(ontbreekt.Success).IsFalse();
        await Assert.That(leeg.Success).IsFalse();
    }
}

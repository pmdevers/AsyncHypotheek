using System.Text.Json;
using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Features.Dossiers;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using MinimalKafka;
using MinimalKafka.Serialization;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Tests.Features.Dossiers;

public class DossierProjectorTests
{
    private static readonly DateTimeOffset AangemaaktOp = new(2026, 3, 5, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task DossierCreatedLeidtDossiernummerAfUitPartitieEnOffset()
    {
        var regiseur = MedewerkerId.New();

        var result = await ApplyCreatedAsync(DossierId.New(), null,
            new DossierCreated(regiseur, AangemaaktOp), partition: 2, offset: 416);

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.State!.Dossiernummer.Value).IsEqualTo("2026-3-000417");
        await Assert.That(result.State.AangemaaktOp).IsEqualTo(AangemaaktOp);
        await Assert.That(result.State.RegiseurId).IsEqualTo(regiseur);
    }

    [Test]
    public async Task JaarKomtUitAangemaaktOpInAmsterdam()
    {
        var result = await ApplyCreatedAsync(DossierId.New(), null,
            new DossierCreated(MedewerkerId.New(), new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.Zero)), 0, 0);

        await Assert.That(result.State!.Dossiernummer.Value).IsEqualTo("2027-1-000001");
    }

    [Test]
    public async Task DossierCreatedZetHypotheekgeverId()
    {
        var gever = HypotheekgeverId.New();

        var result = await ApplyCreatedAsync(DossierId.New(), null,
            new DossierCreated(MedewerkerId.New(), AangemaaktOp, gever), 0, 0);

        await Assert.That(result.State!.HypotheekgeverId).IsEqualTo(gever);
    }

    [Test]
    public async Task ReplayGeeftDezelfdeWaarden()
    {
        var id = DossierId.New();
        var message = new DossierCreated(MedewerkerId.New(), AangemaaktOp);
        var eerste = (await ApplyCreatedAsync(id, null, message, 3, 99)).State!;
        var tweede = (await ApplyCreatedAsync(id, null, message, 3, 99)).State!;

        await Assert.That(tweede.Dossiernummer).IsEqualTo(eerste.Dossiernummer);
        await Assert.That(tweede.AangemaaktOp).IsEqualTo(eerste.AangemaaktOp);
    }

    [Test]
    public async Task ZelfdeOffsetOpTweePartitiesGeeftVerschillendeNummers()
    {
        var message = new DossierCreated(MedewerkerId.New(), AangemaaktOp);
        var a = (await ApplyCreatedAsync(DossierId.New(), null, message, 0, 7)).State!;
        var b = (await ApplyCreatedAsync(DossierId.New(), null, message, 1, 7)).State!;

        await Assert.That(a.Dossiernummer.Value).IsEqualTo("2026-1-000008");
        await Assert.That(b.Dossiernummer.Value).IsEqualTo("2026-2-000008");
    }

    [Test]
    public async Task DossierCreatedOpBestaandDossierFaalt()
    {
        var bestaand = (await ApplyCreatedAsync(DossierId.New(), null,
            new DossierCreated(MedewerkerId.New(), AangemaaktOp), 0, 0)).State!;

        var result = await ApplyCreatedAsync(bestaand.Id, bestaand, new DossierCreated(MedewerkerId.New(), AangemaaktOp), 0, 1);

        await Assert.That(result.Success).IsFalse();
    }

    [Test]
    [Arguments("2026-3-000417")]
    [Arguments("2026-000123")]
    [Arguments("")]
    public async Task BestaandeDossierstandBehoudtDossiernummerAlsJsonString(string nummer)
    {
        var json = $$"""{"Dossiernummer":"{{nummer}}","AangemaaktOp":"2026-03-05T10:00:00Z"}""";
        var dossier = JsonSerializer.Deserialize<Dossier>(json)!;

        await Assert.That(dossier.Dossiernummer.Value).IsEqualTo(nummer);
        await Assert.That(JsonSerializer.SerializeToElement(dossier).GetProperty("Dossiernummer").GetString()).IsEqualTo(nummer);
    }

    private static async Task<ApplyResults<Dossier>> ApplyCreatedAsync(
        DossierId key, Dossier? current, DossierCreated message, int partition, long offset)
    {
        var json = new JsonSerializerOptions { Converters = { new ValueObjectJsonConverter() } };
        var registrations = new ServiceCollection();
        registrations.AddMinimalKafka(config => config.WithJsonSerializer(
            configureSerializer: options => options.Converters.Add(new ValueObjectJsonConverter())));
        await using var services = registrations.BuildServiceProvider();
        var context = new KafkaContext(new ConsumeResult<byte[], byte[]>
        {
            Topic = DossierProjector.EventsTopic,
            Partition = new Partition(partition),
            Offset = new Offset(offset),
            Message = new() { Headers = [], Value = JsonSerializer.SerializeToUtf8Bytes(message, json) }
        }, null!, services, CancellationToken.None);
        context.Headers.Set(AggregateHeaders.EventTypeHeaderName, nameof(DossierCreated));

        return await new DossierProjector().ApplyAsync(context, key, current, CancellationToken.None);
    }
}

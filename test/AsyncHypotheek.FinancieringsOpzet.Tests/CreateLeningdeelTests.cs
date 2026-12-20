using AsyncHypotheek.FinancieringsOpzet.Domain;
using AsyncHypotheek.FinancieringsOpzet.Features.Leningdelen;
using Confluent.Kafka;
using Microsoft.AspNetCore.Http;
using MinimalKafka;
using MinimalKafka.Producing;

namespace AsyncHypotheek.FinancieringsOpzet.Tests;

public class CreateLeningdeelTests
{
    [Test]
    [Arguments(0, 1)]
    [Arguments(12, 0)]
    [Arguments(12, 13)]
    public async Task InvalidPeriodsAreRejectedWithoutProducingAnEvent(int looptijd, int rentevast)
    {
        var request = new CreateLeningdeel.Request(FinancieringId.New(), new DateOnly(2026, 1, 1), looptijd, rentevast);
        var result = await CreateLeningdeel.HandleAsync(request, null!, CancellationToken.None);
        await Assert.That(((IStatusCodeHttpResult)result).StatusCode).IsEqualTo(400);
    }

    [Test]
    public async Task ExistingFinancieringProducesEventAndReturnsAccepted()
    {
        var producer = new RecordingProducer();
        var financieringId = FinancieringId.New();
        var request = new CreateLeningdeel.Request(financieringId, new DateOnly(2026, 1, 1), 120, 60);
        var result = await CreateLeningdeel.HandleAsync(request, producer, CancellationToken.None);

        await Assert.That(((IStatusCodeHttpResult)result).StatusCode).IsEqualTo(202);
        await Assert.That(producer.Topic).IsEqualTo(LeningdeelProjector.EventsTopic);
        await Assert.That(producer.Key).IsEqualTo((object)producer.Event!.Id);
        await Assert.That(producer.Event.FinancieringId).IsEqualTo(financieringId);
        await Assert.That(producer.Event.Looptijd).IsEqualTo(120);
        await Assert.That(producer.Event.Rentevasteperiode).IsEqualTo(60);
    }

    [Test]
    public async Task MissingRequiredFieldsAreRejected()
    {
        var request = new CreateLeningdeel.Request(FinancieringId.Empty, default, 120, 60);
        var result = await CreateLeningdeel.HandleAsync(request, null!, CancellationToken.None);
        await Assert.That(((IStatusCodeHttpResult)result).StatusCode).IsEqualTo(400);
    }

    private sealed class RecordingProducer : IKafkaProducer
    {
        public string? Topic { get; private set; }
        public LeningdeelId Key { get; private set; }
        public LeningdeelCreated? Event { get; private set; }

        public Task<DeliveryResult<byte[], byte[]>> ProduceAsync<TKey, TValue>(string topic, TKey key, TValue value,
            KafkaHeaders? headers = null, string? format = null, CancellationToken cancellationToken = default)
        {
            Topic = topic;
            Key = (LeningdeelId)(object)key!;
            Event = (LeningdeelCreated)(object)value!;
            return Task.FromResult(new DeliveryResult<byte[], byte[]>());
        }
    }
}

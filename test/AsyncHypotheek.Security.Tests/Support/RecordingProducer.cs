using Confluent.Kafka;
using MinimalKafka;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Security.Tests.Support;

public sealed class RecordingProducer : IKafkaProducer
{
    public List<(string Topic, object? Key, object? Value)> Produced { get; } = [];
    public List<KafkaHeaders?> ProducedHeaders { get; } = [];

    public Task<DeliveryResult<byte[], byte[]>> ProduceAsync<TKey, TValue>(string topic, TKey key, TValue value,
        KafkaHeaders? headers = null, string? format = null, CancellationToken cancellationToken = default)
    {
        Produced.Add((topic, key, value));
        ProducedHeaders.Add(headers);
        return Task.FromResult(new DeliveryResult<byte[], byte[]>());
    }
}

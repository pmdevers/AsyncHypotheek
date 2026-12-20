using StackExchange.Redis;

namespace AsyncHypotheek.Features.Channels;

public sealed class RedisEventTransport(IConnectionMultiplexer redis) : IEventTransport
{
    public async Task PublishAsync(string topic, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
        => await redis.GetSubscriber().PublishAsync(RedisChannel.Literal(topic), payload);

    public async Task SubscribeAsync(string topic, Action<ReadOnlyMemory<byte>> handler, CancellationToken cancellationToken)
        => await redis.GetSubscriber().SubscribeAsync(
            RedisChannel.Literal(topic),
            (_, value) => handler((byte[]?)value ?? []));
}

namespace AsyncHypotheek.Features.Channels;

/// <summary>Cross-instance broadcast transport: every subscriber of a topic receives every published payload.</summary>
public interface IEventTransport
{
    Task PublishAsync(string topic, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken);

    Task SubscribeAsync(string topic, Action<ReadOnlyMemory<byte>> handler, CancellationToken cancellationToken);
}

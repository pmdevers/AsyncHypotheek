using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace AsyncHypotheek.Features.Channels;

public class EventChannel<T>
{
    public record Message(T Payload)
    {
        public string EventId => Guid.NewGuid().ToString();
        public string EventType => typeof(T).Name;
    };

    private readonly IList<Channel<T>> _subscribers = [];

    public async IAsyncEnumerable<Message> Subscribe([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var channel = Channel.CreateBounded<T>(new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true
        });
        lock (_subscribers)
        {
            _subscribers.Add(channel);
        }

        try
        {
            await foreach (var item in channel.Reader.ReadAllAsync(cancellationToken))
            {
                yield return new Message(item);
            }
        }
        finally
        {
            lock (_subscribers)
            {
                _subscribers.Remove(channel);
            }
        }
    }

    public Task PublishAsync(T @event, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_subscribers)
        {
            foreach (var subscriber in _subscribers)
            {
                if (subscriber.Writer.TryWrite(@event))
                    continue;
                throw new InvalidOperationException("Unable to publish to an active event subscriber.");
            }
        }

        return Task.CompletedTask;
    }
}

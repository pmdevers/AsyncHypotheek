using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace AsyncHypotheek.Infrastructure.Channels;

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
        var channel = Channel.CreateUnbounded<T>();
        _subscribers.Add(channel);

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

    public async Task PublishAsync(T mortgageEvent, CancellationToken cancellationToken)
    {
        foreach (var subscriber in _subscribers)
        {
            await subscriber.Writer.WriteAsync(mortgageEvent, cancellationToken);
        }
    }
}

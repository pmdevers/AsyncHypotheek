using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Features.Channels;

public class EventChannelOptions
{
    public string Prefix { get; set; } = "eventchannel";
    public JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web);
}

/// <summary>
/// Fans events out to all SSE subscribers of every service instance through Redis pub/sub.
/// Delivery is at-most-once: events published while an instance is disconnected or while a
/// subscriber's buffer is full are dropped.
/// </summary>
public class EventChannel<T>
{
    public record Message(T Payload)
    {
        public string EventId { get; } = Guid.NewGuid().ToString();
        public string EventType => typeof(T).Name;
    };

    private readonly List<Channel<T>> _subscribers = [];
    private readonly SemaphoreSlim _subscribeLock = new(1, 1);
    private readonly IEventTransport _transport;
    private readonly JsonSerializerOptions _json;
    private readonly string _topic;
    private bool _subscribed;

    public EventChannel(IEventTransport transport, IOptions<EventChannelOptions> options)
    {
        _transport = transport;
        _json = options.Value.Json;
        _topic = $"{options.Value.Prefix}:{typeof(T).FullName}";
    }

    public async IAsyncEnumerable<Message> Subscribe([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await EnsureSubscribedAsync(cancellationToken);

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

    public async Task PublishAsync(T @event, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var payload = JsonSerializer.SerializeToUtf8Bytes(@event, _json);
        await _transport.PublishAsync(_topic, payload, cancellationToken);
    }

    private async Task EnsureSubscribedAsync(CancellationToken cancellationToken)
    {
        if (_subscribed)
            return;

        await _subscribeLock.WaitAsync(cancellationToken);
        try
        {
            if (_subscribed)
                return;

            await _transport.SubscribeAsync(_topic, Dispatch, cancellationToken);
            _subscribed = true;
        }
        finally
        {
            _subscribeLock.Release();
        }
    }

    private void Dispatch(ReadOnlyMemory<byte> value)
    {
        T? item;
        try
        {
            item = JsonSerializer.Deserialize<T>(value.Span, _json);
        }
        catch (JsonException)
        {
            return;
        }

        if (item is null)
            return;

        lock (_subscribers)
        {
            foreach (var subscriber in _subscribers)
            {
                subscriber.Writer.TryWrite(item);
            }
        }
    }
}

using AsyncHypotheek.Features.Channels;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.FinancieringsOpzet.Tests;

public class EventChannelTests
{
    private sealed class InMemoryEventTransport : IEventTransport
    {
        private readonly List<(string Topic, Action<ReadOnlyMemory<byte>> Handler)> _handlers = [];

        public Task PublishAsync(string topic, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
        {
            foreach (var (_, handler) in _handlers.Where(x => x.Topic == topic).ToList())
                handler(payload);
            return Task.CompletedTask;
        }

        public Task SubscribeAsync(string topic, Action<ReadOnlyMemory<byte>> handler, CancellationToken cancellationToken)
        {
            _handlers.Add((topic, handler));
            return Task.CompletedTask;
        }
    }

    [Test]
    public async Task InstancesSharingATransportReceiveEachOthersEvents()
    {
        var transport = new InMemoryEventTransport();
        var options = Options.Create(new EventChannelOptions());
        var instanceA = new EventChannel<int>(transport, options);
        var instanceB = new EventChannel<int>(transport, options);
        await using var subscriber = instanceB.Subscribe(CancellationToken.None).GetAsyncEnumerator();
        var message = subscriber.MoveNextAsync();

        await instanceA.PublishAsync(7, CancellationToken.None);

        await Assert.That(await message).IsTrue();
        await Assert.That(subscriber.Current.Payload).IsEqualTo(7);
    }

    [Test]
    public async Task SlowSubscriberKeepsLatestHundredMessages()
    {
        var channel = new EventChannel<int>(new InMemoryEventTransport(), Options.Create(new EventChannelOptions()));
        await using var subscriber = channel.Subscribe(CancellationToken.None).GetAsyncEnumerator();
        var first = subscriber.MoveNextAsync();
        await channel.PublishAsync(0, CancellationToken.None);
        await Assert.That(await first).IsTrue();
        await Assert.That(subscriber.Current.Payload).IsEqualTo(0);

        for (var value = 1; value <= 110; value++)
            await channel.PublishAsync(value, CancellationToken.None);

        for (var expected = 11; expected <= 110; expected++)
        {
            await Assert.That(await subscriber.MoveNextAsync()).IsTrue();
            await Assert.That(subscriber.Current.Payload).IsEqualTo(expected);
        }
    }

    [Test]
    public async Task SubscribersReceiveIndependentCopies()
    {
        var channel = new EventChannel<int>(new InMemoryEventTransport(), Options.Create(new EventChannelOptions()));
        await using var first = channel.Subscribe(CancellationToken.None).GetAsyncEnumerator();
        await using var second = channel.Subscribe(CancellationToken.None).GetAsyncEnumerator();
        var firstMessage = first.MoveNextAsync();
        var secondMessage = second.MoveNextAsync();
        await channel.PublishAsync(42, CancellationToken.None);
        await Assert.That(await firstMessage).IsTrue();
        await Assert.That(await secondMessage).IsTrue();
        await Assert.That(first.Current.Payload).IsEqualTo(42);
        await Assert.That(second.Current.Payload).IsEqualTo(42);
    }

    [Test]
    public async Task DisposedSubscriberDoesNotPreventPublishing()
    {
        var channel = new EventChannel<int>(new InMemoryEventTransport(), Options.Create(new EventChannelOptions()));
        var subscriber = channel.Subscribe(CancellationToken.None).GetAsyncEnumerator();
        var first = subscriber.MoveNextAsync();
        await channel.PublishAsync(1, CancellationToken.None);
        await first;
        await subscriber.DisposeAsync();
        await channel.PublishAsync(2, CancellationToken.None);
    }
}

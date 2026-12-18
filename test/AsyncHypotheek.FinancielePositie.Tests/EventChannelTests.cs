using AsyncHypotheek.Features.Channels;

namespace AsyncHypotheek.FinancielePositie.Tests;

public class EventChannelTests
{
    [Test]
    public async Task SlowSubscriberKeepsLatestHundredMessages()
    {
        var channel = new EventChannel<int>();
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
        var channel = new EventChannel<int>();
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
        var channel = new EventChannel<int>();
        var subscriber = channel.Subscribe(CancellationToken.None).GetAsyncEnumerator();
        var first = subscriber.MoveNextAsync();
        await channel.PublishAsync(1, CancellationToken.None);
        await first;
        await subscriber.DisposeAsync();
        await channel.PublishAsync(2, CancellationToken.None);
    }
}

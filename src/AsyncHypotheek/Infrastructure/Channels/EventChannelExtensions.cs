using MinimalKafka;

namespace AsyncHypotheek.Infrastructure.Channels;

public static class EventChannelExtensions
{
    public static void AddEventChannels(this IServiceCollection services)
    {
        services.AddSingleton(typeof(EventChannel<>));
    }

    public static void MapEventChannel<T>(this WebApplication app, string topic, string route, Func<T, bool>? filter = null)
    {
        app.MapTopic(topic, (
            [MinimalKafka.Attributes.FromServices] EventChannel<T> stream,
            [MinimalKafka.Attributes.FromValue] T value,
            CancellationToken cancellationToken)
            => stream.PublishAsync(value, cancellationToken)
        );

        app.MapGet(route, (EventChannel<T> stream, CancellationToken cancellationToken) =>
            Results.ServerSentEvents(
                stream.Subscribe(cancellationToken)
                    .Where(x => filter == null || filter(x.Payload)),
                eventType: typeof(T).Name));
    }
}

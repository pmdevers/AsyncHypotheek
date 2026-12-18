using MinimalKafka;

namespace AsyncHypotheek.Acceptant.Infrastructure.Channels;

public static class EventChannelExtensions
{
    extension(IServiceCollection services)
    {
        public void AddEventChannels()
        {
            services.AddSingleton(typeof(EventChannel<>));
        }
    }

    extension(IEndpointRouteBuilder app)
    {
        public void MapEventChannelRoute<T>(string route, Func<HttpContext, T, bool>? filter = null)
        {
            app.MapGet(route, (HttpContext context, EventChannel<T> stream, CancellationToken cancellationToken) =>
               Results.ServerSentEvents(
                   stream.Subscribe(cancellationToken)
                   .Where(x => filter == null || filter(context, x.Payload)),
                   eventType: typeof(T).Name));
        }
    }

    extension(WebApplication app)
    {
        public void MapEventChannelTopic<T>(string topic)
        {
            app.MapTopic(topic, (
                [MinimalKafka.Attributes.FromServices] EventChannel<T> stream,
                [MinimalKafka.Attributes.FromValue] T value,
                CancellationToken cancellationToken)
                => stream.PublishAsync(value, cancellationToken)
            );
        }
    }
}

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using MinimalKafka;
using System.Diagnostics.CodeAnalysis;

namespace AsyncHypotheek.Features.Channels;

public static class EventChannelExtensions
{
    extension(IServiceCollection services)
    {
        public void AddEventChannels()
        {
            services.AddSingleton(typeof(EventChannel<>));
        }
    }

    extension(IApplicationBuilder app)
    {
        public void MapChannelTopic<TEvent>(string topic)
        {
            app.MapTopic(topic, (
            [MinimalKafka.Attributes.FromServices] EventChannel<TEvent> stream,
            [MinimalKafka.Attributes.FromValue] TEvent value,
            CancellationToken cancellationToken)
                => stream.PublishAsync(value, cancellationToken)
            );
        }
    }

    extension(IEndpointRouteBuilder app)
    {
        public void MapChannelRoute<TEvent>([StringSyntax("Route")] string pattern, Func<HttpContext, TEvent, bool>? filter = null)
        {
            app.MapGet(pattern, (HttpContext context, EventChannel<TEvent> stream, CancellationToken cancellationToken) =>
            Results.ServerSentEvents(
                stream.Subscribe(cancellationToken)
                    .Where(x => filter == null || filter(context, x.Payload)),
                eventType: typeof(TEvent).Name));
        }
    }
}

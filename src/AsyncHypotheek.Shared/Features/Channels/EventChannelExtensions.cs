using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StackExchange.Redis;
using System.Text.Json.Serialization;
using MinimalKafka;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace AsyncHypotheek.Features.Channels;

public static class EventChannelExtensions
{
    extension(IServiceCollection services)
    {
        public void AddEventChannels(IConfiguration configuration, params JsonConverter[] converters)
        {
            services.AddOptions<EventChannelOptions>().Configure(options =>
            {
                foreach (var converter in converters)
                    options.Json.Converters.Add(converter);
            });

            // Connects lazily so services that register channels without using them don't need Redis.
            services.TryAddSingleton<IConnectionMultiplexer>(_ =>
            {
                var connectionString = configuration.GetConnectionString("Redis");
                if (string.IsNullOrWhiteSpace(connectionString))
                    throw new InvalidOperationException("Connection string 'Redis' must be configured for event channels.");

                return ConnectionMultiplexer.Connect(connectionString);
            });
            services.TryAddSingleton<IEventTransport, RedisEventTransport>();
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
        public ChannelRouteBuilder<TEvent, TEvent> MapChannelRoute<TEvent>([StringSyntax("Route")] string pattern)
        {
            var state = new ChannelRouteState<TEvent>();
            var endpoint = app.MapGet(pattern, (HttpContext context, EventChannel<TEvent> stream, CancellationToken cancellationToken) =>
                Results.ServerSentEvents(
                    Stream(context, stream, state, cancellationToken),
                    eventType: typeof(TEvent).Name));

            return new ChannelRouteBuilder<TEvent, TEvent>(endpoint, state);
        }
    }

    private static async IAsyncEnumerable<ChannelMessage<object?>> Stream<TEvent>(
        HttpContext context,
        EventChannel<TEvent> stream,
        ChannelRouteState<TEvent> state,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var message in stream.Subscribe(cancellationToken))
        {
            if (!state.Filters.All(filter => filter(context, message.Payload)))
                continue;

            yield return new ChannelMessage<object?>(state.Transform(context, message.Payload), message.EventId, message.EventType);
        }
    }
}

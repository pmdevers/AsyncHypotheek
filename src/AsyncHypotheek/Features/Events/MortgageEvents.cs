using AsyncHypotheek.Infrastructure.Channels;
using MinimalKafka.Attributes;

namespace AsyncHypotheek.Features.Events;

internal static partial class MortgageEvents
{
    public const string Topic = "mortgage-events";
    public const string Route = "api/events";

    internal static async Task Handle(
        [FromServices] EventChannel<MortgageEvent> stream,
        [FromValue] MortgageEvent value,
        CancellationToken cancellationToken)
    {
        await stream.PublishAsync(value, cancellationToken);
    }

    internal static IResult ServerSentEvents(
        [Microsoft.AspNetCore.Mvc.FromServices] EventChannel<MortgageEvent> stream,
        CancellationToken cancellationToken
        )
    {
        return Results.ServerSentEvents(
            stream.Subscribe(cancellationToken),
            eventType: "mortgages");
    }
}

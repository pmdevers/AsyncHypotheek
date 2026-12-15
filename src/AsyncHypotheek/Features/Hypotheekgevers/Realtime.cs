using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Infrastructure.Channels;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Hypotheekgevers;

public static class Realtime
{
    public const string Route = "/realtime";

    public static IResult Handle(
        [FromServices] EventChannel<Hypotheekgever> stream,
        CancellationToken cancellationToken)
        => Results.ServerSentEvents(
            stream.Subscribe(cancellationToken),
            eventType: "hypotheekgevers");
}

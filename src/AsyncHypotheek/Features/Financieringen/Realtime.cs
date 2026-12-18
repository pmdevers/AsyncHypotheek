using AsyncHypotheek.Domain.Entities.Financiering;
using AsyncHypotheek.Features.Channels;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Financieren;

public static class Realtime
{
    public const string Route = "/realtime";

    public static IResult Handle(
        [FromServices] EventChannel<Financiering> stream,
        CancellationToken cancellationToken)
        => Results.ServerSentEvents(
            stream.Subscribe(cancellationToken),
            eventType: "financiering");
}

using AsyncHypotheek.Infrastructure.Channels;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Financiering;

public static class Realtime
{
    public const string Route = "/realtime";

    public static IResult Handle(
        [FromServices] EventChannel<Domain.Entities.Financiering.Financiering> stream,
        CancellationToken cancellationToken)
        => Results.ServerSentEvents(
            stream.Subscribe(cancellationToken),
            eventType: "financiering");
}

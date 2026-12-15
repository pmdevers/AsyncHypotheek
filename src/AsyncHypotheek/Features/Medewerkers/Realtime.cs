using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Infrastructure.Channels;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Medewerkers;

public static class Realtime
{
    public const string Route = "/realtime";

    public static IResult Handle(
        [FromServices] EventChannel<Medewerker> stream,
        CancellationToken cancellationToken)
        => Results.ServerSentEvents(
            stream.Subscribe(cancellationToken),
            eventType: "medewerkers");
}

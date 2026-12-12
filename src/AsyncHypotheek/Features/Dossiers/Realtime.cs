using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Infrastructure.Channels;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Dossiers;

public static class Realtime
{
    public const string Topic = "dossiers";
    public const string Route = "/{dossierId}/realtime";

    public static async Task ConsumeAsync(
        [MinimalKafka.Attributes.FromServices] EventChannel<Dossier> eventChannel,
        //[MinimalKafka.Attributes.FromKey] DossierId dossierId,
        [MinimalKafka.Attributes.FromValue] Dossier dossier,
        CancellationToken cancellationToken)
    {
        await eventChannel.PublishAsync(dossier, cancellationToken);
    }

    public static async Task<IResult> HandleAsync(
        [FromServices] EventChannel<Dossier> eventChannel,
        [FromRoute] DossierId dossierId,
        CancellationToken cancellationToken)
    {
        return Results.ServerSentEvents(
            eventChannel.Subscribe(cancellationToken)
            .Where(x => x.Payload.Id == dossierId),
            eventType: "dossiers");
    }
}

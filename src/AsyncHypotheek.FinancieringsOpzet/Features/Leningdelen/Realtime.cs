using AsyncHypotheek.Features.Channels;
using AsyncHypotheek.FinancieringsOpzet.Domain;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Attributes;

namespace AsyncHypotheek.FinancieringsOpzet.Features.Leningdelen;

public static class Realtime
{
    public const string Route = "/{leningdeelId:guid}/realtime";

    public static Task ConsumeAsync([MinimalKafka.Attributes.FromServices] EventChannel<Leningdeel> channel,
        [FromValue] Leningdeel leningdeel, CancellationToken cancellationToken)
        => channel.PublishAsync(leningdeel, cancellationToken);

    public static IResult Handle([FromRoute] Guid leningdeelId, [Microsoft.AspNetCore.Mvc.FromServices] EventChannel<Leningdeel> channel,
        CancellationToken cancellationToken)
        => Results.ServerSentEvents(channel.Subscribe(cancellationToken).Where(x => x.Payload.Id == leningdeelId), eventType: "leningdeel");
}

using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Infrastructure.Channels;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Documents;

public static class Realtime
{
    public const string Route = "/realtime";

    public static IResult Handle(
        [FromServices] EventChannel<Document> stream,
        CancellationToken cancellationToken)
        => Results.ServerSentEvents(
            stream.Subscribe(cancellationToken),
            eventType: "documents");
}

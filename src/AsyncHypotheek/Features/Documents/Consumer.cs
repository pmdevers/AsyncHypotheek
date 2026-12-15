using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Infrastructure.Channels;
using MinimalKafka.Attributes;

namespace AsyncHypotheek.Features.Documents;

public static class Consumer
{
    public const string Topic = DocumentProjector.StateTopic;

    public static Task Handle(
        [FromServices] EventChannel<Document> stream,
        [FromValue] Document document,
        CancellationToken cancellationToken)
        => stream.PublishAsync(document, cancellationToken);
}

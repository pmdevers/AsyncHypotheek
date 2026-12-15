using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Infrastructure.Channels;
using MinimalKafka.Attributes;

namespace AsyncHypotheek.Features.Hypotheekgevers;

public static class Consumer
{
    public const string Topic = HypotheekgeverProjector.StateTopic;

    public static Task Handle(
        [FromServices] EventChannel<Hypotheekgever> stream,
        [FromValue] Hypotheekgever hypotheekgever,
        CancellationToken cancellationToken)
        => stream.PublishAsync(hypotheekgever, cancellationToken);
}

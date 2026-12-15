using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Infrastructure.Channels;
using MinimalKafka.Attributes;

namespace AsyncHypotheek.Features.Medewerkers;

public static class Consumer
{
    public const string Topic = MedewerkerProjector.StateTopic;

    public static Task Handle(
        [FromServices] EventChannel<Medewerker> stream,
        [FromValue] Medewerker medewerker,
        CancellationToken cancellationToken)
        => stream.PublishAsync(medewerker, cancellationToken);
}

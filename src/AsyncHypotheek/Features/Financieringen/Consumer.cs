using AsyncHypotheek.Domain.Entities.Financiering;
using AsyncHypotheek.Features.Channels;
using MinimalKafka.Attributes;

namespace AsyncHypotheek.Features.Financieren;

public static class Consumer
{
    public const string Topic = FinancieringProjector.StateTopic;

    public static Task Handle(
        [FromServices] EventChannel<Financiering> stream,
        [FromValue] Financiering financiering,
        CancellationToken cancellationToken)
        => stream.PublishAsync(financiering, cancellationToken);
}

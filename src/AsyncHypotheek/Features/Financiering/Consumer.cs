using AsyncHypotheek.Infrastructure.Channels;
using MinimalKafka.Attributes;

namespace AsyncHypotheek.Features.Financiering;

public static class Consumer
{
    public const string Topic = FinancieringProjector.StateTopic;

    public static Task Handle(
        [FromServices] EventChannel<Domain.Entities.Financiering.Financiering> stream,
        [FromValue] Domain.Entities.Financiering.Financiering financiering,
        CancellationToken cancellationToken)
        => stream.PublishAsync(financiering, cancellationToken);
}

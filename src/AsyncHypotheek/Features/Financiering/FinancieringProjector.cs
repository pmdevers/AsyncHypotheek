using MinimalKafka.Stream.Aggregate;
using AsyncHypotheek.Domain.Entities.Financiering;

namespace AsyncHypotheek.Features.Financiering;

[AggregateProjector<FinancieringId, Domain.Entities.Financiering.Financiering>]
public partial class FinancieringProjector
{
    public const string EventsTopic = "financiering-events";
    public const string ErrorTopic = "financiering-errors";
    public const string StateTopic = "financiering";

    public static ApplyResults<Domain.Entities.Financiering.Financiering> Apply(
        FinancieringId id,
        Domain.Entities.Financiering.Financiering? current,
        FinancieringCreated @event)
    {
        if (@event.Id != id)
        {
            return ApplyResults<Domain.Entities.Financiering.Financiering>.Fail("Financiering event key does not match its payload id");
        }

        if (current is not null)
        {
            return ApplyResults<Domain.Entities.Financiering.Financiering>.Fail($"Financiering with id {id} already exists");
        }

        return new Domain.Entities.Financiering.Financiering { Id = id };
    }
}

public record FinancieringCreated(FinancieringId Id);

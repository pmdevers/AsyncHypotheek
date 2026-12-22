using AsyncHypotheek.Domain.Entities;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Hypotheekgevers;

[AggregateProjector<HypotheekgeverId, Hypotheekgever>]
public partial class HypotheekgeverProjector
{
    public const string EventsTopic = "hypotheekgever-events";
    public const string ErrorTopic = "hypotheekgever-errors";
    public const string StateTopic = "hypotheekgevers";

    public static ApplyResults<Hypotheekgever> Apply(
        HypotheekgeverId id,
        Hypotheekgever? current,
        HypotheekgeverCreated @event)
    {
        if (@event.Id != id)
        {
            return ApplyResults<Hypotheekgever>.Fail("Hypotheekgever event key does not match its payload id");
        }

        if (current is not null)
        {
            return ApplyResults<Hypotheekgever>.Fail($"Hypotheekgever with id {id} already exists");
        }

        return new Hypotheekgever { Id = id, Voornaam = @event.Voornaam, Achternaam = @event.Achternaam };
    }
}

public record HypotheekgeverCreated(HypotheekgeverId Id, string? Voornaam = null, string? Achternaam = null);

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

    /// <summary>
    /// Links the Hypotheekgever to a Klant (ADR 0013). Idempotent for the same SubjectId (duplicate delivery);
    /// a different existing link is rejected to <c>hypotheekgever-errors</c>.
    /// </summary>
    public static ApplyResults<Hypotheekgever> Apply(
        HypotheekgeverId id,
        Hypotheekgever? current,
        KlantGekoppeld @event)
    {
        if (current is null)
            return ApplyResults<Hypotheekgever>.Fail($"Hypotheekgever {id} does not exist");
        if (@event.Id != id || @event.KlantSubjectId == Guid.Empty)
            return ApplyResults<Hypotheekgever>.Fail("KlantGekoppeld has a mismatching id or an empty KlantSubjectId");
        if (current.KlantSubjectId is { } bestaand)
        {
            return bestaand == @event.KlantSubjectId
                ? current
                : ApplyResults<Hypotheekgever>.Fail($"Hypotheekgever {id} is already linked to a different Klant");
        }

        return new Hypotheekgever
        {
            Id = current.Id,
            Voornaam = current.Voornaam,
            Achternaam = current.Achternaam,
            KlantSubjectId = @event.KlantSubjectId,
        };
    }
}

public record KlantGekoppeld(HypotheekgeverId Id, Guid KlantSubjectId);

public record HypotheekgeverCreated(HypotheekgeverId Id, string? Voornaam = null, string? Achternaam = null);

using AsyncHypotheek.FinancieringsOpzet.Domain;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.FinancieringsOpzet.Features.Leningdelen;

[AggregateProjector<LeningdeelId, Leningdeel>]
public partial class LeningdeelProjector
{
    public const string EventsTopic = "leningdeel-events";
    public const string StateTopic = "leningdelen";
    public const string ErrorTopic = "leningdeel-errors";

    public static ApplyResults<Leningdeel> Apply(LeningdeelId key, Leningdeel? current, LeningdeelCreated @event)
    {
        if (key == LeningdeelId.Empty || key != @event.Id || @event.FinancieringId == FinancieringId.Empty ||
            @event.Startdatum == default || @event.Looptijd < 1 ||
            @event.Rentevasteperiode < 1 || @event.Rentevasteperiode > @event.Looptijd)
            return ApplyResults<Leningdeel>.Fail("Invalid leningdeel event.");
        if (current is not null)
            return ApplyResults<Leningdeel>.Fail("Leningdeel already exists.");

        return new Leningdeel
        {
            Id = LeningdeelId.From(key),
            FinancieringId = FinancieringId.From(@event.FinancieringId),
            Startdatum = @event.Startdatum,
            Looptijd = @event.Looptijd,
            Rentevasteperiode = @event.Rentevasteperiode
        };
    }
}

public sealed record LeningdeelCreated(LeningdeelId Id, FinancieringId FinancieringId, DateOnly Startdatum, Months Looptijd, Months Rentevasteperiode);

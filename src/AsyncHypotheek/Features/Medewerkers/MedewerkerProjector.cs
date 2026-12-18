using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Medewerkers;

[AggregateProjector<MedewerkerId, Medewerker>]
public partial class MedewerkerProjector
{
    public const string EventsTopic = "medewerker-events";
    public const string ErrorTopic = "medewerker-errors";
    public const string StateTopic = "medewerkers";

    public ApplyResults<Medewerker> Apply(MedewerkerId id, Medewerker medewerker, MedewerkerCreated @event)
    {
        if (medewerker != null)
        {
            return ApplyResults<Medewerker>.Fail($"Medewerker with id {id} already exists");
        }

        return new Medewerker
        {
            Id = id,
            Voornaam = @event.Voornaam,
            Achternaam = @event.Achternaam,
            Email = @event.Email
        };
    }
}

public record MedewerkerCreated(NonEmptyString Voornaam, NonEmptyString Achternaam, Email Email);

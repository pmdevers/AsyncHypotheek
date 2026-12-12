using AsyncHypotheek.Domain.Entities;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Dossiers;

[AggregateProjector<DossierId, Dossier>]
public partial class DossierProjector
{
    public const string EventsTopic = "dossier-events";
    public const string ErrorTopic = "dossier-errors";
    public const string StateTopic = "dossiers";

    public ApplyResults<Dossier> Apply(DossierId dossierId, Dossier? dossier, DossierCreated @event)
    {
        if (dossier is not null)
            return ApplyResults<Dossier>.Fail("Dossier already exists");

        var newDossier = new Dossier
        {
            Id = dossierId,
            RegiseurId = @event.RegiseurId,
            Financieringen = []
        };
        return newDossier;
    }

    public ApplyResults<Dossier> Apply(Dossier dossier, WijzigRegiseur @event)
    {
        var newDossier = dossier with
        {
            RegiseurId = @event.RegiseurId
        };
        return newDossier;
    }
}

public record DossierCreated(MedewerkerId RegiseurId);
public record WijzigRegiseur(MedewerkerId RegiseurId);

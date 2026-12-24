using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Domain.Entities.Financiering;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Dossiers;

[AggregateProjector<DossierId, Dossier>]
public partial class DossierProjector
{
    public const string EventsTopic = "dossier-events";
    public const string ErrorTopic = "dossier-errors";
    public const string StateTopic = "dossiers";

    /// <summary>
    /// Dossiernummer = <c>{jaar}-{partitie+1}-{offset+1:D6}</c> of the DossierCreated record on
    /// <see cref="EventsTopic"/>: deterministic on replay, unique per topic.
    /// </summary>
    public ApplyResults<Dossier> Apply(DossierId dossierId, Dossier? dossier, DossierCreated @event, KafkaContext context)
    {
        if (dossier is not null)
            return ApplyResults<Dossier>.Fail("Dossier already exists");

        var newDossier = new Dossier
        {
            Id = dossierId,
            Dossiernummer = Dossiernummer.Create(@event.AangemaaktOp, context.Partition, context.Offset),
            AangemaaktOp = @event.AangemaaktOp.ToUniversalTime(),
            RegiseurId = @event.RegiseurId,
            HypotheekgeverId = @event.HypotheekgeverId,
            Financieringen = []
        };
        return newDossier;
    }

    public ApplyResults<Dossier> Apply(Dossier dossier, WijzigRegiseur @event)
    {
        var newDossier = dossier with
        {
            RegiseurId = @event.MedewerkerId
        };
        return newDossier;
    }

    public ApplyResults<Dossier> Apply(Dossier dossier, FinancieringToegevoegd @event)
    {
        if (dossier is null)
            return ApplyResults<Dossier>.Fail($"Dossier does not exists.");
        if (dossier.Financieringen.Contains(@event.FinancieringId))
            return ApplyResults<Dossier>.Fail($"Financiering {@event.FinancieringId} already added to dossier");

        return dossier with
        {
            Financieringen = [.. dossier.Financieringen, @event.FinancieringId]
        };
    }

    public ApplyResults<Dossier> Apply(Dossier dossier, OfferteAangevraagd @event)
    {
        var newDossier = dossier with
        {
            OfferteAangevraagdDoor = @event.MedewerkerId
        };
        return newDossier;
    }
}

public record DossierCreated(MedewerkerId RegiseurId, DateTimeOffset AangemaaktOp, HypotheekgeverId HypotheekgeverId = default);
public record WijzigRegiseur(MedewerkerId MedewerkerId);
public record OfferteAangevraagd(MedewerkerId MedewerkerId);
public record FinancieringToegevoegd(FinancieringId FinancieringId);

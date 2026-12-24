using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Domain.Entities.Financiering;
using Microsoft.Extensions.DependencyInjection;
using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Dossiers;

// Hand-written (not [AggregateProjector]-generated) because the Dossiernummer comes from the
// partition/offset of the DossierCreated record, which generated Apply handlers cannot see.
// Mirrors the generated dispatch of MinimalKafka's KafkaProjectorGenerator.
public class DossierProjector : IAggregateProjector<DossierId, Dossier>, IAggregateProjectorMapping
{
    public const string EventsTopic = "dossier-events";
    public const string ErrorTopic = "dossier-errors";
    public const string StateTopic = "dossiers";

    static TopicBuilder IAggregateProjectorMapping.MapProjector(IApplicationBuilder builder, Action<AggregateProcessorOptions>? config) =>
        AggregateExtensions.MapProjector<DossierId, Dossier, DossierProjector>(builder, config);

    public Task ProcessAsync(KafkaContext context, DossierId key, AggregateProcessorOptions options, CancellationToken cancellationToken) =>
        ActivatorUtilities.CreateInstance<AggregateProcessor<DossierId, Dossier>>(context.RequestServices, options, this)
            .ProcessAsync(context, key, cancellationToken);

    public async Task<ApplyResults<Dossier>> ApplyAsync(KafkaContext context, DossierId key, Dossier? current, CancellationToken cancellationToken)
    {
        if (!context.Headers.TryGetValue(AggregateHeaders.EventTypeHeaderName, out var eventType))
            return ApplyResults<Dossier>.Fail($"Missing '{AggregateHeaders.EventTypeHeaderName}' header in Kafka message.");

        return eventType switch
        {
            nameof(DossierCreated) => Apply(key, current,
                await context.Deserialize<DossierCreated>(cancellationToken).ConfigureAwait(false),
                context.Partition, context.Offset),
            nameof(FinancieringToegevoegd) => Apply(current!,
                await context.Deserialize<FinancieringToegevoegd>(cancellationToken).ConfigureAwait(false)),
            nameof(OfferteAangevraagd) => Apply(current!,
                await context.Deserialize<OfferteAangevraagd>(cancellationToken).ConfigureAwait(false)),
            nameof(WijzigRegiseur) => Apply(current!,
                await context.Deserialize<WijzigRegiseur>(cancellationToken).ConfigureAwait(false)),
            _ => ApplyResults<Dossier>.Fail($"Unhandled event type '{eventType}' for projector '{nameof(DossierProjector)}'")
        };
    }

    /// <summary>
    /// Dossiernummer = <c>{jaar}-{partitie+1}-{offset+1:D6}</c> of the DossierCreated record on
    /// <see cref="EventsTopic"/>: deterministic on replay, unique per topic.
    /// </summary>
    public ApplyResults<Dossier> Apply(DossierId dossierId, Dossier? dossier, DossierCreated @event, int partition, long offset)
    {
        if (dossier is not null)
            return ApplyResults<Dossier>.Fail("Dossier already exists");

        var newDossier = new Dossier
        {
            Id = dossierId,
            Dossiernummer = Dossiernummer.Format(Dossiernummer.JaarVan(@event.AangemaaktOp), partition, offset),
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
            RegiseurId = @event.RegiseurId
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
            OfferteAangevraagdDoor = @event.RegiseurId
        };
        return newDossier;
    }
}

public record DossierCreated(RegiseurId RegiseurId, DateTimeOffset AangemaaktOp, HypotheekgeverId HypotheekgeverId = default);
/// <summary>Hands the Dossier to another Regiseur (an Adviseur's SubjectId).</summary>
public record WijzigRegiseur(RegiseurId RegiseurId);
public record OfferteAangevraagd(RegiseurId RegiseurId);
public record FinancieringToegevoegd(FinancieringId FinancieringId);

using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Domain.Entities.Financiering;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Features.Dossiers;

public class OfferteAanvragen
{
    public const string Route = "/{dossierId}/offerte-aanvragen";

    public record Request(FinancieringId FinancieringId);
    public static async Task<IResult> HandleAsync(
        [FromServices] IUnitOfWork uow,
        [FromServices] IKafkaProducer producer,
        [FromRoute] DossierId dossierId,
        [FromBody] Request request,
        CancellationToken cancellationToken)
    {
        var dossier = await uow.GetRepository<Dossier, DossierId>().TryFindAsync(dossierId, cancellationToken);

        if (dossier is null)
        {
            return Results.NotFound();
        }

        if (!dossier.Financieringen.Contains(request.FinancieringId))
        {
            return Results.NotFound($"Financiering {request.FinancieringId} not found for dossier {dossierId}");
        }

        // This service has no Adviseur profile (ADR 0013: only the Adviseur portal consumes user-rollen), so the
        // legacy "aanvragen" message carries the Regiseur's SubjectId only. The Regiseur snapshot lives in the Aanvragen service flow.
        var hypotheekgever = await uow.GetRepository<Hypotheekgever, HypotheekgeverId>().TryFindAsync(dossier.HypotheekgeverId, cancellationToken);
        var financiering = await uow.GetRepository<Financiering, FinancieringId>().TryFindAsync(request.FinancieringId, cancellationToken);

        var result = await producer.ProduceAsync(DossierProjector.EventsTopic, dossierId, new OfferteAangevraagd(dossier.RegiseurId), cancellationToken: cancellationToken);

        var aanvraag = new Aanvraag(
            dossierId,
            result.Offset,
            dossier.RegiseurId,
            hypotheekgever,
            financiering
        );

        await producer.ProduceAsync("aanvragen", dossierId, aanvraag, cancellationToken: cancellationToken);
        return Results.Accepted($"/dossiers/{dossierId}", dossierId);
    }

    public record Aanvraag(
        DossierId Id,
        long offsetId,
        RegiseurId RegiseurId,
        Hypotheekgever Hypotheekgever,
        Financiering Financiering
    );
}

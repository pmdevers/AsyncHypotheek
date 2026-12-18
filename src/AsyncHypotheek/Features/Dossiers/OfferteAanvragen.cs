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

        var medewerker = await uow.GetRepository<Medewerker, MedewerkerId>().TryFindAsync(dossier.RegiseurId, cancellationToken);
        var hypotheekgever = await uow.GetRepository<Hypotheekgever, HypotheekgeverId>().TryFindAsync(dossier.HypotheekgeverId, cancellationToken);
        var financiering = await uow.GetRepository<Financiering, FinancieringId>().TryFindAsync(request.FinancieringId, cancellationToken);

        var result = await producer.ProduceAsync(DossierProjector.EventsTopic, dossierId, new OfferteAangevraagd(dossier.RegiseurId), cancellationToken: cancellationToken);

        var aanvraag = new Aanvraag(
            dossierId,
            result.Offset,
            medewerker,
            hypotheekgever,
            financiering
        );

        await producer.ProduceAsync("aanvragen", dossierId, aanvraag, cancellationToken: cancellationToken);
        return Results.Accepted($"/dossiers/{dossierId}", dossierId);
    }

    public record Aanvraag(
        DossierId Id,
        long offsetId,
        Medewerker Medewerker,
        Hypotheekgever Hypotheekgever,
        Financiering Financiering
    );
}

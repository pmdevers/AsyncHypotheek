using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Domain.Entities.Financiering;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;
using System.ComponentModel.DataAnnotations;

namespace AsyncHypotheek.Features.Dossiers;

public static class FinancieringToevoegen
{
    public const string Route = "/{dossierId}/financieringen";

    public record Request([Required] FinancieringId FinancieringId);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromServices] IUnitOfWork uow,
        [FromRoute] DossierId dossierId,
        [FromBody] Request request,
        CancellationToken cancellationToken)
    {
        var financiering = await uow
            .GetRepository<Domain.Entities.Financiering.Financiering, FinancieringId>()
            .TryFindAsync(request.FinancieringId, cancellationToken);
        if (financiering is null)
        {
            return Results.NotFound($"Financiering {request.FinancieringId} not found");
        }

        await producer.ProduceAsync(
            DossierProjector.EventsTopic,
            dossierId,
            new FinancieringToegevoegd(request.FinancieringId),
            cancellationToken: cancellationToken);

        return Results.Accepted($"/api/dossiers/{dossierId}", dossierId);
    }
}

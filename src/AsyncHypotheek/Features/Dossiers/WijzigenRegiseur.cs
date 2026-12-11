using AsyncHypotheek.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;
using System.ComponentModel.DataAnnotations;

namespace AsyncHypotheek.Features.Dossiers;

public static class WijzigenRegiseur
{
    public const string Route = "/{dossierId}/wijzig-regiseur";

    public record Request([Required] MedewerkerId regiseurId);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromRoute] DossierId dossierId,
        [FromBody] Request request,
        CancellationToken cancellationToken)
    {
        await producer.ProduceAsync(
            DossierProjector.EventsTopic,
            dossierId,
            new WijzigRegiseur(request.regiseurId),
            cancellationToken: cancellationToken);

        return Results.Accepted($"/dossier/{dossierId}", dossierId);
    }
}

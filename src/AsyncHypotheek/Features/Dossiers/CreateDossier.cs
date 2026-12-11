using AsyncHypotheek.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;
using System.ComponentModel.DataAnnotations;

namespace AsyncHypotheek.Features.Dossiers;

public static class CreateDossier
{
    public const string Route = "/";

    public record Request([Required] MedewerkerId RegiseurId);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromBody] Request request,
        CancellationToken cancellationToken)
    {
        var dossierId = DossierId.New();
        await producer.ProduceAsync(
            "dossier-events",
            dossierId,
            new DossierCreated(request.RegiseurId),
            cancellationToken: cancellationToken);
        return Results.Accepted($"/dossier/{dossierId}", dossierId);
    }
}

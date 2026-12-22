using AsyncHypotheek.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using AsyncHypotheek.Infrastructure.Storage;
using MinimalKafka.Producing;
using System.ComponentModel.DataAnnotations;

namespace AsyncHypotheek.Features.Dossiers;

public static class CreateDossier
{
    public const string Route = "/";

    public record Request([Required] MedewerkerId RegiseurId, [Required] HypotheekgeverId HypotheekgeverId);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromServices] IDossiernummerTeller teller,
        [FromServices] TimeProvider timeProvider,
        [FromBody] Request request,
        CancellationToken cancellationToken)
    {
        var aangemaaktOp = timeProvider.GetUtcNow();
        var jaar = Dossiernummer.JaarVan(aangemaaktOp);
        var volgnummer = await teller.VolgendeAsync(jaar, cancellationToken);
        var dossierId = DossierId.New();
        await producer.ProduceAsync(
            "dossier-events",
            dossierId,
            new DossierCreated(request.RegiseurId, Dossiernummer.Format(jaar, volgnummer), aangemaaktOp, request.HypotheekgeverId),
            cancellationToken: cancellationToken);
        return Results.Accepted($"/dossier/{dossierId}", dossierId);
    }
}

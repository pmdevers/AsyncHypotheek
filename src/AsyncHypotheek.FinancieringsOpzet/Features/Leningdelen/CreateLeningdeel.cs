using AsyncHypotheek.FinancieringsOpzet.Domain;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;

namespace AsyncHypotheek.FinancieringsOpzet.Features.Leningdelen;

public static class CreateLeningdeel
{
    public const string Route = "/";

    public sealed record Request(FinancieringId FinancieringId, DateOnly Startdatum, int LooptijdMaanden, int RentevasteperiodeMaanden);

    public static async Task<IResult> HandleAsync(
        [FromBody] Request request,
        [FromServices] IKafkaProducer producer,
        CancellationToken cancellationToken)
    {
        if (request.FinancieringId == FinancieringId.Empty || request.Startdatum == default || request.LooptijdMaanden < 1 ||
            request.RentevasteperiodeMaanden < 1 || request.RentevasteperiodeMaanden > request.LooptijdMaanden)
            return Results.BadRequest("FinancieringId en startdatum zijn verplicht; looptijd en rentevasteperiode moeten positief zijn en de rentevasteperiode mag niet langer zijn dan de looptijd.");

        var id = LeningdeelId.New();
        await producer.ProduceAsync(LeningdeelProjector.EventsTopic, id,
            new LeningdeelCreated(id, request.FinancieringId, request.Startdatum, request.LooptijdMaanden, request.RentevasteperiodeMaanden),
            cancellationToken: cancellationToken);
        return Results.Accepted($"/api/leningdelen/{id}", id);
    }
}

using AsyncHypotheek.FinancielePositie.Domain;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;
using System.Net;

namespace AsyncHypotheek.FinancielePositie.Features.Leningdelen;

public static class CreateLeningdeel
{
    public const string Route = "/";

    public sealed record Request(FinancieringId FinancieringId, DateOnly Startdatum, int LooptijdMaanden, int RentevasteperiodeMaanden);

    public static async Task<IResult> HandleAsync(
        [FromBody] Request request,
        [FromServices] IHttpClientFactory clients,
        [FromServices] IKafkaProducer producer,
        CancellationToken cancellationToken)
    {
        if (request.FinancieringId == FinancieringId.Empty || request.Startdatum == default || request.LooptijdMaanden < 1 ||
            request.RentevasteperiodeMaanden < 1 || request.RentevasteperiodeMaanden > request.LooptijdMaanden)
            return Results.BadRequest("FinancieringId en startdatum zijn verplicht; looptijd en rentevasteperiode moeten positief zijn en de rentevasteperiode mag niet langer zijn dan de looptijd.");

        using var client = clients.CreateClient("financiering");
        using var response = await client.GetAsync($"/api/financiering/{request.FinancieringId}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return Results.NotFound("Financiering niet gevonden.");
        response.EnsureSuccessStatusCode();

        var id = LeningdeelId.New();
        await producer.ProduceAsync(LeningdeelProjector.EventsTopic, id,
            new LeningdeelCreated(id, request.FinancieringId, request.Startdatum, request.LooptijdMaanden, request.RentevasteperiodeMaanden),
            cancellationToken: cancellationToken);
        return Results.Accepted($"/api/leningdelen/{id}", id);
    }
}

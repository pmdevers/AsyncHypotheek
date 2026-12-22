using AsyncHypotheek.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Features.Hypotheekgevers;

public static class CreateHypotheekgever
{
    public const string Route = "/";

    public record Request([Required] string Voornaam, [Required] string Achternaam);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromBody] Request request,
        CancellationToken cancellationToken)
    {
        var hypotheekgeverId = HypotheekgeverId.New();
        await producer.ProduceAsync(
            HypotheekgeverProjector.EventsTopic,
            hypotheekgeverId,
            new HypotheekgeverCreated(hypotheekgeverId, request.Voornaam.Trim(), request.Achternaam.Trim()),
            cancellationToken: cancellationToken);

        return Results.Accepted($"/hypotheekgevers/{hypotheekgeverId}", hypotheekgeverId);
    }
}

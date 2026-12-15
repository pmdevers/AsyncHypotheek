using AsyncHypotheek.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Features.Hypotheekgevers;

public static class CreateHypotheekgever
{
    public const string Route = "/";

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        CancellationToken cancellationToken)
    {
        var hypotheekgeverId = HypotheekgeverId.New();
        await producer.ProduceAsync(
            HypotheekgeverProjector.EventsTopic,
            hypotheekgeverId,
            new HypotheekgeverCreated(hypotheekgeverId),
            cancellationToken: cancellationToken);

        return Results.Accepted($"/hypotheekgevers/{hypotheekgeverId}", hypotheekgeverId);
    }
}

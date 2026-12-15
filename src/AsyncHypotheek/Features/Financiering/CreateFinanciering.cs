using AsyncHypotheek.Domain.Entities.Financiering;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Features.Financiering;

public static class CreateFinanciering
{
    public const string Route = "/";

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        CancellationToken cancellationToken)
    {
        var financieringId = FinancieringId.New();
        await producer.ProduceAsync(
            FinancieringProjector.EventsTopic,
            financieringId,
            new FinancieringCreated(financieringId),
            cancellationToken: cancellationToken);

        return Results.Accepted($"/api/financiering/{financieringId}", financieringId);
    }
}

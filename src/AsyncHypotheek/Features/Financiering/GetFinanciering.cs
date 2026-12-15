using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Domain.Entities.Financiering;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Financiering;

public static class GetFinanciering
{
    public const string Route = "/{financieringId}";

    public static async Task<IResult> HandleAsync(
        [FromServices] IUnitOfWork uow,
        [FromRoute] FinancieringId financieringId,
        CancellationToken cancellationToken)
    {
        var repository = uow.GetRepository<Domain.Entities.Financiering.Financiering, FinancieringId>();
        var financiering = await repository.TryFindAsync(financieringId, cancellationToken);
        return financiering is null
            ? Results.NotFound()
            : Results.Ok(financiering);
    }
}

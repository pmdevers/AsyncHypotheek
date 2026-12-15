using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Hypotheekgevers;

public static class GetHypotheekgever
{
    public const string Route = "/{hypotheekgeverId}";

    public static async Task<IResult> HandleAsync(
        [FromServices] IUnitOfWork uow,
        [FromRoute] HypotheekgeverId hypotheekgeverId,
        CancellationToken cancellationToken)
    {
        var repository = uow.GetRepository<Hypotheekgever, HypotheekgeverId>();
        var hypotheekgever = await repository.TryFindAsync(hypotheekgeverId, cancellationToken);
        return hypotheekgever is null
            ? Results.NotFound()
            : Results.Ok(hypotheekgever);
    }
}

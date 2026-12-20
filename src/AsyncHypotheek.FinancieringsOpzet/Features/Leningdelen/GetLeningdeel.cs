using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.FinancieringsOpzet.Domain;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.FinancieringsOpzet.Features.Leningdelen;

public static class GetLeningdeel
{
    public const string Route = "/{leningdeelId:guid}";

    public static async Task<IResult> HandleAsync([FromRoute] Guid leningdeelId, [FromServices] IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        var leningdeel = await unitOfWork.GetRepository<Leningdeel, Guid>().TryFindAsync(leningdeelId, cancellationToken);
        return leningdeel is null ? Results.NotFound() : Results.Ok(leningdeel);
    }
}

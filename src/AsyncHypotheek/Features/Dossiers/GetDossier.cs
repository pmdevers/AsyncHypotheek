using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Dossiers;

public static class GetDossier
{
    public const string Route = "/{dossierId:guid}";

    public static async Task<IResult> HandleAsync(
        [FromServices] IUnitOfWork uow,
        [FromRoute] Guid dossierId,
        CancellationToken cancellationToken)
    {
        var repository = uow.GetRepository<Dossier, Guid>();
        var dossier = await repository.TryFindAsync(dossierId, cancellationToken);

        return dossier is null
            ? Results.NotFound()
            : Results.Ok(dossier);
    }
}

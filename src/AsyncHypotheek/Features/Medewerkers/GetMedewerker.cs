using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Medewerkers;

public static class GetMedewerker
{
    public const string Route = "/{medewerkerId}";

    public static async Task<IResult> HandleAsync(
        [FromServices] IUnitOfWork uow,
        [FromRoute] MedewerkerId medewerkerId,
        CancellationToken cancellationToken)
    {
        var repository = uow.GetRepository<Medewerker, MedewerkerId>();
        var medewerker = await repository.TryFindAsync(medewerkerId, cancellationToken);
        return medewerker is null
            ? Results.NotFound()
            : Results.Ok(medewerker);
    }

}

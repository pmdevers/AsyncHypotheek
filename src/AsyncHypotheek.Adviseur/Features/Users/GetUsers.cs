using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Domain.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Adviseur.Features.Users;

public static class GetUsers
{
    public const string Route = "/{UserId}";

    public static async Task<IResult> HandleAsync([FromServices] IUnitOfWork unitOfWork, [FromRoute] string userId, CancellationToken cancellationToken)
    {
        var users = unitOfWork.GetRepository<User, string>();

        var user = await users.TryFindAsync(userId, cancellationToken);

        if (user is null)
        {
            return Results.NotFound();
        }
        return Results.Ok(user);
    }
}

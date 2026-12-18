using AsyncHypotheek.Klant.Domain.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Klant.Features.Users;

public static class GetUser
{
    public const string Route = "/{userId}";

    public static async Task<IResult> HandleAsync(
        [FromServices] IUnitOfWork unitOfWork,
        [FromRoute] string userId
        )
    {
        var repository = unitOfWork.GetRepository<User, string>();
        var user = await repository.TryFindAsync(userId);

        if (user is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(user);
    }
}

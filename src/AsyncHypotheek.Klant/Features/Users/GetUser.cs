using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Klant.Domain;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Klant.Features.Users;

public static class GetUser
{
    public const string Route = "/{userId}";

    public static async Task<IResult> HandleAsync(
        [FromServices] IUnitOfWork unitOfWork,
        [FromRoute] Email userId
        )
    {
        var repository = unitOfWork.GetRepository<User, Email>();
        var user = await repository.TryFindAsync(userId);

        if (user is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(new Response(user.UserId, user.Name));
    }

    public record Response(Email Email, string Name);
}

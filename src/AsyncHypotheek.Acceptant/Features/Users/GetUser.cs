using AsyncHypotheek.Acceptant.Domain;
using AsyncHypotheek.Acceptant.Domain.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Acceptant.Features.Users;

public static class GetUser
{
    public const string Route = "/{userId}";

    public static async Task<IResult> HandleAsync(
        [FromRoute] string userId,
        [FromServices] IUnitOfWork unitOfWork,
        CancellationToken cancellationToken)
    {
        var user = await unitOfWork.GetRepository<User, string>().TryFindAsync(userId, cancellationToken);
        return user is null ? Results.NotFound() : Results.Ok(user);
    }
}

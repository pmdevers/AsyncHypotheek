using AsyncHypotheek.Acceptant.Domain;
using AsyncHypotheek.Acceptant.Domain.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Acceptant.Features.Users;

public static class CreateUser
{
    public const string Route = "/";

    public sealed record Request(string UserId, string Name, string PasswordHash);

    public static async Task<IResult> HandleAsync(
        [FromBody] Request request,
        [FromServices] IUnitOfWork unitOfWork,
        CancellationToken cancellationToken)
    {
        unitOfWork.GetRepository<User, string>().Add(new User
        {
            UserId = request.UserId,
            Name = request.Name,
            PasswordHash = request.PasswordHash
        });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Results.Accepted($"/acceptant/api/users/{Uri.EscapeDataString(request.UserId)}");
    }
}

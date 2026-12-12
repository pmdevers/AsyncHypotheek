using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Users;

public static class GetUser
{
    public const string Route = "/{id}";

    public static async Task<IResult> HandleAsync(
        [FromServices] IAggregateStore<Email, User> aggregateStore,
        [FromRoute] Email id,
        CancellationToken cancellationToken)
    {
        var user = await aggregateStore.GetAsync(id, cancellationToken);
        if (user is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(new UserResponse(user.State.UserId, user.State.Name));
    }

    public record UserResponse(Email Id, string Name);
}

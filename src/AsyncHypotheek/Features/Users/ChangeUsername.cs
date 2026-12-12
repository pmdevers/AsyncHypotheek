using AsyncHypotheek.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;
using System.ComponentModel.DataAnnotations;

namespace AsyncHypotheek.Features.Users;

public static class ChangeUsername
{
    public const string Route = "/{userId}/change-username";

    public record Request([Required] string NewUsername);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromRoute] Email userId,
        [FromBody] Request request
        )
    {
        await producer.ProduceAsync(UserProjector.EventsTopic, userId, new UserNameChanged(request.NewUsername));
        return Results.Accepted($"/api/users/{userId}");
    }
}

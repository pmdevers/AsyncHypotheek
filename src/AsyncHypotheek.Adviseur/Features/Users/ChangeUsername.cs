using AsyncHypotheek.Adviseur.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;
using System.ComponentModel.DataAnnotations;

namespace AsyncHypotheek.Adviseur.Features.Users;

public static class ChangeUsername
{
    public const string Route = "/{userId}/change-username";
    public const string Topic = "user-events";

    public record Request([Required] string NewUsername);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromRoute] Email userId,
        [FromBody] Request request
        )
    {
        await producer.ProduceAsync(Topic, userId, new UserNameChanged(request.NewUsername));
        return Results.Accepted($"/api/users/{userId}");
    }
    public record UserNameChanged(string Name);
}

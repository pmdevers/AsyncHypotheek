using AsyncHypotheek.Domain.ValueObjects;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;
using System.ComponentModel.DataAnnotations;

namespace AsyncHypotheek.Features.Users;

public static class CreateUser
{
    public const string Route = "/";
    public record Request(Email UserId, string Name, [Required] string Password, [Required] string RepeatPassword);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromBody] Request request,
        CancellationToken cancellationToken)
    {
        if (request.Password != request.RepeatPassword)
        {
            return Results.BadRequest("Passwords do not match");
        }
        var hasher = new PasswordHasher<string>();
        var passwordHash = hasher.HashPassword(request.UserId, request.Password);
        var @event = new UserCreated(request.Name, passwordHash);

        await producer.ProduceAsync(
            topic: UserProjector.EventsTopic,
            key: request.UserId,
            value: @event,
            cancellationToken: cancellationToken);

        return Results.Accepted($"/api/users/{request.UserId}");
    }
}

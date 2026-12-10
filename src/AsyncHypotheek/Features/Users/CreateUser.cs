using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;
using System.ComponentModel.DataAnnotations;

namespace AsyncHypotheek.Features.Users;

public static class CreateUser
{
    public const string Route = "/";

    public record Request([Required] string Username, [Required] string Password, [Required] string RepeatPassword);

    public static async Task<IResult> Handle(
        [FromServices] IKafkaProducer producer,
        [FromBody] Request request
        )
    {
        if (!string.Equals(request.Password, request.RepeatPassword))
        {
            return Results.BadRequest("Password do not match");
        }
        var hasher = new PasswordHasher<object>();

        var userId = Guid.NewGuid();
        string hash = hasher.HashPassword(null, request.Password);

        await producer.ProduceAsync("user-events", userId, new CreateUserCommand(userId, request.Username, hash));

        return Results.Accepted(value: userId);
    }

    public record CreateUserCommand(Guid UserId, string Username, string Password);
}

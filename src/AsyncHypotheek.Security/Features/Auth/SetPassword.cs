using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MinimalKafka.Producing;
using System.ComponentModel.DataAnnotations;

namespace AsyncHypotheek.Security.Features.Auth;

/// <summary>Sets the password of an invited user with a single-use token; the projector applies the event.</summary>
public static class SetPassword
{
    public const string Route = "/password";

    public record Request([Required] string Token, [Required] string Password);

    public static async Task<IResult> HandleAsync(
        [FromBody] Request request,
        [FromServices] AppDbContext context,
        [FromServices] PasswordTokenService tokens,
        [FromServices] IPasswordHasher<User> hasher,
        [FromServices] IKafkaProducer producer,
        [FromServices] IOptions<AuthOptions> options,
        CancellationToken cancellationToken)
    {
        var invalid = TypedResults.Json(
            new ApiError(ErrorCodes.UitnodigingOngeldig, "De uitnodiging is ongeldig of verlopen."),
            statusCode: StatusCodes.Status400BadRequest);

        if (string.IsNullOrWhiteSpace(request.Token))
            return invalid;

        var row = await tokens.FindValidAsync(request.Token, cancellationToken);
        if (row is null)
            return invalid;

        if (string.IsNullOrEmpty(request.Password) || request.Password.Length < options.Value.MinimumPasswordLength)
            return TypedResults.Json(
                new ApiError(ErrorCodes.WachtwoordOngeldig,
                    $"Het wachtwoord moet minimaal {options.Value.MinimumPasswordLength} tekens bevatten."),
                statusCode: StatusCodes.Status400BadRequest);

        // The user may not be projected yet; the token stays valid so the caller can retry.
        var user = await context.Users.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == row.UserId, cancellationToken);
        if (user is null)
            return invalid;

        // Produce first: if marking the token fails the worst case is a retry with the same token.
        var hash = hasher.HashPassword(user, request.Password);
        await producer.ProduceAsync(UserProjector.EventsTopic, user.UserId, new UserPasswordChanged(hash),
            cancellationToken: cancellationToken);
        await tokens.ConsumeAsync(row, cancellationToken);

        return TypedResults.Accepted((string?)null);
    }
}

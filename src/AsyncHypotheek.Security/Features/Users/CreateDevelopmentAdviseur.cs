using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>Creates a ready-to-login Gebruiker with the Adviseur role for local Development only.</summary>
public static class CreateDevelopmentAdviseur
{
    public const string Route = "/development/adviseurs";

    public sealed record Request(string? Email, string? Password, string? Naam = null);
    public sealed record Response(Guid SubjectId, string Email);

    public static async Task<IResult> HandleAsync(
        [FromBody] Request? request,
        [FromServices] AppDbContext context,
        [FromServices] IPasswordHasher<User> hasher,
        [FromServices] IKafkaProducer producer,
        [FromServices] IOptions<AuthOptions> options,
        [FromServices] IHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
            return TypedResults.NotFound();

        if (request is null || !UserKey.TryParse(request.Email, null, out var key))
            return InvalidInput("email is verplicht en moet geldig zijn.");

        if (string.IsNullOrEmpty(request.Password)
            || request.Password.Length < options.Value.MinimumPasswordLength)
        {
            return InvalidInput(
                $"Het wachtwoord moet minimaal {options.Value.MinimumPasswordLength} tekens bevatten.");
        }

        if (await context.Users.AsNoTracking().AnyAsync(x => x.UserId == key, cancellationToken))
        {
            return TypedResults.Conflict(
                new ApiError("gebruiker_bestaat_al", "Er bestaat al een gebruiker met dit e-mailadres."));
        }

        var subjectId = Guid.NewGuid();
        var name = string.IsNullOrWhiteSpace(request.Naam)
            ? key.Email.Value[..key.Email.Value.IndexOf('@')]
            : request.Naam.Trim();
        var user = new User
        {
            UserId = key,
            SubjectId = subjectId,
            Name = name
        };
        var passwordHash = hasher.HashPassword(user, request.Password);

        await producer.ProduceAsync(
            UserProjector.EventsTopic,
            key,
            new UserCreated(subjectId, name, passwordHash, [Rol.Adviseur]),
            cancellationToken: cancellationToken);

        return TypedResults.Accepted(
            $"/auth/me",
            new Response(subjectId, key.Email.Value));
    }

    private static IResult InvalidInput(string message)
        => TypedResults.BadRequest(new ApiError("ongeldige_invoer", message));
}

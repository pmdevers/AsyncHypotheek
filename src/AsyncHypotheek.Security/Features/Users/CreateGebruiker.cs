using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>
/// Beheerder-only: creates a Gebruiker without password and invites them. There is no email delivery, so the
/// response carries the one-time link for the Beheerder to hand over.
/// </summary>
public static class CreateGebruiker
{
    public const string Route = "/";

    public sealed record Request(string? Email, string? Voornaam, string? Achternaam, Rol[]? Roles);
    public sealed record Response(Guid SubjectId, string Email, string InviteLink, DateTimeOffset ExpiresAt);

    public static async Task<IResult> HandleAsync(
        [FromBody] Request? request,
        HttpContext httpContext,
        [FromServices] AppDbContext context,
        [FromServices] PasswordTokenService tokens,
        [FromServices] IKafkaProducer producer,
        [FromServices] IOptions<AuthOptions> options,
        CancellationToken cancellationToken)
    {
        if (request is null || !UserKey.TryParse(request.Email, null, out var key))
            return GebruikerBeheer.InvalidInput("email is verplicht en moet geldig zijn.");
        if (string.IsNullOrWhiteSpace(request.Voornaam) || string.IsNullOrWhiteSpace(request.Achternaam))
            return GebruikerBeheer.InvalidInput("voornaam en achternaam zijn verplicht.");
        if (request.Roles is null || !RolSet.IsValid(request.Roles))
            return GebruikerBeheer.InvalidInput("Minimaal één geldige rol is verplicht.");

        // The user may exist, or may just have been created and not be projected yet.
        if (await context.Users.AsNoTracking().AnyAsync(x => x.UserId == key, cancellationToken)
            || await tokens.HasOutstandingAsync(key, cancellationToken))
        {
            return GebruikerBeheer.Error(StatusCodes.Status409Conflict, ErrorCodes.GebruikerBestaat,
                "Er bestaat al een gebruiker met dit e-mailadres; voeg de rol toe aan die gebruiker.");
        }

        var subjectId = Guid.NewGuid();
        var name = $"{request.Voornaam.Trim()} {request.Achternaam.Trim()}";
        var invite = tokens.Issue(key);

        // Same key: UserCreated is applied before UserInvited. Save the token row only after producing.
        await producer.ProduceAsync(UserProjector.EventsTopic, key,
            new UserCreated(subjectId, name, null, RolSet.Normalize(request.Roles)),
            cancellationToken: cancellationToken);
        await producer.ProduceAsync(UserProjector.EventsTopic, key,
            new UserInvited(invite.Token, invite.ExpiresAt), cancellationToken: cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return TypedResults.Json(
            new Response(subjectId, key.Email.Value, InviteLink(options.Value, invite.Token), invite.ExpiresAt),
            statusCode: StatusCodes.Status201Created);
    }

    public static string InviteLink(AuthOptions options, string token)
        => $"{options.InviteLinkPath}?token={Uri.EscapeDataString(token)}";
}

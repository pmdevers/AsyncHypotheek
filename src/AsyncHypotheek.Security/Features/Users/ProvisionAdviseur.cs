using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using MinimalKafka.Attributes;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>
/// Consumes the <c>medewerkers</c> state topic (owned by the Dossier service) and creates an
/// Adviseur <see cref="User"/> without password per Medewerker, followed by an invite.
/// </summary>
public static class ProvisionAdviseur
{
    public const string Topic = "medewerkers";

    public static async Task HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromServices] AppDbContext context,
        [FromServices] PasswordTokenService tokens,
        [FromServices] IHostEnvironment environment,
        [FromServices] ILogger<MedewerkerState> logger,
        [FromValue] MedewerkerState medewerker,
        CancellationToken cancellationToken)
    {
        if (!UserKey.TryParse($"{UserDomain.Adviseur}:{medewerker.Email}", null, out var key)
            || string.IsNullOrWhiteSpace(medewerker.Voornaam))
        {
            // Poison message: retrying cannot help.
            logger.MedewerkerSkipped(medewerker.Id);
            return;
        }

        // Duplicates and replays: the user exists, or an invite is already on its way.
        if (await context.Users.AsNoTracking().AnyAsync(x => x.UserId == key, cancellationToken)
            || await tokens.HasOutstandingAsync(key, cancellationToken))
            return;

        var name = $"{medewerker.Voornaam} {medewerker.Achternaam}".Trim();
        await producer.ProduceAsync(UserProjector.EventsTopic, key,
            new UserCreated(medewerker.Id, name, null), cancellationToken: cancellationToken);

        var invite = tokens.Issue(key);
        await producer.ProduceAsync(UserProjector.EventsTopic, key,
            new UserInvited(invite.Token, invite.ExpiresAt), cancellationToken: cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        if (environment.IsDevelopment())
            logger.InviteIssuedForDevelopment(key.ToString(), invite.Token);
        else
            logger.InviteIssued(medewerker.Id);
    }
}

/// <summary>The part of the Dossier service's Medewerker state that Security needs.</summary>
public sealed record MedewerkerState(Guid Id, string Voornaam, string Achternaam, string Email);

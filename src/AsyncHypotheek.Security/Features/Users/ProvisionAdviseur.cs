using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using MinimalKafka;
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
        [FromServices] ILogger<MedewerkerState> logger,
        [FromValue] MedewerkerState medewerker,
        KafkaContext kafkaContext,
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
        var headers = new KafkaHeaders();
        if (kafkaContext.Headers.Get("x-correlation-id") is { } correlationId)
            headers.Set("x-correlation-id", correlationId);
        await producer.ProduceAsync(UserProjector.EventsTopic, key,
            new UserCreated(medewerker.Id, name, null), headers: headers, cancellationToken: cancellationToken);

        var invite = tokens.Issue(key);
        await producer.ProduceAsync(UserProjector.EventsTopic, key,
            new UserInvited(invite.Token, invite.ExpiresAt), headers: headers, cancellationToken: cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        // The token is intentionally available only through the developer workflow read model;
        // it must not enter general application logs or traces.
        logger.InviteIssued(medewerker.Id);
    }
}

/// <summary>The part of the Dossier service's Medewerker state that Security needs.</summary>
public sealed record MedewerkerState(Guid Id, string Voornaam, string Achternaam, string Email);

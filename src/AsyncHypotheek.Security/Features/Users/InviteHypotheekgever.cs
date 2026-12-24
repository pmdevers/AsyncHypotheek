using System.Security.Cryptography;
using System.Text;
using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using Microsoft.EntityFrameworkCore;
using MinimalKafka;
using MinimalKafka.Attributes;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>
/// Handles <c>hypotheekgever-uitnodigingen</c> (ADR 0013): validates the request, finds or creates the Gebruiker,
/// makes sure they hold the Klant role (and only that role is ever granted), issues an invite token when the
/// Gebruiker has no password yet, publishes <c>user-rollen</c> via the state change, and emits the link event
/// <c>hypotheekgever-koppelingen</c>. Invalid requests are logged and skipped (no retry can fix them).
/// Delivery is at-least-once: a redelivery finds the Gebruiker, role and token and only repeats the link event,
/// which the receiving projector treats idempotently. A new Gebruiker gets a SubjectId derived from the email so
/// a redelivery or a concurrent duplicate cannot create a second identity.
/// </summary>
public static class InviteHypotheekgever
{
    public static Guid DeterministicSubjectId(UserKey key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("hypotheekgever-uitnodiging:" + key.Email.Value));
        return new Guid(hash.AsSpan(0, 16));
    }

    public static async Task HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromServices] AppDbContext context,
        [FromServices] PasswordTokenService tokens,
        [FromServices] ILogger<HypotheekgeverUitnodiging> logger,
        [FromValue] HypotheekgeverUitnodiging uitnodiging,
        KafkaContext kafkaContext,
        CancellationToken cancellationToken)
    {
        if (uitnodiging is null || uitnodiging.HypotheekgeverId == Guid.Empty)
        {
            logger.UitnodigingOvergeslagen(Guid.Empty, "geen HypotheekgeverId");
            return;
        }
        var id = uitnodiging.HypotheekgeverId;
        if (!UserKey.TryParse(uitnodiging.Email, null, out var key))
        {
            logger.UitnodigingOvergeslagen(id, "ongeldig e-mailadres");
            return;
        }
        if (string.IsNullOrWhiteSpace(uitnodiging.Voornaam))
        {
            logger.UitnodigingOvergeslagen(id, "voornaam ontbreekt");
            return;
        }

        var requester = await context.Users.AsNoTracking()
            .FirstOrDefaultAsync(x => x.SubjectId == uitnodiging.AdviseurId, cancellationToken);
        if (requester is null || requester.Gedeactiveerd || !requester.HasRol(Rol.Adviseur))
        {
            logger.UitnodigingOvergeslagen(id, "aanvrager is geen actieve Adviseur");
            return;
        }

        var headers = new KafkaHeaders();
        if (kafkaContext.Headers.Get("x-correlation-id") is { } correlationId)
            headers.Set("x-correlation-id", correlationId);

        var existing = await context.Users.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == key, cancellationToken);
        Guid subjectId;
        string outcome;
        if (existing is not null)
        {
            if (existing.IsSystem || existing.Gedeactiveerd)
            {
                logger.UitnodigingOvergeslagen(id, "bestaande gebruiker kan niet worden uitgenodigd");
                return;
            }

            subjectId = existing.SubjectId;
            outcome = "bestaand";
            if (!existing.HasRol(Rol.Klant))
            {
                var rollen = RolSet.Normalize([.. existing.Rollen, Rol.Klant]);
                await producer.ProduceAsync(UserProjector.EventsTopic, key,
                    new UserRolToegewezen(Rol.Klant, uitnodiging.AdviseurId), headers: headers, cancellationToken: cancellationToken);
                await producer.ProduceAsync(UserProjector.EventsTopic, key,
                    new RolesChanged(uitnodiging.AdviseurId, rollen, existing.Gedeactiveerd), headers: headers, cancellationToken: cancellationToken);
                outcome = "rol toegevoegd";
            }

            if (existing.PasswordHash is null && !await tokens.HasOutstandingAsync(key, cancellationToken))
            {
                var invite = tokens.Issue(key);
                await producer.ProduceAsync(UserProjector.EventsTopic, key,
                    new UserInvited(invite.Token, invite.ExpiresAt), headers: headers, cancellationToken: cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
            }
        }
        else
        {
            subjectId = DeterministicSubjectId(key);
            outcome = "aangemaakt";
            if (!await tokens.HasOutstandingAsync(key, cancellationToken))
            {
                var name = $"{uitnodiging.Voornaam.Trim()} {uitnodiging.Achternaam?.Trim()}".Trim();
                await producer.ProduceAsync(UserProjector.EventsTopic, key,
                    new UserCreated(subjectId, name, null, [Rol.Klant]), headers: headers, cancellationToken: cancellationToken);
                var invite = tokens.Issue(key);
                await producer.ProduceAsync(UserProjector.EventsTopic, key,
                    new UserInvited(invite.Token, invite.ExpiresAt), headers: headers, cancellationToken: cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
            }
            else
            {
                outcome = "onderweg";
            }
        }

        await producer.ProduceAsync(GebruikerTopics.HypotheekgeverKoppelingen, id,
            new HypotheekgeverKlantGekoppeld(id, subjectId), headers: headers, cancellationToken: cancellationToken);
        logger.UitnodigingVerwerkt(id, outcome);
    }
}

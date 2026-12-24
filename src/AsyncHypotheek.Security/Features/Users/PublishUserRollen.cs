using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using MinimalKafka;
using MinimalKafka.Attributes;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>
/// Publishes the compacted <c>user-rollen</c> snapshot (ADR 0013) from the projected <c>users</c> state topic:
/// one message per state change (create, role change, deactivate, reactivate), key <see cref="User.SubjectId"/>,
/// the full role set (empty when deactivated). One consumer reads the state topic sequentially, so snapshots of
/// one Gebruiker keep their order. Delivery is at-least-once: a redelivered state yields an identical snapshot,
/// which the compacted topic and the idempotent portal consumers absorb. Credentials never leave Security.
/// </summary>
public static class PublishUserRollen
{
    public static UserRollen ToSnapshot(User user)
    {
        var (voornaam, achternaam) = SplitName(user.Name.Value);
        return new UserRollen(
            user.SubjectId,
            user.Gedeactiveerd ? [] : [.. user.Rollen.Select(x => x.ToString())],
            user.UserId.Email.Value,
            voornaam,
            achternaam);
    }

    /// <summary>The Gebruiker has one display name; voornaam is the first word, achternaam the rest (may be empty).</summary>
    public static (string Voornaam, string Achternaam) SplitName(string name)
    {
        var parts = name.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length switch
        {
            0 => ("", ""),
            1 => (parts[0], ""),
            _ => (parts[0], parts[1]),
        };
    }

    public static async Task HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromValue] User user,
        KafkaContext kafkaContext,
        CancellationToken cancellationToken)
    {
        var headers = new KafkaHeaders();
        if (kafkaContext.Headers.Get("x-correlation-id") is { } correlationId)
            headers.Set("x-correlation-id", correlationId);

        await producer.ProduceAsync(GebruikerTopics.UserRollen, user.SubjectId, ToSnapshot(user),
            headers: headers, cancellationToken: cancellationToken);
    }
}

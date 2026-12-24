using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using MinimalKafka;
using MinimalKafka.Attributes;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Features.Hypotheekgevers;

/// <summary>
/// Consumes the link event of Security (<c>hypotheekgever-koppelingen</c>, ADR 0013) and turns it into
/// <see cref="KlantGekoppeld"/> on <c>hypotheekgever-events</c>, so <see cref="HypotheekgeverProjector"/> stays the single
/// writer of the Hypotheekgever. This service does not consume <c>user-rollen</c>. Invalid messages are logged and
/// skipped; duplicates are produced again and absorbed by the idempotent projector; a different existing link
/// ends up in <c>hypotheekgever-errors</c>.
/// </summary>
public static class LinkConsumer
{
    public const string Topic = GebruikerTopics.HypotheekgeverKoppelingen;

    public static async Task Handle(
        [FromServices] IKafkaProducer producer,
        [FromServices] ILogger<HypotheekgeverKlantGekoppeld> logger,
        [FromValue] HypotheekgeverKlantGekoppeld koppeling,
        KafkaContext context,
        CancellationToken cancellationToken)
    {
        if (koppeling is null || koppeling.HypotheekgeverId == Guid.Empty || koppeling.KlantSubjectId == Guid.Empty)
        {
            logger.LogWarning("Hypotheekgever link skipped: missing id.");
            return;
        }

        var id = HypotheekgeverId.From(koppeling.HypotheekgeverId);
        var headers = new KafkaHeaders();
        if (context.Headers.Get("x-correlation-id") is { } correlationId)
            headers.Set("x-correlation-id", correlationId);
        await producer.ProduceAsync(HypotheekgeverProjector.EventsTopic, id,
            new KlantGekoppeld(id, koppeling.KlantSubjectId), headers: headers, cancellationToken: cancellationToken);
    }
}

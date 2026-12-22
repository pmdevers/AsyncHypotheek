using System.Text.Json;
using AsyncHypotheek.Aanvragen.Infrastructure.Storage;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Aanvragen.Infrastructure.Kafka;

public sealed class OutboxRelay(IDbContextFactory<AanvragenDbContext> factory, IKafkaProducer producer, TimeProvider klok,
    AanvraagBerichtAuthenticatie authenticatie)
{
    public async Task<bool> PubliceerVolgendeAsync(CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var transactie = await db.Database.BeginTransactionAsync(ct);

        // Serialize relay workers while they hold a database transaction; the
        // oldest pending message is retried first if delivery was ambiguous.
        var heeftSlot = await db.Database.SqlQueryRaw<bool>(
            "SELECT pg_try_advisory_xact_lock(17428591) AS \"Value\"").SingleAsync(ct);
        if (!heeftSlot)
            return false;

        var bericht = await db.Outbox.Where(x => x.AfgeleverdOp == null).OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
        if (bericht is null)
            return false;

        // MinimalKafka passes raw strings directly to UTF-8. Match its Guid JSON key
        // encoding and send the stored payload verbatim, not a rebuilt dossier.
        var sleutel = JsonSerializer.Serialize(bericht.Sleutel);
        var headers = bericht.Topic is AanvraagTopics.Uitkomsten or AanvraagTopics.Financieringsverzoeken or AanvraagTopics.Dossiers
            ? authenticatie.Onderteken(bericht.Topic, sleutel, bericht.WaardeJson) : null;
        var resultaat = await producer.ProduceAsync(bericht.Topic, sleutel,
            bericht.WaardeJson, headers, cancellationToken: ct);
        if (resultaat.Status != PersistenceStatus.Persisted)
            throw new InvalidOperationException("Kafka heeft het outbox-bericht niet bevestigd.");

        bericht.AfgeleverdOp = klok.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await transactie.CommitAsync(ct);
        return true;
    }
}

internal sealed class OutboxWorker(OutboxRelay relay, ILogger<OutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!await relay.PubliceerVolgendeAsync(stoppingToken))
                    await Task.Delay(TimeSpan.FromMilliseconds(250), stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
#pragma warning disable S6667 // Exception details may include message or database data.
                logger.LogWarning("Outbox-publicatie wordt opnieuw geprobeerd ({Fouttype}).", ex.GetType().Name);
#pragma warning restore S6667
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}

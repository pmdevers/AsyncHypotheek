using AsyncHypotheek.FinancielePositie.Infrastructure.Storage;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using MinimalKafka.Producing;
using Npgsql;
using System.Text.Json;

namespace AsyncHypotheek.FinancielePositie.Features.Financieringen;

internal sealed class BevestigingenPubliceren(
    IServiceScopeFactory scopeFactory, IKafkaProducer producer, ILogger<BevestigingenPubliceren> logger,
    AanvraagBerichtAuthenticatie authenticatie)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!await PubliceerVolgendeAsync(stoppingToken))
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
            catch (Exception ex) when (ex is KafkaException or NpgsqlException or DbUpdateException)
            {
                // Provider messages may include stored data; log only the failure category.
#pragma warning disable S6667
                logger.LogWarning("Publicatie van een financieringsbevestiging niet voltooid ({FailureType}); opnieuw proberen.",
                    ex.GetType().Name);
#pragma warning restore S6667
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task<bool> PubliceerVolgendeAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // Lock only the selected row so replicas cannot publish it concurrently.
        var pending = await context.Dossierbindingen.FromSqlRaw("""
            SELECT * FROM dossierbindingen
            WHERE NOT gepubliceerd
            ORDER BY financiering_id
            LIMIT 1
            FOR UPDATE SKIP LOCKED
            """).ToListAsync(cancellationToken);
        if (pending.Count == 0)
            return false;

        var binding = pending[0];
        var sleutel = JsonSerializer.Serialize(binding.FinancieringId);
        var waarde = JsonSerializer.Serialize(binding.MaakBevestiging());
        var headers = authenticatie.Onderteken(AanvraagTopics.Financieringsbeelden, sleutel, waarde);
        var result = await producer.ProduceAsync(AanvraagTopics.Financieringsbeelden, sleutel,
            waarde, headers, cancellationToken: cancellationToken);
        if (result.Status != PersistenceStatus.Persisted)
        {
            logger.LogWarning("Kafka heeft de financieringsbevestiging niet bevestigd; opnieuw proberen.");
            return false;
        }

        binding.MarkeerGepubliceerd();
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}

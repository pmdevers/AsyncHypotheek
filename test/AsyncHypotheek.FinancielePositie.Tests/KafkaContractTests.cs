using AsyncHypotheek.FinancielePositie.Configuration;
using AsyncHypotheek.FinancielePositie.Infrastructure.Storage;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MinimalKafka;
using MinimalKafka.Producing;
using Npgsql;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AsyncHypotheek.FinancielePositie.Tests;

public class KafkaContractTests
{
    [Test]
    [Explicit]
    public async Task EenmaligeBindingBlijftNaPublicatiefoutEnHerstartBeschikbaar()
    {
        var kafka = Omgevingsvariabele("FP_TEST_KAFKA");
        var geheim = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var configuratie = new ConfigurationManager { [AanvraagBerichtAuthenticatie.FinanceKey] = geheim };
        var authenticatie = new AanvraagBerichtAuthenticatie(configuratie);
        var database = new NpgsqlConnectionStringBuilder(Omgevingsvariabele("FP_TEST_POSTGRES"))
        {
            Database = $"fp_test_{Guid.NewGuid():N}",
            Pooling = false
        }.ConnectionString;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var ct = timeout.Token;
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = kafka }).Build();
        await admin.CreateTopicsAsync(
        [
            new() { Name = AanvraagTopics.Financieringsverzoeken, NumPartitions = 1, ReplicationFactor = 1 },
            new() { Name = AanvraagTopics.Financieringsbeelden, NumPartitions = 1, ReplicationFactor = 1 }
        ], new() { RequestTimeout = TimeSpan.FromSeconds(10) });

        using var input = new ProducerBuilder<byte[], byte[]>(new ProducerConfig { BootstrapServers = kafka }).Build();
        using var output = new ConsumerBuilder<byte[], byte[]>(new ConsumerConfig
        {
            BootstrapServers = kafka,
            GroupId = $"fp-test-reader-{Guid.NewGuid():N}",
            EnableAutoCommit = false
        }).Build();
        output.Assign(new TopicPartitionOffset(AanvraagTopics.Financieringsbeelden, 0, Offset.Beginning));

        var geldig = DossierbindingTests.MaakVerzoek();
        try
        {
            var storing = new OnbeschikbareProducer();
            await using (var app = BouwService(kafka, database, geheim, storing))
            {
                await app.StartAsync(ct);
                await VerstuurAsync(geldig, Guid.NewGuid());
                await VerstuurAsync(geldig with { VerzoekId = Guid.NewGuid(), DossierId = Guid.NewGuid() }, ondertekend: false);
                await input.ProduceAsync(AanvraagTopics.Financieringsverzoeken,
                    new() { Key = JsonSerializer.SerializeToUtf8Bytes(geldig.FinancieringId), Value = [0xff] }, ct);
                await VerstuurAsync(geldig with { Opzet = geldig.Opzet with { TotaalTeFinancieren = new(201m, "EUR") } });
                var accepted = await VerstuurAsync(geldig);
                await storing.Poging.Task.WaitAsync(ct);
                await WachtOpCommitAsync(kafka, accepted.TopicPartitionOffset, ct);
                await app.StopAsync(ct);
            }

            await using (var app = BouwService(kafka, database, geheim))
            {
                await app.StartAsync(ct);
                var bericht = output.Consume(ct).Message;
                await Assert.That(JsonSerializer.Deserialize<Guid>(bericht.Key)).IsEqualTo(geldig.FinancieringId);
                var bevestiging = JsonSerializer.Deserialize<BevestigdeFinanciering>(bericht.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
                await Assert.That(bevestiging.DossierId).IsEqualTo(geldig.DossierId);
                await Assert.That(bevestiging.FinancieringId).IsEqualTo(geldig.FinancieringId);
                await Assert.That(bevestiging.Schemaversie).IsEqualTo(1);
                await Assert.That(bevestiging.Bronversie).IsEqualTo(1L);
                await Assert.That(bevestiging.Beschikbaar).IsTrue();
                await Assert.That(bevestiging.Beeld!.TotaalTeFinancieren.Bedrag).IsEqualTo(200m);

                await VerstuurAsync(geldig);
                await VerstuurAsync(geldig with { Opzet = DossierbindingTests.MaakVerzoek().Opzet });
                await VerstuurAsync(geldig with { VerzoekId = Guid.NewGuid(), DossierId = Guid.NewGuid() });
                await VerstuurAsync(DossierbindingTests.MaakVerzoek() with { VerzoekId = geldig.VerzoekId });

                // Last possible UUID: this row follows any earlier pending row in the relay.
                var sluitbericht = DossierbindingTests.MaakVerzoek() with { FinancieringId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff") };
                await VerstuurAsync(sluitbericht);
                await Assert.That(JsonSerializer.Deserialize<Guid>(output.Consume(ct).Message.Key))
                    .IsEqualTo(sluitbericht.FinancieringId);
                await app.StopAsync(ct);
            }
        }
        finally
        {
            await using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(database).Options);
            await context.Database.EnsureDeletedAsync();
        }

        Task<DeliveryResult<byte[], byte[]>> VerstuurAsync(FinancieringVoorDossier verzoek, Guid? sleutel = null,
            bool ondertekend = true)
        {
            var key = JsonSerializer.Serialize(sleutel ?? verzoek.FinancieringId);
            var value = JsonSerializer.Serialize(verzoek);
            var headers = new Headers();
            if (ondertekend)
                foreach (var header in authenticatie.Onderteken(AanvraagTopics.Financieringsverzoeken, key, value))
                    headers.Add(header.Key, Encoding.UTF8.GetBytes(header.Value ?? ""));
            return input.ProduceAsync(AanvraagTopics.Financieringsverzoeken, new()
            {
                Key = Encoding.UTF8.GetBytes(key),
                Value = Encoding.UTF8.GetBytes(value),
                Headers = headers
            }, ct);
        }
    }

    private static async Task WachtOpCommitAsync(string kafka, TopicPartitionOffset resultaat, CancellationToken ct)
    {
        using var reader = new ConsumerBuilder<byte[], byte[]>(new ConsumerConfig
        {
            BootstrapServers = kafka,
            GroupId = "financiele-positie-aanvragen",
            EnableAutoCommit = false
        }).Build();
        while (reader.Committed([resultaat.TopicPartition], TimeSpan.FromSeconds(5))[0].Offset <= resultaat.Offset)
            await Task.Delay(TimeSpan.FromMilliseconds(100), ct);
    }

    private static WebApplication BouwService(string kafka, string database, string geheim, IKafkaProducer? storing = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        builder.Configuration["Aanvragen:Enabled"] = "true";
        builder.Configuration["Aanvragen:InitializeDatabase"] = "true";
        builder.Configuration[AanvraagBerichtAuthenticatie.FinanceKey] = geheim;
        builder.Configuration["ConnectionStrings:financielepositiedb"] = database;
        builder.Configuration["ConnectionStrings:kafka"] = kafka;
        builder.Services.AddHealthChecks();
        builder.AddServiceConfigs();
        if (storing is not null)
            builder.Services.AddSingleton(storing);
        var app = builder.Build();
        app.UseAppMiddleware();
        return app;
    }

    private static string Omgevingsvariabele(string naam) =>
        Environment.GetEnvironmentVariable(naam) ?? throw new InvalidOperationException($"Set {naam} for this integration test.");

    private sealed class OnbeschikbareProducer : IKafkaProducer
    {
        public TaskCompletionSource Poging { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<DeliveryResult<byte[], byte[]>> ProduceAsync<TKey, TValue>(string topic, TKey key, TValue value,
            KafkaHeaders? headers = null, string? format = null, CancellationToken cancellationToken = default)
        {
            Poging.TrySetResult();
            return Task.FromException<DeliveryResult<byte[], byte[]>>(new KafkaException(new Error(ErrorCode.Local_MsgTimedOut)));
        }
    }
}

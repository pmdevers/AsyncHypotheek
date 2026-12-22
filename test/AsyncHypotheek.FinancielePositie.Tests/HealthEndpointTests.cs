using AsyncHypotheek.FinancielePositie.Configuration;
using AsyncHypotheek.FinancielePositie.Infrastructure.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Npgsql;
using System.Net;
using System.Net.Sockets;

namespace AsyncHypotheek.FinancielePositie.Tests;

public class HealthEndpointTests
{
    [Test]
    public async Task UitgeschakeldeAanvragenHebbenGeenDatabaseNodig()
    {
        await using var app = BouwService(database: null);
        using var client = await StartAsync(app);

        await ControleerProbesAsync(client, HttpStatusCode.OK);
    }

    [Test]
    public async Task OnbereikbareDatabaseMaaktServiceNietKlaarMaarWelLevend()
    {
        // Keep the port reserved without listening so no other service can bind to it.
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        var port = ((IPEndPoint)socket.LocalEndPoint!).Port;
        await using var app = BouwService($"Host=127.0.0.1;Port={port};Database=fp_test;Username=fp_test;Timeout=1");
        using var client = await StartAsync(app);

        await ControleerProbesAsync(client, HttpStatusCode.ServiceUnavailable);
    }

    [Test]
    [Explicit]
    public async Task DatabaseZonderDossierbindingentabelIsNietKlaarMaarLegeTabelWel()
    {
        var database = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("FP_TEST_POSTGRES")
            ?? throw new InvalidOperationException("Set FP_TEST_POSTGRES for this integration test."))
        {
            Database = $"fp_health_{Guid.NewGuid():N}",
            Pooling = false
        }.ConnectionString;

        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(database).Options);
        try
        {
            await db.Database.EnsureCreatedAsync();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dossierbindingen RENAME TO dossierbindingen_test");
            await using var app = BouwService(database);
            using var client = await StartAsync(app);
            await ControleerProbesAsync(client, HttpStatusCode.ServiceUnavailable);

            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dossierbindingen_test RENAME TO dossierbindingen");
            await ControleerProbesAsync(client, HttpStatusCode.OK);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static WebApplication BouwService(string? database)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        builder.Configuration["Aanvragen:Enabled"] = (database is not null).ToString();
        builder.Configuration["ConnectionStrings:financielepositiedb"] = database;
        builder.Configuration["ConnectionStrings:kafka"] = "127.0.0.1:1";
        builder.Configuration["Aanvragen:FinanceKey"] = Convert.ToBase64String(new byte[32]);
        builder.AddServiceDefaults().AddServiceConfigs();
        // Probe request handling after startup, independently of startup validation and Kafka workers.
        builder.Services.RemoveAll<IHostedService>();
        var app = builder.Build();
        app.UseAppMiddleware();
        app.MapDefaultEndpoints();
        return app;
    }

    private static async Task<HttpClient> StartAsync(WebApplication app)
    {
        await app.StartAsync();
        return new HttpClient { BaseAddress = new Uri(app.Urls.Single()), Timeout = TimeSpan.FromSeconds(10) };
    }

    private static async Task ControleerProbesAsync(HttpClient client, HttpStatusCode readiness)
    {
        await Assert.That(await StatusAsync("/ready")).IsEqualTo(readiness);
        await Assert.That(await StatusAsync("/startup")).IsEqualTo(readiness);
        await Assert.That(await StatusAsync("/health")).IsEqualTo(readiness);
        await Assert.That(await StatusAsync("/liveness")).IsEqualTo(HttpStatusCode.OK);

        async Task<HttpStatusCode> StatusAsync(string path)
        {
            using var response = await client.GetAsync(path);
            return response.StatusCode;
        }
    }
}

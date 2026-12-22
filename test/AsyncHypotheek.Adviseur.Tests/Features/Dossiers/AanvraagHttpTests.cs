using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Tests.Support;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using Confluent.Kafka;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using MinimalKafka;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Adviseur.Tests.Features.Dossiers;

public sealed class AanvraagHttpTests
{
    [Test]
    public async Task AanmakenAccepteertOnbekendeBronnenEnGeeftHetzelfdeOntvangstbewijsBijEenRetry()
    {
        await using var portal = await StartAsync(enabled: true);
        using var client = portal.Client();
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var invoer = new { regiseurId = Guid.NewGuid(), hypotheekgeverId = Guid.NewGuid(), actorId = Guid.NewGuid() };

        using var eerste = await client.PostAsJsonAsync("/api/dossiers", invoer);
        await Assert.That(eerste.StatusCode).IsEqualTo(HttpStatusCode.Accepted);
        var ontvangst = await eerste.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(eerste.Headers.Location?.OriginalString)
            .IsEqualTo($"/api/dossiers/{ontvangst.GetProperty("dossierId").GetGuid()}");
        var verzoekId = ontvangst.GetProperty("verzoekId").GetGuid();
        await Assert.That(verzoekId).IsNotEqualTo(Guid.Empty);

        using var retry = await client.PostAsJsonAsync("/api/dossiers", invoer);
        await Assert.That(retry.StatusCode).IsEqualTo(HttpStatusCode.Accepted);
        var opnieuw = await retry.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(opnieuw.GetProperty("verzoekId").GetGuid()).IsEqualTo(verzoekId);
        await Assert.That(retry.Headers.Location).IsEqualTo(eerste.Headers.Location);
    }

    [Test]
    public async Task AlleenDeVerzoekerKanEenAfwijzingLezenOokNaHerlevering()
    {
        await using var portal = await StartAsync(enabled: true);
        using var eigenaar = portal.Client();
        using var anoniem = portal.Client(signedIn: false);
        var dossierId = Guid.NewGuid();

        using var post = await eigenaar.PostAsJsonAsync($"/api/dossiers/{dossierId}/offerte-aanvragen",
            new { financieringId = Guid.NewGuid(), actorId = Guid.NewGuid() });
        await Assert.That(post.StatusCode).IsEqualTo(HttpStatusCode.Accepted);
        var ontvangst = await post.Content.ReadFromJsonAsync<JsonElement>();
        var verzoekId = ontvangst.GetProperty("verzoekId").GetGuid();
        var url = $"/api/dossiers/verzoeken/{verzoekId}";
        using var wachtend = await eigenaar.GetAsync(url);
        await Assert.That(wachtend.StatusCode).IsEqualTo(HttpStatusCode.NotFound);

        var verzoek = portal.App.Services.GetRequiredService<VerzoekTransport>().Verzoek!;
        var uitkomst = new DossierUitkomst(verzoek.VerzoekId, verzoek.DossierId, verzoek.ActorId,
            verzoek.Actie, false, "dossier_niet_gevonden");
        await using var scope = portal.App.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<DossierUitkomsten>();
        var authenticatie = scope.ServiceProvider.GetRequiredService<AanvraagBerichtAuthenticatie>();
        var key = JsonSerializer.Serialize(verzoekId);
        var value = JsonSerializer.Serialize(uitkomst);
        var headers = new Headers();
        await DossierUitkomsten.ConsumeAuthentiek(Bericht());
        using var zonderHandtekening = await eigenaar.GetAsync(url);
        await Assert.That(zonderHandtekening.StatusCode).IsEqualTo(HttpStatusCode.NotFound);

        foreach (var header in authenticatie.Onderteken(AanvraagTopics.Uitkomsten, key, value))
            headers.Add(header.Key, Encoding.UTF8.GetBytes(header.Value ?? ""));
        await DossierUitkomsten.ConsumeAuthentiek(Bericht());
        await DossierUitkomsten.ConsumeAuthentiek(Bericht());

        var resultaat = await eigenaar.GetFromJsonAsync<JsonElement>(url);
        await Assert.That(resultaat.GetProperty("geslaagd").GetBoolean()).IsFalse();
        await Assert.That(resultaat.GetProperty("code").GetString()).IsEqualTo("dossier_niet_gevonden");
        await Assert.That(resultaat.TryGetProperty("actorId", out _)).IsFalse();
        var anderVerzoek = uitkomst with { VerzoekId = Guid.NewGuid(), ActorId = Guid.NewGuid() };
        await DossierUitkomsten.Consume(store, anderVerzoek.VerzoekId, anderVerzoek, default);
        using var vreemd = await eigenaar.GetAsync($"/api/dossiers/verzoeken/{anderVerzoek.VerzoekId}");
        await Assert.That(vreemd.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        using var nietIngelogd = await anoniem.GetAsync(url);
        await Assert.That(nietIngelogd.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);

        KafkaContext Bericht() => new(new ConsumeResult<byte[], byte[]>
        {
            Topic = AanvraagTopics.Uitkomsten,
            Message = new() { Key = Encoding.UTF8.GetBytes(key), Value = Encoding.UTF8.GetBytes(value), Headers = headers }
        }, portal.App.Services.GetRequiredService<IKafkaProducer>(), scope.ServiceProvider, default);
    }

    [Test]
    [Arguments("regiseur")]
    [Arguments("financieringen")]
    [Arguments("financieringen/voorbereiden")]
    public async Task EenActieOpEenNogNietGeprojecteerdDossierWordtGeaccepteerd(string actie)
    {
        await using var portal = await StartAsync(enabled: true);
        using var client = portal.Client();
        var dossierId = Guid.NewGuid();
        var doel = Guid.NewGuid();
        var opzet = new Financieringsopzet(new(100_000, "EUR"),
            [new(Guid.NewGuid(), new(2027, 1, 1), 360, 120, new(100_000, "EUR"))]);

        using var antwoord = await client.PostAsJsonAsync($"/api/dossiers/{dossierId}/{actie}",
            new { regiseurId = doel, financieringId = doel, opzet });
        await Assert.That(antwoord.StatusCode).IsEqualTo(HttpStatusCode.Accepted);
        await Assert.That(antwoord.Headers.Location?.OriginalString).IsEqualTo($"/api/dossiers/{dossierId}");
        var ontvangst = await antwoord.Content.ReadFromJsonAsync<JsonElement>();
        var verzoekId = ontvangst.GetProperty("verzoekId").GetGuid();
        await Assert.That(verzoekId).IsNotEqualTo(Guid.Empty);
        if (actie == "regiseur")
            await Assert.That(ontvangst.GetProperty("regiseurId").GetGuid()).IsEqualTo(doel);
        else if (actie == "financieringen/voorbereiden")
        {
            var verzoek = portal.App.Services.GetRequiredService<VerzoekTransport>().Verzoek!;
            var uitkomst = new DossierUitkomst(verzoek.VerzoekId, verzoek.DossierId, verzoek.ActorId,
                verzoek.Actie, true, "financiering-aangevraagd", verzoek.FinancieringId);
            await using var scope = portal.App.Services.CreateAsyncScope();
            await DossierUitkomsten.Consume(scope.ServiceProvider.GetRequiredService<DossierUitkomsten>(),
                verzoekId, uitkomst, default);
            var resultaat = await client.GetFromJsonAsync<JsonElement>($"/api/dossiers/verzoeken/{verzoekId}");
            var financieringId = resultaat.GetProperty("financieringId").GetGuid();
            await Assert.That(financieringId).IsNotEqualTo(doel);
            await Assert.That(financieringId).IsEqualTo(verzoekId);
        }
    }

    [Test]
    public async Task NietBevestigdePublicatieGeeftGeenOntvangstbewijs()
    {
        await using var portal = await StartAsync(enabled: true, PersistenceStatus.PossiblyPersisted);
        using var client = portal.Client();
        using var response = await client.PostAsJsonAsync("/api/dossiers",
            new { regiseurId = Guid.NewGuid(), hypotheekgeverId = Guid.NewGuid() });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.ServiceUnavailable);
        var fout = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(fout.GetProperty("code").GetString()).IsEqualTo("verzoek_niet_bevestigd");
        await Assert.That(fout.TryGetProperty("verzoekId", out _)).IsFalse();
    }

    [Test]
    public async Task UitgeschakeldeModusMaptDeNieuweRoutesNiet()
    {
        await using var portal = await StartAsync(enabled: false);
        using var client = portal.Client();
        using var status = await client.GetAsync("/api/dossiers/aanvragen");
        using var resultaat = await client.GetAsync($"/api/dossiers/verzoeken/{Guid.NewGuid()}");
        using var actie = await client.PostAsJsonAsync($"/api/dossiers/{Guid.NewGuid()}/offerte-aanvragen",
            new { financieringId = Guid.NewGuid() });

        await Assert.That(status.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(resultaat.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(actie.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    private static async Task<Portal> StartAsync(bool enabled, PersistenceStatus levering = PersistenceStatus.Persisted)
    {
        var security = new TokenHarness();
        security.AddKey("portal");
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0));
        builder.Configuration["Aanvragen:Enabled"] = enabled.ToString();
        builder.Configuration[AanvraagBerichtAuthenticatie.PortalKey] =
            Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        builder.Configuration["Kafka:StartAtStartup"] = "false";
        builder.Services.AddAuthFeature(builder.Configuration);
        builder.Services.AddSingleton(security.Validator(security.Provider));
        builder.Services.AddDossiersFeature();
        builder.Services.AddDistributedMemoryCache();
        builder.Services.AddMinimalKafka(kafka => kafka.WithConfiguration(builder.Configuration.GetSection("Kafka")));
        builder.Services.AddSingleton(new VerzoekTransport(levering));
        builder.Services.AddSingleton<IKafkaProducer>(sp => sp.GetRequiredService<VerzoekTransport>());
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapDossiers(app.MapApi());
        await app.StartAsync();
        return new(app, security);
    }

    private sealed class VerzoekTransport(PersistenceStatus levering) : IKafkaProducer
    {
        public DossierVerzoek? Verzoek { get; private set; }

        public Task<DeliveryResult<byte[], byte[]>> ProduceAsync<TKey, TValue>(string topic, TKey key, TValue value,
            KafkaHeaders? headers = null, string? format = null, CancellationToken cancellationToken = default)
        {
            if (topic == AanvraagTopics.Verzoeken && value is string json && key is string sleutel
                && headers?.Contains(AanvraagBerichtAuthenticatie.HeaderName) == true
                && JsonSerializer.Deserialize<DossierVerzoek>(json) is { } verzoek
                && JsonSerializer.Deserialize<Guid>(sleutel) == verzoek.DossierId)
                Verzoek = verzoek;
            return Task.FromResult(new DeliveryResult<byte[], byte[]> { Status = levering });
        }
    }

    private sealed record Portal(WebApplication App, TokenHarness Security) : IAsyncDisposable
    {
        public HttpClient Client(bool signedIn = true)
        {
            var client = new HttpClient { BaseAddress = new Uri(App.Urls.Single()) };
            if (signedIn)
                client.DefaultRequestHeaders.Add("Cookie", $"{Security.Options.AccessCookieName}={Security.Issue("portal")}");
            return client;
        }

        public ValueTask DisposeAsync() => App.DisposeAsync();
    }
}

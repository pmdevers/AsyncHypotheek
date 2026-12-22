using System.IO.Pipelines;
using System.Text.Json;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Tests.Support;

namespace AsyncHypotheek.Adviseur.Tests.Features.Dossiers;

public class DossierStreamTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A running stream for one Regiseur, read frame by frame from the wire bytes.</summary>
    private sealed class Client : IAsyncDisposable
    {
        private readonly CancellationTokenSource _cts = new();
        private readonly StreamReader _reader;
        public Task Run { get; }
        public Guid Probe { get; } = Guid.NewGuid();

        public Client(DossierHarness h, Guid regiseur, TimeSpan lifetime, TimeSpan heartbeat)
        {
            var pipe = new Pipe();
            _reader = new StreamReader(pipe.Reader.AsStream());
            var writer = pipe.Writer.AsStream();
            Run = Task.Run(async () =>
            {
                try { await DossierStream.RunAsync(h.Channel, regiseur, lifetime, heartbeat, writer, _cts.Token); }
                finally { await pipe.Writer.CompleteAsync(); }
            });
        }

        /// <summary>Next frame (text up to the blank line), or null when the stream ended.</summary>
        public async Task<string?> NextFrameAsync()
        {
            var lines = new List<string>();
            while (true)
            {
                var line = await _reader.ReadLineAsync().WaitAsync(Timeout);
                if (line is null) return lines.Count == 0 ? null : string.Join("\n", lines);
                if (line.Length == 0) return string.Join("\n", lines);
                lines.Add(line);
            }
        }

        public async Task<DossierEvent> NextEventAsync()
        {
            while (true)
            {
                var frame = await NextFrameAsync() ?? throw new InvalidOperationException("stream ended");
                if (frame.StartsWith(':'))
                    continue;
                var e = ParseEvent(frame);
                if (e.DossierId != Probe) // leftovers of the connect probe
                    return e;
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _cts.CancelAsync();
            await Run.WaitAsync(Timeout);
        }
    }

    private static DossierEvent ParseEvent(string frame)
    {
        var data = frame.Split('\n').Single(x => x.StartsWith("data: ")).Substring("data: ".Length);
        return JsonSerializer.Deserialize<DossierEvent>(data, DossierStream.Json)!;
    }

    /// <summary>Waits until the stream's subscription is live (probe events are filtered out of the tests' view).</summary>
    private static async Task<Client> ConnectAsync(DossierHarness h, Guid regiseur, TimeSpan? lifetime = null, TimeSpan? heartbeat = null)
    {
        var client = new Client(h, regiseur, lifetime ?? TimeSpan.FromMinutes(5), heartbeat ?? TimeSpan.FromMinutes(5));
        await client.NextFrameAsync(); // ": connected"
        var probe = client.Probe;
        var deadline = DateTime.UtcNow + Timeout;
        var seen = Task.Run(async () =>
        {
            while (true)
            {
                var frame = await client.NextFrameAsync();
                if (frame is not null && !frame.StartsWith(':') && ParseEvent(frame).DossierId == probe)
                    return;
            }
        });
        while (!seen.IsCompleted && DateTime.UtcNow < deadline)
        {
            await h.Channel.PublishAsync(DossierWijziging.Verwijderd(regiseur, probe, 0), default);
            await Task.Delay(10);
        }
        await seen.WaitAsync(Timeout);
        return client;
    }

    [Test]
    public async Task OnlyEventsOfTheCallersRegiseurAreStreamed()
    {
        using var h = new DossierHarness();
        var other = Guid.NewGuid();
        await using var client = await ConnectAsync(h, h.Me);

        await h.Dossier("2026-000001", regiseur: other);
        await h.Dossier("2026-000002");

        var e = await client.NextEventAsync();
        await Assert.That(e.Type).IsEqualTo("bijgewerkt");
        await Assert.That(e.Dossier!.Dossiernummer).IsEqualTo("2026-000002");
    }

    [Test]
    public async Task EachWriteCarriesAHigherVersie()
    {
        using var h = new DossierHarness();
        var id = Guid.NewGuid();
        await using var client = await ConnectAsync(h, h.Me);

        await h.Dossier("2026-000001", id: id, financieringen: 1);
        await h.Dossier("2026-000001", id: id, financieringen: 2, offerte: true);

        var first = await client.NextEventAsync();
        var second = await client.NextEventAsync();
        await Assert.That(second.Versie).IsGreaterThan(first.Versie);
        await Assert.That(second.Dossier!.Versie).IsEqualTo(second.Versie);
        await Assert.That(second.Dossier.Status).IsEqualTo("OfferteAangevraagd");
        await Assert.That(second.Dossier.AantalFinancieringen).IsEqualTo(2);
    }

    [Test]
    public async Task WijzigRegiseurRemovesFromTheOldAndAddsToTheNewRegiseur()
    {
        using var h = new DossierHarness();
        var nieuw = Guid.NewGuid();
        var id = Guid.NewGuid();
        await h.Dossier("2026-000001", id: id);
        await using var oud = await ConnectAsync(h, h.Me);
        await using var nieuwClient = await ConnectAsync(h, nieuw);

        await h.Dossier("2026-000001", id: id, regiseur: nieuw);

        var removed = await oud.NextEventAsync();
        var added = await nieuwClient.NextEventAsync();
        await Assert.That(removed.Type).IsEqualTo("verwijderd");
        await Assert.That(removed.DossierId).IsEqualTo(id);
        await Assert.That(removed.Dossier).IsNull();
        await Assert.That(added.Type).IsEqualTo("bijgewerkt");
        await Assert.That(added.Dossier!.DossierId).IsEqualTo(id);
        await Assert.That(removed.Versie).IsEqualTo(added.Versie);
    }

    [Test]
    public async Task RegiseurIdIsNeverPartOfTheWireFormat()
    {
        using var h = new DossierHarness();
        await using var client = await ConnectAsync(h, h.Me);
        await h.Dossier("2026-000001");

        var frame = await client.NextFrameAsync();
        await Assert.That(frame!).Contains("event: dossier");
        await Assert.That(frame!.ToLowerInvariant()).DoesNotContain("regiseurid");
    }

    [Test]
    public async Task NameRefreshesArePublishedWithAHigherVersie()
    {
        using var h = new DossierHarness();
        var gever = Guid.NewGuid();
        await h.Dossier("2026-000001", hypotheekgever: gever);
        await using var client = await ConnectAsync(h, h.Me);

        await h.Gever(gever, "Jan", "Jansen");

        var e = await client.NextEventAsync();
        await Assert.That(e.Dossier!.HypotheekgeverNaam).IsEqualTo("Jan Jansen");
        await Assert.That(e.Versie).IsEqualTo(2);
    }

    [Test]
    public async Task HeartbeatCommentsAreSentWhileIdle()
    {
        using var h = new DossierHarness();
        await using var client = new Client(h, h.Me, TimeSpan.FromMinutes(5), TimeSpan.FromMilliseconds(50));

        await Assert.That(await client.NextFrameAsync()).IsEqualTo(": connected");
        await Assert.That(await client.NextFrameAsync()).IsEqualTo(": heartbeat");
    }

    [Test]
    public async Task StreamEndsWhenTheTokenLifetimeIsOver()
    {
        using var h = new DossierHarness();
        var client = new Client(h, h.Me, TimeSpan.FromMilliseconds(200), TimeSpan.FromMinutes(5));

        await client.Run.WaitAsync(Timeout);
        await Assert.That(client.Run.IsCompletedSuccessfully).IsTrue();
    }

    [Test]
    public async Task AnAlreadyExpiredTokenEndsTheStreamImmediately()
    {
        using var h = new DossierHarness();
        var client = new Client(h, h.Me, TimeSpan.FromSeconds(-5), TimeSpan.FromMinutes(5));

        await client.Run.WaitAsync(Timeout);
        await Assert.That(client.Run.IsCompletedSuccessfully).IsTrue();
    }
}

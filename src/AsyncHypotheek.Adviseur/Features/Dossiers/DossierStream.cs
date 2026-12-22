using System.Text;
using System.Text.Json;
using AsyncHypotheek.Features.Channels;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

/// <summary>
/// Writes the SSE stream of one Regiseur: only events addressed to <c>regiseurId</c>, a heartbeat comment
/// every <c>heartbeat</c>, and a clean end when the JWT expires. Wire format per event:
/// <c>id: {guid}\nevent: dossier\ndata: {json}\n\n</c>; heartbeat: <c>: heartbeat\n\n</c>.
/// </summary>
public static class DossierStream
{
    public const string EventName = "dossier";
    public static readonly TimeSpan DefaultHeartbeat = TimeSpan.FromSeconds(20);
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task RunAsync(
        EventChannel<DossierWijziging> channel, Guid regiseurId, TimeSpan lifetime, TimeSpan heartbeat,
        Stream output, CancellationToken cancellationToken)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(lifetime < TimeSpan.Zero ? TimeSpan.Zero : lifetime);
        var token = cts.Token;
        var gate = new SemaphoreSlim(1, 1);

        async Task WriteAsync(string frame)
        {
            await gate.WaitAsync(token);
            try
            {
                await output.WriteAsync(Encoding.UTF8.GetBytes(frame), token);
                await output.FlushAsync(token);
            }
            finally { gate.Release(); }
        }

        try
        {
            // Opens the response immediately so the client sees `open` and starts its refetch.
            await WriteAsync(": connected\n\n");

            var heartbeats = Task.Run(async () =>
            {
                using var timer = new PeriodicTimer(heartbeat);
                while (await timer.WaitForNextTickAsync(token))
                    await WriteAsync(": heartbeat\n\n");
            }, token);

            var events = Task.Run(async () =>
            {
                await foreach (var message in channel.Subscribe(token))
                {
                    if (message.Payload.RegiseurId != regiseurId)
                        continue;
                    var data = JsonSerializer.Serialize(DossierEvent.From(message.Payload), Json);
                    await WriteAsync($"id: {message.EventId}\nevent: {EventName}\ndata: {data}\n\n");
                }
            }, token);

            await Task.WhenAny(heartbeats, events);
            await cts.CancelAsync();
            try { await Task.WhenAll(heartbeats, events); } catch (OperationCanceledException) { }
        }
        catch (OperationCanceledException)
        {
            // Token expiry or client disconnect: the normal way a stream ends.
        }
    }
}

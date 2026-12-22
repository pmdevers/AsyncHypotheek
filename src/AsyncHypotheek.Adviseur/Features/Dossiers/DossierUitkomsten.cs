using System.Text.Json;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using MinimalKafka;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

public sealed class DossierUitkomsten(IDistributedCache cache)
{
    public const string Route = "/verzoeken/{verzoekId:guid}";

    public static async Task<IResult> GetAsync(Guid verzoekId, HttpContext http,
        [FromServices] IRegiseurContext regiseur, [FromServices] DossierUitkomsten uitkomsten,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl = "no-store";
        var uitkomst = await uitkomsten.VindAsync(regiseur.MedewerkerId, verzoekId, cancellationToken);
        return uitkomst is null ? TypedResults.NotFound() : TypedResults.Ok(uitkomst);
    }

    public static Task ConsumeAuthentiek(KafkaContext bericht)
    {
        if (!bericht.RequestServices.GetRequiredService<AanvraagBerichtAuthenticatie>().IsAuthentiek(bericht))
            return Task.CompletedTask;
        try
        {
            return Consume(bericht.RequestServices.GetRequiredService<DossierUitkomsten>(),
                JsonSerializer.Deserialize<Guid>(bericht.Key!), JsonSerializer.Deserialize<DossierUitkomst>(bericht.Value!),
                bericht.CancellationToken);
        }
        catch (JsonException)
        {
            return Task.CompletedTask;
        }
    }

    public static Task Consume(
        [MinimalKafka.Attributes.FromServices] DossierUitkomsten uitkomsten,
        [MinimalKafka.Attributes.FromKey] Guid verzoekId,
        [MinimalKafka.Attributes.FromValue] DossierUitkomst? uitkomst,
        CancellationToken cancellationToken)
    {
        if (uitkomst is null || uitkomst.ActorId == Guid.Empty || verzoekId == Guid.Empty || verzoekId != uitkomst.VerzoekId
            || uitkomst.DossierId == Guid.Empty || !Enum.IsDefined(uitkomst.Actie))
            return Task.CompletedTask;

        var code = uitkomst.Code is { Length: > 0 and <= 64 } && uitkomst.Code.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-')
            ? uitkomst.Code : "onbekende_uitkomst";
        var resultaat = new Resultaat(uitkomst.VerzoekId, uitkomst.DossierId, uitkomst.Actie, uitkomst.Geslaagd,
            code, uitkomst.Geslaagd ? uitkomst.FinancieringId : null, uitkomst.Geslaagd ? uitkomst.IngediendOp : null);

        // Final outcomes are immutable on the source topic; writing the same value again is safe.
        // Keep no request data or actor profile in the projection. The owner is part of the cache key.
        return uitkomsten.CacheWriteAsync(uitkomst.ActorId, resultaat, cancellationToken);
    }

    public async Task<Resultaat?> VindAsync(Guid actor, Guid verzoekId, CancellationToken cancellationToken)
    {
        var json = await cache.GetStringAsync(Sleutel(actor, verzoekId), cancellationToken);
        return json is null ? null : JsonSerializer.Deserialize<Resultaat>(json);
    }

    private Task CacheWriteAsync(Guid actor, Resultaat resultaat, CancellationToken cancellationToken)
        => cache.SetStringAsync(Sleutel(actor, resultaat.VerzoekId), JsonSerializer.Serialize(resultaat), cancellationToken);

    private static string Sleutel(Guid actor, Guid verzoekId) => $"dossier-uitkomst:{actor:N}:{verzoekId:N}";

    public sealed record Resultaat(Guid VerzoekId, Guid DossierId, DossierActie Actie, bool Geslaagd,
        string Code, Guid? FinancieringId, DateTimeOffset? IngediendOp);
}

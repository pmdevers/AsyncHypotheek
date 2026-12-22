using System.Text.Json;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using MinimalKafka;

namespace AsyncHypotheek.Aanvragen.Features.Dossiers;

internal static class DossierTopics
{
    private const string Medewerkers = "medewerkers";
    private const string Hypotheekgevers = "hypotheekgevers";
    private static readonly JsonSerializerOptions Leesopties = new() { PropertyNameCaseInsensitive = true };

    public static void Map(WebApplication app)
    {
        app.MapTopic(AanvraagTopics.Verzoeken, VerwerkVerzoekAsync);
        app.MapTopic(AanvraagTopics.Financieringsbeelden, VerwerkFinancieringAsync);
        app.MapTopic(Medewerkers, VerwerkMedewerkerAsync);
        app.MapTopic(Hypotheekgevers, VerwerkHypotheekgeverAsync);
    }

    private static async Task VerwerkVerzoekAsync(KafkaContext context)
    {
        if (!IsAuthentiek(context) || Lees<DossierVerzoek>(context.Value) is not { } verzoek || verzoek.VerzoekId == Guid.Empty
            || verzoek.DossierId == Guid.Empty || verzoek.DossierId != LeesSleutel(context))
        {
            MeldOngeldig(context);
            return;
        }
        await context.RequestServices.GetRequiredService<DossierVerwerking>().VerwerkAsync(verzoek, context.CancellationToken);
    }

    private static async Task VerwerkFinancieringAsync(KafkaContext context)
    {
        if (!IsAuthentiek(context) || Lees<Financieringsenvelop>(context.Value) is not { } bron || bron.FinancieringId == Guid.Empty
            || bron.FinancieringId != LeesSleutel(context) || bron.Bronversie < 1)
        {
            MeldOngeldig(context);
            return;
        }

        Financieringsbeeld? beeld = null;
        if (bron is { Schemaversie: 1, Beschikbaar: true, Beeld: { } json })
        {
            try { beeld = json.Deserialize<Financieringsbeeld>(Leesopties); }
            catch (JsonException) { MeldOngeldig(context); }
        }

        await context.RequestServices.GetRequiredService<Bronprojecties>().VerwerkFinancieringAsync(
            new(bron.Schemaversie, bron.Bronversie, bron.DossierId, bron.FinancieringId, bron.Beschikbaar, beeld),
            context.CancellationToken);
    }

    private static async Task VerwerkMedewerkerAsync(KafkaContext context)
    {
        var id = LeesSleutel(context);
        if (id == Guid.Empty)
        {
            MeldOngeldig(context);
            return;
        }
        var bron = Lees<MedewerkerStand>(context.Value);
        if (context.Value is not null && bron?.Id != id)
        {
            MeldOngeldig(context);
            bron = null;
        }

        await context.RequestServices.GetRequiredService<Bronprojecties>()
            .VerwerkMedewerkerAsync(id, bron, context.Partition, context.Offset, context.CancellationToken);
    }

    private static async Task VerwerkHypotheekgeverAsync(KafkaContext context)
    {
        var id = LeesSleutel(context);
        if (id == Guid.Empty)
        {
            MeldOngeldig(context);
            return;
        }
        var bron = Lees<HypotheekgeverStand>(context.Value);
        if (context.Value is not null && bron?.Id != id)
        {
            MeldOngeldig(context);
            bron = null;
        }

        await context.RequestServices.GetRequiredService<Bronprojecties>()
            .VerwerkHypotheekgeverAsync(id, bron, context.Partition, context.Offset, context.CancellationToken);
    }

    private static Guid LeesSleutel(KafkaContext context)
    {
        if (context.Key is not { } key)
            return Guid.Empty;

        return Guid.TryParse(key, out var id) ? id : Lees<Guid>(key);
    }

    private static T? Lees<T>(byte[]? waarde)
    {
        if (waarde is null)
            return default;
        try { return JsonSerializer.Deserialize<T>(waarde, Leesopties); }
        catch (JsonException) { return default; }
    }

    private static void MeldOngeldig(KafkaContext context)
        => context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DossierTopics))
            .LogWarning("Ongeldig Kafka-bericht op {Topic} partitie {Partitie} offset {Offset}.",
                context.Topic, context.Partition, context.Offset);

    private static bool IsAuthentiek(KafkaContext context)
        => context.RequestServices.GetRequiredService<AanvraagBerichtAuthenticatie>().IsAuthentiek(context);

    private sealed record Financieringsenvelop(int Schemaversie, long Bronversie, Guid DossierId,
        Guid FinancieringId, bool Beschikbaar, JsonElement? Beeld);
}

using AsyncHypotheek.FinancielePositie.Domain;
using AsyncHypotheek.FinancielePositie.Infrastructure.Storage;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using MinimalKafka;
using MinimalKafka.Serialization;
using System.Text.Json;

namespace AsyncHypotheek.FinancielePositie.Features.Financieringen;

public sealed class Consumer(AppDbContext context, IKafkaSerializerRegistry serializers, ILogger<Consumer> logger,
    AanvraagBerichtAuthenticatie authenticatie)
{
    public async Task HandleAsync(KafkaContext bericht)
    {
        var binding = await LeesBindingAsync(bericht);
        if (binding is null)
        {
            logger.LogWarning("Financieringsverzoek afgewezen op partitie {Partition}, offset {Offset}.",
                bericht.Partition, bericht.Offset);
            return;
        }

        if (await context.VoegEenmaligToeAsync(binding, bericht.CancellationToken) == 0)
        {
            logger.LogDebug("Financieringsverzoek reeds verwerkt of conflicteert met bestaande binding op partitie {Partition}, offset {Offset}.",
                bericht.Partition, bericht.Offset);
        }
    }

    private async Task<Dossierbinding?> LeesBindingAsync(KafkaContext bericht)
    {
        if (!authenticatie.IsAuthentiek(bericht))
            return null;

        var serializer = serializers.Get(MessageFormats.Json);
        try
        {
            var sleutel = await serializer.DeserializeAsync(bericht.Key!, typeof(Guid), bericht.Topic,
                bericht.Headers, bericht.CancellationToken);
            var verzoek = await serializer.DeserializeAsync(bericht.Value!, typeof(FinancieringVoorDossier),
                bericht.Topic, bericht.Headers, bericht.CancellationToken);
            return sleutel is Guid id ? Dossierbinding.ProbeerVastTeLeggen(id, verzoek as FinancieringVoorDossier) : null;
        }
        catch (JsonException)
        {
            // Invalid contents are permanent; do not log the payload or the deserializer exception.
            return null;
        }
    }
}

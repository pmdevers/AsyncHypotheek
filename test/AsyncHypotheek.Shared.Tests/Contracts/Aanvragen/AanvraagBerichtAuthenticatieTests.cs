using System.Security.Cryptography;
using System.Text;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using MinimalKafka;

namespace AsyncHypotheek.Shared.Tests.Contracts.Aanvragen;

public class AanvraagBerichtAuthenticatieTests
{
    [Test]
    public async Task AlleenDeOngewijzigdeCombinatieVanTopicSleutelEnInhoudIsAuthentiek()
    {
        var config = new ConfigurationManager
        {
            [AanvraagBerichtAuthenticatie.PortalKey] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            [AanvraagBerichtAuthenticatie.FinanceKey] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        };
        var authenticatie = new AanvraagBerichtAuthenticatie(config);
        const string sleutel = "\"b11b0969-fbd9-43b6-bdbe-c8bf5f96fb37\"";
        const string waarde = """{"Actie":4}""";
        var headers = new Headers();
        foreach (var header in authenticatie.Onderteken(AanvraagTopics.Verzoeken, sleutel, waarde))
            headers.Add(header.Key, Encoding.UTF8.GetBytes(header.Value ?? ""));

        await Assert.That(Controle(AanvraagTopics.Verzoeken, sleutel, waarde, headers)).IsTrue();
        await Assert.That(Controle(AanvraagTopics.Verzoeken, sleutel, waarde, [])).IsFalse();
        await Assert.That(Controle(AanvraagTopics.Uitkomsten, sleutel, waarde, headers)).IsFalse();
        await Assert.That(Controle(AanvraagTopics.Verzoeken, "\"other\"", waarde, headers)).IsFalse();
        await Assert.That(Controle(AanvraagTopics.Verzoeken, sleutel, """{"Actie":2}""", headers)).IsFalse();

        bool Controle(string topic, string key, string value, Headers bewijs)
            => authenticatie.IsAuthentiek(new KafkaContext(new ConsumeResult<byte[], byte[]>
            {
                Topic = topic,
                Message = new() { Key = Encoding.UTF8.GetBytes(key), Value = Encoding.UTF8.GetBytes(value), Headers = bewijs }
            }, null!, null!, default));
    }
}

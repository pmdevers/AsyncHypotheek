using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using MinimalKafka;

namespace AsyncHypotheek.Shared.Contracts.Aanvragen;

public sealed class AanvraagBerichtAuthenticatie(IConfiguration configuration)
{
    public const string PortalKey = "Aanvragen:PortalKey";
    public const string FinanceKey = "Aanvragen:FinanceKey";
    public const string HeaderName = "aanvraag-auth-v1";

    public void VereisSleutel(string instelling) => _ = Sleutel(instelling);

    public KafkaHeaders Onderteken(string topic, string sleutel, string waarde)
    {
        var headers = new KafkaHeaders();
        headers.Add(HeaderName, Convert.ToHexString(Mac(topic, Encoding.UTF8.GetBytes(sleutel), Encoding.UTF8.GetBytes(waarde))));
        return headers;
    }

    public bool IsAuthentiek(KafkaContext bericht)
    {
        if (bericht.Key is null || bericht.Value is null
            || bericht.Headers.Get(HeaderName) is not { Length: 64 } code)
            return false;

        Span<byte> ontvangen = stackalloc byte[32];
        if (Convert.FromHexString(code, ontvangen, out _, out _) != System.Buffers.OperationStatus.Done)
            return false;

        return CryptographicOperations.FixedTimeEquals(ontvangen, Mac(bericht.Topic, bericht.Key, bericht.Value));
    }

    private byte[] Mac(string topic, byte[] sleutel, byte[] waarde)
    {
        var instelling = topic switch
        {
            AanvraagTopics.Verzoeken or AanvraagTopics.Uitkomsten or AanvraagTopics.Dossiers => PortalKey,
            AanvraagTopics.Financieringsverzoeken or AanvraagTopics.Financieringsbeelden => FinanceKey,
            _ => throw new ArgumentOutOfRangeException(nameof(topic))
        };
        using var mac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, Sleutel(instelling));
        mac.AppendData(Encoding.UTF8.GetBytes(topic));
        Span<byte> grens = stackalloc byte[5];
        grens[0] = 0;
        BinaryPrimitives.WriteInt32BigEndian(grens[1..], sleutel.Length);
        mac.AppendData(grens);
        mac.AppendData(sleutel);
        mac.AppendData(waarde);
        return mac.GetHashAndReset();
    }

    private byte[] Sleutel(string instelling)
    {
        if (configuration[instelling] is { } waarde)
        {
            Span<byte> buffer = stackalloc byte[32];
            if (Convert.TryFromBase64String(waarde, buffer, out var lengte) && lengte == buffer.Length)
                return buffer.ToArray();
        }

        throw new InvalidOperationException($"{instelling} vereist 32 willekeurige bytes in Base64.");
    }
}

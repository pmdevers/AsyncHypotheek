using System.Text.Json;
using MinimalKafka;

namespace AsyncHypotheek.Shared.Contracts.Gebruikers;

/// <summary>Tolerant reading of a <c>user-rollen</c> message: malformed input yields null, never an exception (poison message).</summary>
public static class UserRollenBericht
{
    private static readonly JsonSerializerOptions Leesopties = new() { PropertyNameCaseInsensitive = true };

    /// <summary>The Kafka key as Guid (plain or JSON-quoted), or null when absent or not a Guid.</summary>
    public static Guid? LeesSleutel(byte[]? sleutel)
    {
        if (sleutel is null)
            return null;
        try
        {
            var tekst = System.Text.Encoding.UTF8.GetString(sleutel).Trim().Trim('"');
            return Guid.TryParse(tekst, out var id) ? id : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    public static UserRollen? LeesWaarde(byte[]? waarde)
    {
        if (waarde is null || waarde.Length == 0)
            return null;
        try
        {
            return JsonSerializer.Deserialize<UserRollen>(waarde, Leesopties);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static UserRollen? Lees(KafkaContext context) => LeesWaarde(context.Value);
}

using System.Text.Json.Serialization;

namespace AsyncHypotheek.Security.Domain;

/// <summary>The domain a <see cref="User"/> belongs to, fixed at creation.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UserDomain
{
    /// <summary>A Medewerker; the subject is the MedewerkerId.</summary>
    Adviseur = 1,

    /// <summary>A Hypotheekgever.</summary>
    Klant = 2,
}

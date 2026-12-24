using System.Text.Json.Serialization;

namespace AsyncHypotheek.Security.Domain;

/// <summary>
/// The fixed set of roles a Gebruiker can hold. A new role is a code change plus an ADR (ADR 0013).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Rol
{
    Klant = 1,
    Adviseur = 2,
    Acceptant = 3,
    Beheerder = 4,
}

/// <summary>The portal a login is meant for; the user must hold the portal's <see cref="Rol"/>.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Portal
{
    Klant = 1,
    Adviseur = 2,
    Acceptant = 3,
    Beheer = 4,
}

public static class PortalExtensions
{
    /// <summary>The role a user needs to log in to the portal (<c>beheer</c> requires Beheerder).</summary>
    public static Rol RequiredRol(this Portal portal) => portal switch
    {
        Portal.Klant => Rol.Klant,
        Portal.Adviseur => Rol.Adviseur,
        Portal.Acceptant => Rol.Acceptant,
        Portal.Beheer => Rol.Beheerder,
        _ => throw new ArgumentOutOfRangeException(nameof(portal), portal, "Unknown portal."),
    };
}

/// <summary>Helpers for role sets: distinct, defined and in a stable order.</summary>
public static class RolSet
{
    public static Rol[] Normalize(IEnumerable<Rol> roles)
        => [.. roles.Distinct().Order()];

    public static bool IsValid(IEnumerable<Rol> roles)
    {
        var list = roles.ToList();
        return list.Count > 0 && list.All(Enum.IsDefined);
    }

    public static string ToText(IEnumerable<Rol> roles)
        => string.Join(',', Normalize(roles));

    public static Rol[] Parse(string text)
        => Normalize(text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => Enum.Parse<Rol>(x)));
}

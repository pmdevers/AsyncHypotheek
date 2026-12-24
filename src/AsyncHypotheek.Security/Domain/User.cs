using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Security.Domain;

/// <summary>A Gebruiker: one per normalized email, holding one or more <see cref="Rol"/>s.</summary>
public record class User
{
    public UserKey UserId { get; set; }

    /// <summary>Token subject (<c>sub</c>); the same value is used by every portal as the Gebruiker's id.</summary>
    public Guid SubjectId { get; set; }
    public NonEmptyString Name { get; set; } = default!;

    /// <summary>Null until the invited user sets a password.</summary>
    public string? PasswordHash { get; set; }

    /// <summary>The roles held; never empty for a projected user. Sorted and distinct.</summary>
    public Rol[] Rollen { get; set; } = [];

    /// <summary>A deactivated Gebruiker cannot log in or refresh a session; roles are kept.</summary>
    public bool Gedeactiveerd { get; set; }

    /// <summary>The Hoofdbeheerder: read-only (roles unchangeable, not deactivatable), set from configuration.</summary>
    public bool IsSystem { get; set; }

    public UserStatus Status => Gedeactiveerd
        ? UserStatus.Gedeactiveerd
        : PasswordHash is null ? UserStatus.Uitgenodigd : UserStatus.Actief;

    public bool HasRol(Rol rol) => Rollen.Contains(rol);
}

public enum UserStatus
{
    /// <summary>Created and invited, no password set yet.</summary>
    Uitgenodigd = 1,

    /// <summary>Has a password and can log in.</summary>
    Actief = 2,

    /// <summary>Deactivated by a Beheerder; cannot log in.</summary>
    Gedeactiveerd = 3,
}

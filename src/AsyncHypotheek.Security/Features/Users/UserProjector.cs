using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Security.Features.Users;

[AggregateProjector<UserKey, User>]
public partial class UserProjector
{
    public const string EventsTopic = "user-events";
    public const string StateTopic = "users";
    public const string ErrorTopic = "user-errors";

    public static ApplyResults<User> Apply(UserKey key, User? current, UserCreated @event)
    {
        if (current is not null)
            return ApplyResults<User>.Fail("User already exists.");

        if (@event.Roles is null || !RolSet.IsValid(@event.Roles))
            return ApplyResults<User>.Fail("A user needs at least one valid role.");

        return new User()
        {
            UserId = key,
            SubjectId = @event.SubjectId,
            Name = @event.Name,
            PasswordHash = @event.PasswordHash,
            Rollen = RolSet.Normalize(@event.Roles),
            IsSystem = @event.IsSystem,
        };
    }

    public static ApplyResults<User> Apply(User? current, UserInvited @event)
    {
        // The invite token itself is kept hashed in PasswordTokens; the user state does not change.
        if (current is null)
        {
            return ApplyResults<User>.Fail("User does not exist.");
        }

        return current;
    }

    public static ApplyResults<User> Apply(User? current, UserNameChanged @event)
    {
        if (current is null)
        {
            return ApplyResults<User>.Fail("User does not exist.");
        }

        return current with
        {
            Name = @event.Name
        };
    }

    public static ApplyResults<User> Apply(User? current, UserPasswordChanged @event)
    {
        if (current is null)
        {
            return ApplyResults<User>.Fail("User does not exist.");
        }

        return current with
        {
            PasswordHash = @event.PasswordHash
        };
    }

    /// <summary>Idempotent: assigning a role that is already held changes nothing.</summary>
    public static ApplyResults<User> Apply(User? current, UserRolToegewezen @event)
    {
        if (current is null)
            return ApplyResults<User>.Fail("User does not exist.");
        if (current.IsSystem)
            return ApplyResults<User>.Fail("The system user is read-only.");
        if (!Enum.IsDefined(@event.Rol))
            return ApplyResults<User>.Fail("Unknown role.");
        if (current.HasRol(@event.Rol))
            return current;

        return current with { Rollen = RolSet.Normalize([.. current.Rollen, @event.Rol]) };
    }

    /// <summary>Idempotent; the last remaining role can never be removed.</summary>
    public static ApplyResults<User> Apply(User? current, UserRolVerwijderd @event)
    {
        if (current is null)
            return ApplyResults<User>.Fail("User does not exist.");
        if (current.IsSystem)
            return ApplyResults<User>.Fail("The system user is read-only.");
        if (!current.HasRol(@event.Rol))
            return current;
        if (current.Rollen.Length == 1)
            return ApplyResults<User>.Fail("At least one role must remain.");

        return current with { Rollen = [.. current.Rollen.Where(x => x != @event.Rol)] };
    }

    public static ApplyResults<User> Apply(User? current, UserDeactivated @event)
    {
        if (current is null)
            return ApplyResults<User>.Fail("User does not exist.");
        if (current.IsSystem)
            return ApplyResults<User>.Fail("The system user is read-only.");

        return current with { Gedeactiveerd = true };
    }

    public static ApplyResults<User> Apply(User? current, UserReactivated @event)
    {
        if (current is null)
            return ApplyResults<User>.Fail("User does not exist.");

        return current with { Gedeactiveerd = false };
    }

    /// <summary>Audit event: no state change; the state was changed by the event(s) before it.</summary>
    public static ApplyResults<User> Apply(User? current, RolesChanged @event)
    {
        if (current is null)
            return ApplyResults<User>.Fail("User does not exist.");

        return current;
    }
}

public sealed record UserCreated(Guid SubjectId, string Name, string? PasswordHash, Rol[] Roles, bool IsSystem = false);

/// <summary>Single-use token to set the first password (or later reset it); valid until <paramref name="ExpiresAt"/>.</summary>
public sealed record UserInvited(string Token, DateTimeOffset ExpiresAt);
public sealed record UserNameChanged(string Name);
public sealed record UserPasswordChanged(string PasswordHash);

/// <summary>A Beheerder assigned <paramref name="Rol"/>; <paramref name="SubjectId"/> is the acting Beheerder.</summary>
public sealed record UserRolToegewezen(Rol Rol, Guid SubjectId);

/// <summary>A Beheerder removed <paramref name="Rol"/>; <paramref name="SubjectId"/> is the acting Beheerder.</summary>
public sealed record UserRolVerwijderd(Rol Rol, Guid SubjectId);

public sealed record UserDeactivated(Guid SubjectId);
public sealed record UserReactivated(Guid SubjectId);

/// <summary>
/// Audit summary after every role change or (de)activation by <paramref name="SubjectId"/> (the acting
/// Beheerder): the resulting role set and status. Also the trigger for the later <c>user-rollen</c> snapshot.
/// </summary>
public sealed record RolesChanged(Guid SubjectId, Rol[] Rollen, bool Gedeactiveerd);

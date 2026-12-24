using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Infrastructure.Storage;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>
/// Beheerder-only commands on an existing Gebruiker: assign or remove a role, deactivate or reactivate.
/// Each command validates against the projected user, produces the state event plus a
/// <see cref="RolesChanged"/> audit event (acting Beheerder) on <c>user-events</c> and answers 202: the
/// projector applies the change asynchronously and enforces the same rules (last role, system user).
/// </summary>
public static class ChangeRollen
{
    public const string RolRoute = "/{subjectId:guid}/rollen/{rol}";
    public const string DeactivateRoute = "/{subjectId:guid}/deactiveren";
    public const string ReactivateRoute = "/{subjectId:guid}/activeren";

    public static async Task<IResult> AssignAsync(
        [FromRoute] Guid subjectId,
        [FromRoute] string rol,
        HttpContext httpContext,
        [FromServices] AppDbContext context,
        [FromServices] IKafkaProducer producer,
        CancellationToken cancellationToken)
    {
        if (!GebruikerBeheer.TryParseRol(rol, out var parsed))
            return GebruikerBeheer.InvalidInput("Onbekende rol.");

        var actor = RequireBeheerder.GetBeheerder(httpContext);
        var (target, error) = await GebruikerBeheer.ResolveTargetAsync(context, subjectId, actor, cancellationToken);
        if (error is not null)
            return error;

        // Idempotent: nothing to do when the role is already held.
        if (target!.HasRol(parsed))
            return TypedResults.Accepted((string?)null);

        await producer.ProduceAsync(UserProjector.EventsTopic, target.UserId,
            new UserRolToegewezen(parsed, actor.SubjectId), cancellationToken: cancellationToken);
        await producer.ProduceAsync(UserProjector.EventsTopic, target.UserId,
            new RolesChanged(actor.SubjectId, RolSet.Normalize([.. target.Rollen, parsed]), target.Gedeactiveerd),
            cancellationToken: cancellationToken);
        return TypedResults.Accepted((string?)null);
    }

    public static async Task<IResult> RemoveAsync(
        [FromRoute] Guid subjectId,
        [FromRoute] string rol,
        HttpContext httpContext,
        [FromServices] AppDbContext context,
        [FromServices] SessionService sessions,
        [FromServices] IKafkaProducer producer,
        CancellationToken cancellationToken)
    {
        if (!GebruikerBeheer.TryParseRol(rol, out var parsed))
            return GebruikerBeheer.InvalidInput("Onbekende rol.");

        var actor = RequireBeheerder.GetBeheerder(httpContext);
        var (target, error) = await GebruikerBeheer.ResolveTargetAsync(context, subjectId, actor, cancellationToken);
        if (error is not null)
            return error;

        if (!target!.HasRol(parsed))
            return TypedResults.Accepted((string?)null);

        if (target.Rollen.Length == 1)
            return GebruikerBeheer.Error(StatusCodes.Status409Conflict, ErrorCodes.LaatsteRol,
                "Een gebruiker houdt minimaal één rol.");

        var remaining = target.Rollen.Where(x => x != parsed).ToArray();
        await producer.ProduceAsync(UserProjector.EventsTopic, target.UserId,
            new UserRolVerwijderd(parsed, actor.SubjectId), cancellationToken: cancellationToken);
        await producer.ProduceAsync(UserProjector.EventsTopic, target.UserId,
            new RolesChanged(actor.SubjectId, remaining, target.Gedeactiveerd), cancellationToken: cancellationToken);

        // Sessions carry the old roles; end them so the user logs in again with the current ones.
        await sessions.RevokeUserSessionsAsync(target.UserId, cancellationToken);
        return TypedResults.Accepted((string?)null);
    }

    public static async Task<IResult> DeactivateAsync(
        [FromRoute] Guid subjectId,
        HttpContext httpContext,
        [FromServices] AppDbContext context,
        [FromServices] SessionService sessions,
        [FromServices] IKafkaProducer producer,
        CancellationToken cancellationToken)
    {
        var actor = RequireBeheerder.GetBeheerder(httpContext);
        var (target, error) = await GebruikerBeheer.ResolveTargetAsync(context, subjectId, actor, cancellationToken);
        if (error is not null)
            return error;

        if (target!.Gedeactiveerd)
            return TypedResults.Accepted((string?)null);

        await producer.ProduceAsync(UserProjector.EventsTopic, target.UserId,
            new UserDeactivated(actor.SubjectId), cancellationToken: cancellationToken);
        await producer.ProduceAsync(UserProjector.EventsTopic, target.UserId,
            new RolesChanged(actor.SubjectId, target.Rollen, Gedeactiveerd: true), cancellationToken: cancellationToken);

        await sessions.RevokeUserSessionsAsync(target.UserId, cancellationToken);
        return TypedResults.Accepted((string?)null);
    }

    public static async Task<IResult> ReactivateAsync(
        [FromRoute] Guid subjectId,
        HttpContext httpContext,
        [FromServices] AppDbContext context,
        [FromServices] IKafkaProducer producer,
        CancellationToken cancellationToken)
    {
        var actor = RequireBeheerder.GetBeheerder(httpContext);
        var (target, error) = await GebruikerBeheer.ResolveTargetAsync(context, subjectId, actor, cancellationToken);
        if (error is not null)
            return error;

        if (!target!.Gedeactiveerd)
            return TypedResults.Accepted((string?)null);

        await producer.ProduceAsync(UserProjector.EventsTopic, target.UserId,
            new UserReactivated(actor.SubjectId), cancellationToken: cancellationToken);
        await producer.ProduceAsync(UserProjector.EventsTopic, target.UserId,
            new RolesChanged(actor.SubjectId, target.Rollen, Gedeactiveerd: false), cancellationToken: cancellationToken);
        return TypedResults.Accepted((string?)null);
    }
}

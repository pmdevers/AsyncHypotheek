using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>Beheerder-only: issues a new invite link and invalidates all older tokens of the Gebruiker.</summary>
public static class ReissueInvite
{
    public const string Route = "/{subjectId:guid}/uitnodiging";

    public sealed record Response(Guid SubjectId, string Email, string InviteLink, DateTimeOffset ExpiresAt);

    public static async Task<IResult> HandleAsync(
        [FromRoute] Guid subjectId,
        HttpContext httpContext,
        [FromServices] AppDbContext context,
        [FromServices] PasswordTokenService tokens,
        [FromServices] IKafkaProducer producer,
        [FromServices] IOptions<AuthOptions> options,
        CancellationToken cancellationToken)
    {
        var actor = RequireBeheerder.GetBeheerder(httpContext);
        var (target, error) = await GebruikerBeheer.ResolveTargetAsync(context, subjectId, actor, cancellationToken);
        if (error is not null)
            return error;

        await tokens.InvalidateOutstandingAsync(target!.UserId, cancellationToken);
        var invite = tokens.Issue(target.UserId);

        await producer.ProduceAsync(UserProjector.EventsTopic, target.UserId,
            new UserInvited(invite.Token, invite.ExpiresAt), cancellationToken: cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(new Response(
            target.SubjectId, target.UserId.Email.Value,
            CreateGebruiker.InviteLink(options.Value, invite.Token), invite.ExpiresAt));
    }
}

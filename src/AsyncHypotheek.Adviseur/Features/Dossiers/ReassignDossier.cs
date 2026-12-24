using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Profielen;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

/// <summary>
/// Local declaration of the event on <c>dossier-events</c> (key: <see cref="DossierId"/>). The main API's
/// <c>WijzigRegiseur(RegiseurId RegiseurId)</c> is the wire contract: JSON property <c>RegiseurId</c>
/// (PascalCase, the new Regiseur's SubjectId as GUID string).
/// </summary>
public sealed record WijzigRegiseur(RegiseurId RegiseurId);

/// <summary>
/// <c>POST /api/dossiers/{id}/regiseur</c> (decision ticket #29, build ticket #30): the current Regiseur may hand a
/// Dossier over; when the current Regiseur is inactive any active Adviseur may take it over (ADR 0013). The new Regiseur
/// must be an active Adviseur (422). Any other Dossier is indistinguishable from an unknown one (404). Produces
/// <see cref="WijzigRegiseur"/> and answers 202; the read model moves the row asynchronously and the realtime
/// stream sends <c>verwijderd</c> to the old Regiseur. Produce is at-least-once; the event is idempotent (last write wins).
/// </summary>
public static class ReassignDossier
{
    public const string Route = "/{dossierId:guid}/regiseur";

    public sealed record Request(Guid? RegiseurId);

    public sealed record Response(Guid DossierId, Guid RegiseurId);

    public static async Task<IResult> HandleAsync(
        [FromRoute] Guid dossierId,
        [FromServices] IKafkaProducer producer,
        [FromServices] DossierQueries dossiers,
        [FromServices] AdviseurProfielen profielen,
        [FromServices] AsyncHypotheek.Adviseur.Features.Auth.IRegiseurContext ik,
        [FromBody] Request? request,
        CancellationToken cancellationToken)
    {
        // Ownership first: DossierQueries carries the mandatory RegiseurId predicate (foreign == unknown).
        var dossier = await dossiers.FindVoorOvernameAsync(dossierId, cancellationToken);
        if (dossier is null || (dossier.RegiseurId != ik.RegiseurId && !await profielen.IsActiefAsync(ik.RegiseurId, cancellationToken)))
            return TypedResults.NotFound(new ApiError(DossierErrorCodes.DossierNietGevonden, "Dossier niet gevonden."));

        if (request?.RegiseurId is not { } regiseurId || regiseurId == Guid.Empty)
            return TypedResults.BadRequest(new ApiError(DossierErrorCodes.OngeldigeInvoer, "regiseurId is verplicht."));

        if (await RegiseurControle.ValideerAsync(profielen, regiseurId, cancellationToken) is { } afgewezen)
            return afgewezen;

        await producer.ProduceAsync(
            CreateDossier.EventsTopic,
            DossierId.From(dossierId),
            new WijzigRegiseur(RegiseurId.From(regiseurId)),
            cancellationToken: cancellationToken);

        return TypedResults.Accepted($"/api/dossiers/{dossierId}", new Response(dossierId, regiseurId));
    }
}

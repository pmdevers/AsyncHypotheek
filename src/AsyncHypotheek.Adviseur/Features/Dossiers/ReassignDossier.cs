using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Medewerkers;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

/// <summary>
/// Local declaration of the event on <c>dossier-events</c> (key: <see cref="DossierId"/>). The main API's
/// <c>WijzigRegiseur(MedewerkerId MedewerkerId)</c> is the wire contract, so the JSON property is
/// <c>MedewerkerId</c> (PascalCase, id as GUID string) even though it names the new Regiseur.
/// </summary>
public sealed record WijzigRegiseur(MedewerkerId MedewerkerId);

/// <summary>
/// <c>POST /api/dossiers/{id}/regiseur</c> (decision ticket #29, build ticket #30): only the current Regiseur may
/// hand a Dossier over. A Dossier that is not the caller's is indistinguishable from an unknown one (404). Produces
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
        [FromServices] MedewerkerQueries medewerkers,
        [FromBody] Request? request,
        CancellationToken cancellationToken)
    {
        // Ownership first: DossierQueries carries the mandatory RegiseurId predicate (foreign == unknown).
        if (await dossiers.FindAsync(dossierId, cancellationToken) is null)
            return TypedResults.NotFound(new ApiError(DossierErrorCodes.DossierNietGevonden, "Dossier niet gevonden."));

        if (request?.RegiseurId is not { } regiseurId || regiseurId == Guid.Empty)
            return TypedResults.BadRequest(new ApiError(DossierErrorCodes.OngeldigeInvoer, "regiseurId is verplicht."));

        if (!await medewerkers.BestaatAsync(regiseurId, cancellationToken))
            return TypedResults.BadRequest(new ApiError(DossierErrorCodes.RegiseurOnbekend, "Onbekende Regiseur."));

        await producer.ProduceAsync(
            CreateDossier.EventsTopic,
            DossierId.From(dossierId),
            new WijzigRegiseur(MedewerkerId.From(regiseurId)),
            cancellationToken: cancellationToken);

        return TypedResults.Accepted($"/api/dossiers/{dossierId}", new Response(dossierId, regiseurId));
    }
}

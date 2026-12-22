using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Hypotheekgevers;
using AsyncHypotheek.Adviseur.Features.Medewerkers;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

/// <summary>
/// Local declaration of the event on <c>dossier-events</c> (key: <see cref="DossierId"/>). Property names and
/// order are the wire contract (PascalCase JSON); the Dossier service assigns the Dossiernummer when it projects it.
/// </summary>
public sealed record DossierCreated(MedewerkerId RegiseurId, DateTimeOffset AangemaaktOp, HypotheekgeverId HypotheekgeverId);

/// <summary>
/// <c>POST /api/dossiers</c>: produces <see cref="DossierCreated"/> and answers 202. The Dossier reaches the
/// read model asynchronously; the client polls <c>GET /api/dossiers/{id}</c>. Any existing Medewerker may be Regiseur.
/// </summary>
public static class CreateDossier
{
    public const string Route = "/";
    public const string EventsTopic = "dossier-events";
    private const string AmsterdamZone = "Europe/Amsterdam";

    public sealed record Request(Guid? RegiseurId, Guid? HypotheekgeverId);

    public sealed record Response(Guid DossierId);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromServices] MedewerkerQueries medewerkers,
        [FromServices] HypotheekgeverQueries hypotheekgevers,
        [FromServices] TimeProvider time,
        [FromBody] Request? request,
        CancellationToken cancellationToken)
    {
        if (request?.RegiseurId is not { } regiseurId || regiseurId == Guid.Empty
            || request.HypotheekgeverId is not { } hypotheekgeverId || hypotheekgeverId == Guid.Empty)
            return TypedResults.BadRequest(new ApiError(DossierErrorCodes.OngeldigeInvoer, "regiseurId en hypotheekgeverId zijn verplicht."));

        if (!await medewerkers.BestaatAsync(regiseurId, cancellationToken))
            return TypedResults.BadRequest(new ApiError(DossierErrorCodes.RegiseurOnbekend, "Onbekende Regiseur."));

        if (!await hypotheekgevers.BestaatAsync(hypotheekgeverId, cancellationToken))
            return TypedResults.BadRequest(new ApiError(DossierErrorCodes.HypotheekgeverOnbekend, "Onbekende Hypotheekgever."));

        var dossierId = DossierId.New();
        await producer.ProduceAsync(
            EventsTopic,
            dossierId,
            new DossierCreated(MedewerkerId.From(regiseurId), Nu(time), HypotheekgeverId.From(hypotheekgeverId)),
            cancellationToken: cancellationToken);

        return TypedResults.Accepted($"/api/dossiers/{dossierId}", new Response(dossierId));
    }

    /// <summary>Now in Europe/Amsterdam (the offset drives the year in the Dossiernummer); UTC if the zone is unavailable.</summary>
    internal static DateTimeOffset Nu(TimeProvider time)
    {
        var utc = time.GetUtcNow();
        try
        {
            return TimeZoneInfo.ConvertTime(utc, TimeZoneInfo.FindSystemTimeZoneById(AmsterdamZone));
        }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return utc;
        }
    }
}

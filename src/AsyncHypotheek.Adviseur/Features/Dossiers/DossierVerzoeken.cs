using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Profielen;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using Confluent.Kafka;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

public sealed class DossierVerzoeken(IKafkaProducer producer, IRegiseurContext regiseur, DossierUitkomsten uitkomsten,
    AanvraagBerichtAuthenticatie authenticatie)
{
    public const string EnabledKey = "Aanvragen:Enabled";
    public const string IdempotencyHeader = "Idempotency-Key";
    public const string OfferteRoute = "/{dossierId:guid}/offerte-aanvragen";
    public const string KoppelRoute = "/{dossierId:guid}/financieringen";
    public const string VoorbereidRoute = KoppelRoute + "/voorbereiden";
    public const string BeschikbaarRoute = "/aanvragen";

    public static async Task<IResult> Aanmaken(
        [FromServices] DossierVerzoeken verzoeken,
        [FromServices] AdviseurProfielen profielen,
        [FromHeader(Name = IdempotencyHeader)] string? sleutel,
        [FromBody] CreateDossier.Request? request,
        CancellationToken cancellationToken)
    {
        if (request is not { RegiseurId: { } regiseurId, HypotheekgeverId: { } hypotheekgeverId }
            || regiseurId == Guid.Empty || hypotheekgeverId == Guid.Empty)
            return OngeldigeInvoer();
        if (await RegiseurControle.ValideerAsync(profielen, regiseurId, cancellationToken) is { } afgewezen)
            return afgewezen;
        return await verzoeken.VerstuurAsync(sleutel, (id, actor) =>
            new(id, id, actor, DossierActie.Aanmaken, regiseurId, hypotheekgeverId), cancellationToken);
    }

    public static async Task<IResult> RegisseurWijzigen(Guid dossierId,
        [FromServices] DossierVerzoeken verzoeken,
        [FromServices] AdviseurProfielen profielen,
        [FromServices] DossierQueries dossiers,
        [FromServices] IRegiseurContext ik,
        [FromHeader(Name = IdempotencyHeader)] string? sleutel,
        [FromBody] ReassignDossier.Request? request,
        CancellationToken cancellationToken)
    {
        if (dossierId == Guid.Empty || request?.RegiseurId is not { } regiseurId || regiseurId == Guid.Empty)
            return OngeldigeInvoer();
        if (await RegiseurControle.ValideerAsync(profielen, regiseurId, cancellationToken) is { } afgewezen)
            return afgewezen;

        // Another active Adviseur may take over a Dossier whose Regiseur is inactive (ADR 0013). The portal read model
        // only returns such a foreign Dossier; the Regiseur it saw is sent along and honoured by Aanvragen only while it
        // is still the Dossier's Regiseur. An unknown Dossier is sent as before: Aanvragen answers "niet-toegestaan".
        Guid? overnameVan = null;
        if (await dossiers.FindVoorOvernameAsync(dossierId, cancellationToken) is { } dossier && dossier.RegiseurId != ik.RegiseurId)
        {
            if (!await profielen.IsActiefAsync(ik.RegiseurId, cancellationToken))
                return TypedResults.NotFound(new ApiError(DossierErrorCodes.DossierNietGevonden, "Dossier niet gevonden."));
            overnameVan = dossier.RegiseurId;
        }

        return await verzoeken.VerstuurAsync(sleutel, (id, actor) =>
            new(id, dossierId, actor, DossierActie.RegisseurWijzigen, regiseurId, OvernameVan: overnameVan), cancellationToken);
    }

    public static Task<IResult> FinancieringKoppelen(Guid dossierId,
        [FromServices] DossierVerzoeken verzoeken,
        [FromHeader(Name = IdempotencyHeader)] string? sleutel,
        [FromBody] FinancieringRequest? request,
        CancellationToken cancellationToken)
        => verzoeken.MetFinancieringAsync(dossierId, sleutel, request, DossierActie.FinancieringKoppelen, null, cancellationToken);

    public static async Task<IResult> OfferteAanvragen(Guid dossierId,
        [FromServices] DossierVerzoeken verzoeken,
        [FromServices] AdviseurProfielen profielen,
        [FromServices] IRegiseurContext ik,
        [FromHeader(Name = IdempotencyHeader)] string? sleutel,
        [FromBody] FinancieringRequest? request,
        CancellationToken cancellationToken)
    {
        // The offer request embeds a snapshot of the Regiseur from the local AdviseurProfiel and is rejected (422) when
        // that Regiseur is unknown or inactive (ADR 0013).
        var profiel = await profielen.VindAsync(ik.RegiseurId, cancellationToken);
        if (RegiseurControle.Beoordeel(profiel) is { } afgewezen)
            return afgewezen;
        var snapshot = new RegisseurBijIndiening((Guid)profiel!.Id, profiel.Voornaam, profiel.Achternaam, profiel.Email);
        return await verzoeken.MetFinancieringAsync(dossierId, sleutel, request, DossierActie.OfferteAanvragen, snapshot, cancellationToken);
    }

    public static Task<IResult> FinancieringVoorbereiden(Guid dossierId,
        [FromServices] DossierVerzoeken verzoeken,
        [FromHeader(Name = IdempotencyHeader)] string? sleutel,
        [FromBody] VoorbereidRequest? request,
        CancellationToken cancellationToken)
        => dossierId != Guid.Empty && request is { Opzet: { } opzet }
            && opzet.TotaalTeFinancieren?.Valuta is { Length: 3 }
            && opzet.Leningdelen is { Length: > 0 and <= 100 }
            && opzet.Leningdelen.All(deel => deel?.Leenbedrag?.Valuta is { Length: 3 })
            ? verzoeken.VerstuurAsync(sleutel, (id, actor) =>
                new(id, dossierId, actor, DossierActie.FinancieringVoorbereiden,
                    FinancieringId: id, Opzet: opzet), cancellationToken)
            : Task.FromResult(OngeldigeInvoer());

    private Task<IResult> MetFinancieringAsync(Guid dossierId, string? sleutel, FinancieringRequest? request,
        DossierActie actie, RegisseurBijIndiening? snapshot, CancellationToken cancellationToken)
        => dossierId != Guid.Empty && request?.FinancieringId is { } financieringId && financieringId != Guid.Empty
            ? VerstuurAsync(sleutel, (id, actor) => new(id, dossierId, actor, actie, FinancieringId: financieringId, Regiseur: snapshot),
                cancellationToken)
            : Task.FromResult(OngeldigeInvoer());

    private async Task<IResult> VerstuurAsync(string? sleutel, Func<Guid, Guid, DossierVerzoek> maakVerzoek,
        CancellationToken cancellationToken)
    {
        var actor = regiseur.RegiseurId;
        var verzoekId = Guid.NewGuid();
        if (sleutel is not null)
        {
            if (!Guid.TryParse(sleutel, out var clientId) || clientId == Guid.Empty)
                return OngeldigeInvoer();

            verzoekId = ScopeSleutel(actor, clientId);
        }

        var verzoek = maakVerzoek(verzoekId, actor);
        var eerder = sleutel is null ? null : await uitkomsten.VindAsync(actor, verzoekId, cancellationToken);
        if (eerder is null)
        {
            try
            {
                var sleutelJson = JsonSerializer.Serialize(verzoek.DossierId);
                var waardeJson = JsonSerializer.Serialize(verzoek);
                var headers = authenticatie.Onderteken(AanvraagTopics.Verzoeken, sleutelJson, waardeJson);
                var levering = await producer.ProduceAsync(AanvraagTopics.Verzoeken, sleutelJson, waardeJson,
                    headers, cancellationToken: cancellationToken);
                if (levering.Status != PersistenceStatus.Persisted)
                    return NietBevestigd();
            }
            catch (ProduceException<byte[], byte[]>)
            {
                return NietBevestigd();
            }
        }
        else if (eerder.DossierId != verzoek.DossierId || eerder.Actie != verzoek.Actie)
            return TypedResults.Conflict(new ApiError("idempotentiesleutel_in_gebruik", "Gebruik een nieuwe sleutel voor een ander verzoek."));

        return TypedResults.Accepted($"/api/dossiers/{verzoek.DossierId}",
            new Ontvangst(verzoek.DossierId, verzoekId, verzoek.Actie == DossierActie.RegisseurWijzigen ? verzoek.RegisseurId : null));
    }

    // Namespace a client retry key by the verified actor, so another actor cannot reuse its correlation ID.
    private static Guid ScopeSleutel(Guid actor, Guid clientId)
    {
        Span<byte> invoer = stackalloc byte[32];
        actor.TryWriteBytes(invoer[..16]);
        clientId.TryWriteBytes(invoer[16..]);
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(invoer, hash);
        return new Guid(hash[..16]);
    }

    private static IResult OngeldigeInvoer()
        => TypedResults.BadRequest(new ApiError(DossierErrorCodes.OngeldigeInvoer, "Ongeldige dossierinvoer."));

    private static IResult NietBevestigd()
        => TypedResults.Json(new ApiError("verzoek_niet_bevestigd", "Het verzoek is niet bevestigd. Probeer opnieuw met dezelfde sleutel."),
            statusCode: StatusCodes.Status503ServiceUnavailable);

    public sealed record Ontvangst(Guid DossierId, Guid VerzoekId,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? RegiseurId);
    public sealed record FinancieringRequest(Guid? FinancieringId);
    public sealed record VoorbereidRequest(Financieringsopzet? Opzet);
}

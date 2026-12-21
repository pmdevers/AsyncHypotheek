namespace AsyncHypotheek.Adviseur.Features.Dossiers;

// Local declarations of the state-topic values owned by the Dossier service (ADR 0001/0004:
// no project reference to another service). Property names match the producer's JSON
// (default System.Text.Json naming, case-insensitive on read; strongly typed ids are plain
// GUID strings, value objects plain strings). Unknown properties are ignored, so the producer
// may add fields without breaking this consumer.

/// <summary>Value of the <c>dossiers</c> topic (key: DossierId). Unset ids are <see cref="Guid.Empty"/>.</summary>
public sealed record DossierState(
    Guid Id,
    string Dossiernummer,
    DateTimeOffset AangemaaktOp,
    Guid RegiseurId,
    Guid HypotheekgeverId,
    List<Guid>? Financieringen,
    Guid OfferteAangevraagdDoor);

/// <summary>Value of the <c>medewerkers</c> topic (key: MedewerkerId).</summary>
public sealed record MedewerkerState(Guid Id, string? Voornaam, string? Achternaam);

/// <summary>
/// Value of the <c>hypotheekgevers</c> topic (key: HypotheekgeverId). Today the producing state only
/// carries <c>Id</c>; <c>Voornaam</c>/<c>Achternaam</c> are optional so names show up as soon as the
/// Dossier service publishes them, without a change here.
/// </summary>
public sealed record HypotheekgeverState(Guid Id, string? Voornaam, string? Achternaam);

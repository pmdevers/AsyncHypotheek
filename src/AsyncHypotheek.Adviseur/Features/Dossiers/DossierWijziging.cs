using AsyncHypotheek.Features.Channels;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

/// <summary>
/// A change of a Dossier in the read model, addressed to one Regiseur. Carried over the Adviseur-local
/// <c>EventChannel&lt;DossierWijziging&gt;</c> (Redis pub/sub); <see cref="RegiseurId"/> is the routing
/// key for the server-side filter and is never sent to the browser.
/// </summary>
/// <param name="RegiseurId">The Regiseur whose list this event is about.</param>
/// <param name="Type"><see cref="DossierWijzigingType"/>.</param>
/// <param name="DossierId">Id of the Dossier.</param>
/// <param name="Versie">Version of the read-model row after the write (see <see cref="DossierOverzicht.Versie"/>).</param>
/// <param name="Dossier">Full state for <see cref="DossierWijzigingType.Bijgewerkt"/>; null for a removal.</param>
public sealed record DossierWijziging(
    Guid RegiseurId, string Type, Guid DossierId, long Versie, GetDossier.Response? Dossier)
{
    public static DossierWijziging Bijgewerkt(DossierOverzicht row)
        => new(row.RegiseurId, DossierWijzigingType.Bijgewerkt, row.Id, row.Versie, GetDossier.Response.From(row));

    /// <summary>The Dossier left this Regiseur's scope (WijzigRegiseur); <paramref name="versie"/> is the row's new version.</summary>
    public static DossierWijziging Verwijderd(Guid oudeRegiseurId, Guid dossierId, long versie)
        => new(oudeRegiseurId, DossierWijzigingType.Verwijderd, dossierId, versie, null);
}

public static class DossierWijzigingType
{
    public const string Bijgewerkt = "bijgewerkt";
    public const string Verwijderd = "verwijderd";
}

/// <summary>What the browser receives as the <c>data:</c> of an SSE <c>dossier</c> event.</summary>
public sealed record DossierEvent(string Type, Guid DossierId, long Versie, GetDossier.Response? Dossier)
{
    public static DossierEvent From(DossierWijziging w) => new(w.Type, w.DossierId, w.Versie, w.Dossier);
}

/// <summary>Publishes Dossier changes after a successful write. Best effort: SSE is at-most-once (ADR 0009).</summary>
public sealed class DossierPublisher(EventChannel<DossierWijziging> channel, ILogger<DossierPublisher> logger)
{
    public async Task PublishAsync(DossierWijziging wijziging, CancellationToken cancellationToken)
    {
        try
        {
            await channel.PublishAsync(wijziging, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The row is already committed; failing the consumer would only replay the write. Clients refetch on reconnect.
            logger.LogWarning(ex, "Publishing a Dossier change failed; realtime clients catch up on reconnect.");
        }
    }
}

using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

/// <summary>Rebuildable greenfield projection of the linked IDs from the authoritative dossier state topic.</summary>
public sealed class DossierFinancieringen(IDistributedCache cache, IConfiguration configuration)
{
    private readonly bool _enabled = configuration.GetValue<bool>(DossierVerzoeken.EnabledKey);

    public Task ProjecteerAsync(DossierState state, CancellationToken cancellationToken)
        => !_enabled ? Task.CompletedTask
            : cache.SetStringAsync(Sleutel(state.Id),
                JsonSerializer.Serialize(new Stand(state.RegiseurId, state.Financieringen?.ToArray() ?? [])),
                cancellationToken);

    // Only call with a row obtained through the Regiseur-scoped query.
    public async Task<Guid[]?> LeesAsync(DossierOverzicht dossier, CancellationToken cancellationToken)
    {
        if (!_enabled)
            return null;

        var json = await cache.GetStringAsync(Sleutel(dossier.Id), cancellationToken);
        var stand = json is null ? null : JsonSerializer.Deserialize<Stand>(json);

        // Redis and Postgres are not transactional together. Do not use a snapshot from
        // either side of a handover or with a different number of links.
        return stand is not null && stand.RegiseurId == dossier.RegiseurId
            && stand.Ids.Length == dossier.AantalFinancieringen
            ? stand.Ids : [];
    }

    private static string Sleutel(Guid id) => $"dossier-financieringen:{id:N}";

    private sealed record Stand(Guid RegiseurId, Guid[] Ids);
}

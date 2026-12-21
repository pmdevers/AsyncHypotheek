using AsyncHypotheek.Infrastructure.Storage;

namespace AsyncHypotheek.Tests.Support;

/// <summary>Per-year counter with the same contract as the Postgres counter (first value 1, restarts each year).</summary>
public sealed class InMemoryDossiernummerTeller : IDossiernummerTeller
{
    private readonly Dictionary<int, int> _laatste = [];
    public List<int> AangevraagdeJaren { get; } = [];

    public Task<int> VolgendeAsync(int jaar, CancellationToken cancellationToken = default)
    {
        AangevraagdeJaren.Add(jaar);
        _laatste[jaar] = _laatste.GetValueOrDefault(jaar) + 1;
        return Task.FromResult(_laatste[jaar]);
    }
}

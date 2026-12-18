using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Domain.Entities.Financiering;

[GenerateId]
public readonly partial record struct LeningdeelId;

public abstract record Leningdeel
{
    public LeningdeelId Id { get; init; } = LeningdeelId.New();
    public DateOnly Start { get; init; }
    public Months Looptijd { get; init; }
    public DateOnly Eind => Start.AddMonths(Looptijd);
    public Money Bedrag { get; init; }
}

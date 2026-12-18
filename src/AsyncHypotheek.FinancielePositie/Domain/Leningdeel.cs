using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.FinancielePositie.Domain;

[GenerateId]
public readonly partial record struct LeningdeelId;

[GenerateId]
public readonly partial record struct FinancieringId;

public sealed record Leningdeel
{
    public LeningdeelId Id { get; init; }
    public FinancieringId FinancieringId { get; init; }
    public DateOnly Startdatum { get; init; }
    public Months Looptijd { get; init; }
    public Months Rentevasteperiode { get; init; }
}

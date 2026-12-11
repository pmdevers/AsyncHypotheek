namespace AsyncHypotheek.Domain.Entities.Financiering;

[GenerateId]
public readonly partial record struct FinancieringId;

public class Financiering
{
    public FinancieringId Id { get; init; } = FinancieringId.New();

    public List<Leningdeel> Leningdelen { get; set; } = [];
}


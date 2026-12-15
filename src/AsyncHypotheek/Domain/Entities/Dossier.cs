using AsyncHypotheek.Domain.Entities.Financiering;

namespace AsyncHypotheek.Domain.Entities;

[GenerateId]
public readonly partial record struct DossierId;

public record Dossier
{
    public DossierId Id { get; init; } = DossierId.New();
    public MedewerkerId RegiseurId { get; init; }
    public HypotheekgeverId HypotheekgeverId { get; init; }
    public List<FinancieringId> Financieringen { get; set; } = [];
    public MedewerkerId OfferteAangevraagdDoor { get; set; }
}

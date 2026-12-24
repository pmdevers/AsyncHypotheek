using AsyncHypotheek.Domain.Entities.Financiering;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Domain.Entities;

[GenerateId]
public readonly partial record struct DossierId;

public record Dossier
{
    public DossierId Id { get; init; } = DossierId.New();
    public required Dossiernummer Dossiernummer { get; init; }
    public required DateTimeOffset AangemaaktOp { get; init; }
    public MedewerkerId RegiseurId { get; init; }
    public HypotheekgeverId HypotheekgeverId { get; init; }
    public List<FinancieringId> Financieringen { get; set; } = [];
    public MedewerkerId OfferteAangevraagdDoor { get; set; }
}

using AsyncHypotheek.Domain.Entities.Financiering;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Domain.Entities;

[GenerateId]
public readonly partial record struct DossierId;

/// <summary>The Regiseur of a Dossier: the Security <c>SubjectId</c> of an Adviseur (ADR 0013). Plain GUID string on the wire.</summary>
[GenerateId]
public readonly partial record struct RegiseurId;

public record Dossier
{
    public DossierId Id { get; init; } = DossierId.New();
    public required Dossiernummer Dossiernummer { get; init; }
    public required DateTimeOffset AangemaaktOp { get; init; }
    public RegiseurId RegiseurId { get; init; }
    public HypotheekgeverId HypotheekgeverId { get; init; }
    public List<FinancieringId> Financieringen { get; set; } = [];
    public RegiseurId OfferteAangevraagdDoor { get; set; }
}

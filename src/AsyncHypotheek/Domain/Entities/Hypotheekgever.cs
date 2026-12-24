namespace AsyncHypotheek.Domain.Entities;

[GenerateId]
public readonly partial record struct HypotheekgeverId;

public class Hypotheekgever
{
    public HypotheekgeverId Id { get; init; } = HypotheekgeverId.New();
    public string? Voornaam { get; init; }
    public string? Achternaam { get; init; }

    /// <summary>Security <c>SubjectId</c> of the linked Klant; set only by the explicit link event (ADR 0013), never by matching.</summary>
    public Guid? KlantSubjectId { get; init; }

}

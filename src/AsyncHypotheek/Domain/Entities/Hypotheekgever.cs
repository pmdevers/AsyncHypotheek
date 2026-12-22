namespace AsyncHypotheek.Domain.Entities;

[GenerateId]
public readonly partial record struct HypotheekgeverId;

public class Hypotheekgever
{
    public HypotheekgeverId Id { get; init; } = HypotheekgeverId.New();
    public string? Voornaam { get; init; }
    public string? Achternaam { get; init; }

}

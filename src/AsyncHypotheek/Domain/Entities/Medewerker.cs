namespace AsyncHypotheek.Domain.Entities;

[GenerateId]
public readonly partial record struct MedewerkerId;

public class Medewerker
{
    public MedewerkerId Id { get; init; } = MedewerkerId.New();
}

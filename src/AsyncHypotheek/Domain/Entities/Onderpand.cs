namespace AsyncHypotheek.Domain.Entities;

[GenerateId]
public readonly partial record struct OnderpandId;

public class Onderpand
{
    public OnderpandId Id { get; init; } = OnderpandId.New();
}

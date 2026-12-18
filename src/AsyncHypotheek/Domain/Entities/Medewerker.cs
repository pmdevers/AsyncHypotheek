using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Domain.Entities;

[GenerateId]
public readonly partial record struct MedewerkerId;

public class Medewerker
{
    public MedewerkerId Id { get; init; }
    public NonEmptyString Voornaam { get; init; }
    public NonEmptyString Achternaam { get; init; }
    public Email Email { get; init; }
}

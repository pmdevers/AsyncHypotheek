namespace AsyncHypotheek.Klant.Domain;

// A Klant's id is the Gebruiker's Security SubjectId (ADR 0013). Serializes as a plain GUID string.
[GenerateId]
public readonly partial record struct KlantId;

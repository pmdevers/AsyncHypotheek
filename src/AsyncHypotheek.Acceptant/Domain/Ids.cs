namespace AsyncHypotheek.Acceptant.Domain;

// A Acceptant's id is the Gebruiker's Security SubjectId (ADR 0013). Serializes as a plain GUID string.
[GenerateId]
public readonly partial record struct AcceptantId;

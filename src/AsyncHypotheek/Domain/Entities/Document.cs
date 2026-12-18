using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Domain.Entities;

[GenerateId]
public readonly partial record struct DocumentId;

public class Document
{
    public DocumentId Id { get; init; }
    public Email UserId { get; init; }
    public NonEmptyString FileName { get; init; }

}

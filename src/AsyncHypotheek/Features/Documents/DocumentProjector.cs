using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Documents;

[AggregateProjector<DocumentId, Document>]
public partial class DocumentProjector
{
    public const string EventsTopic = "document-events";
    public const string StateTopic = "documents";
    public const string ErrorsTopic = "document-errors";

    public static ApplyResults<Document> Apply(DocumentId documentId, Document? current, DocumentUploaded @event)
    {
        if (current is not null)
            return ApplyResults<Document>.Fail("Document already exists");

        var newDocument = new Document
        {
            Id = documentId,
            UserId = @event.UserId,
            FileName = @event.FileName
        };
        return newDocument;
    }
}

public record DocumentUploaded(Email UserId, NonEmptyString FileName, NonEmptyString ContentType, byte[] Content);

using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Features.Documents;

public static class UploadDocument
{
    public const string Route = "/{UserId}";

    public record Request([FromForm] IFormFileCollection Files);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromRoute] Email userId,
        [FromForm] Request request,
        CancellationToken cancellationToken)
    {
        foreach (var file in request.Files)
        {
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream, cancellationToken);

            var documentId = DocumentId.New();
            var message = new DocumentUploaded(userId, file.FileName, file.ContentType, stream.ToArray());
            await producer.ProduceAsync(DocumentProjector.EventsTopic, documentId, message, cancellationToken: cancellationToken);
        }

        return Results.Accepted($"/documents/{userId}", userId);
    }
}

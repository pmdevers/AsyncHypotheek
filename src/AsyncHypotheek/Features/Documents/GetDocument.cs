using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Documents;

public static class GetDocument
{
    public const string Route = "/{documentId:guid}";

    public static async Task<IResult> HandleAsync(
        [FromServices] IUnitOfWork uow,
        [FromRoute] DocumentId documentId,
        CancellationToken cancellationToken)
    {
        var repository = uow.GetRepository<Document, DocumentId>();
        var document = await repository.TryFindAsync(documentId, cancellationToken);
        return document is null
            ? Results.NotFound()
            : Results.Ok(document);
    }
}

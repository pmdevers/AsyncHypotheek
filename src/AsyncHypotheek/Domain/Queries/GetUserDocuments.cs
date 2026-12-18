using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Domain.Queries;

public interface IGetUserDocuments
{
    public Task<IEnumerable<Document>> FindAsync(Email email, CancellationToken cancellationToken);
}

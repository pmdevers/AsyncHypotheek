using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Domain.ValueObjects;

namespace AsyncHypotheek.Domain.Queries;

public interface IGetUserDocuments
{
    public Task<IEnumerable<Document>> FindAsync(Email email, CancellationToken cancellationToken);
}

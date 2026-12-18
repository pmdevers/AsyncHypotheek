namespace AsyncHypotheek.Acceptant.Domain.Abstractions;

public interface IUnitOfWork
{
    IRepository<T, TId> GetRepository<T, TId>()
        where T : notnull
        where TId : notnull;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

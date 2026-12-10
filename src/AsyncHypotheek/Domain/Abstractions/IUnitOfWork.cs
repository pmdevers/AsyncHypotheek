namespace AsyncHypotheek.Domain.Abstractions;

public interface IUnitOfWork
{
    IRepository<TAggregate, TId> GetRepository<TAggregate, TId>()
        where TAggregate : notnull
        where TId : notnull;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

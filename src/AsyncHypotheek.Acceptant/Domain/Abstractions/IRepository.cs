namespace AsyncHypotheek.Acceptant.Domain.Abstractions;

public interface IRepository<T, TId>
{
    Task<T?> TryFindAsync(TId id, CancellationToken cancellationToken = default);
    void Add(T entity);
    void Delete(T entity);

    public async Task DeleteAsync(TId id, CancellationToken cancellationToken = default)
    {
        var entity = await TryFindAsync(id, cancellationToken) ?? throw new InvalidOperationException("Entity not found");
        Delete(entity);
    }
}

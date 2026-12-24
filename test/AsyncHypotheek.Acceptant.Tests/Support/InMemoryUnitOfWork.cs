using AsyncHypotheek.Acceptant.Domain.Abstractions;

namespace AsyncHypotheek.Acceptant.Tests.Support;

/// <summary>Dictionary-backed unit of work: changes become visible on SaveChanges, like the Redis one.</summary>
public sealed class InMemoryUnitOfWork : IUnitOfWork
{
    private readonly Dictionary<(Type, object), object> _store;
    private readonly List<Action> _pending = [];

    public InMemoryUnitOfWork(Dictionary<(Type, object), object>? store = null) => _store = store ?? [];

    public InMemoryUnitOfWork NewScope() => new(_store);

    public IRepository<T, TId> GetRepository<T, TId>() where T : notnull where TId : notnull
        => new Repository<T, TId>(_store, _pending);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var count = _pending.Count;
        foreach (var change in _pending)
            change();
        _pending.Clear();
        return Task.FromResult(count);
    }

    private sealed class Repository<T, TId>(Dictionary<(Type, object), object> store, List<Action> pending)
        : IRepository<T, TId> where T : notnull where TId : notnull
    {
        public Task<T?> TryFindAsync(TId id, CancellationToken cancellationToken = default)
            => Task.FromResult(store.TryGetValue((typeof(T), id), out var v) ? (T?)v : default);

        public void Add(T entity)
        {
            var id = ((IIdentifiable<TId>)entity).Id;
            pending.Add(() => store[(typeof(T), id)] = entity);
        }

        public void Delete(T entity)
        {
            var id = ((IIdentifiable<TId>)entity).Id;
            pending.Add(() => store.Remove((typeof(T), id)));
        }
    }
}

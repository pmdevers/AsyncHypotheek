using AsyncHypotheek.Acceptant.Domain.Abstractions;
using Microsoft.Extensions.Caching.Distributed;
using System.Globalization;
using System.Text.Json;

namespace AsyncHypotheek.Acceptant.Infrastructure.Storage;

public class RedisUnitOfWork(IDistributedCache cache) : IUnitOfWork
{
    private readonly List<Func<CancellationToken, Task>> _pendingChanges = [];
    private readonly Dictionary<(Type EntityType, Type IdType), object> _repositories = [];

    public IRepository<T, TId> GetRepository<T, TId>()
        where T : notnull
        where TId : notnull
    {
        var repositoryKey = (typeof(T), typeof(TId));
        if (!_repositories.TryGetValue(repositoryKey, out var repository))
        {
            repository = new RedisRepository<T, TId>(cache, Enqueue);
            _repositories.Add(repositoryKey, repository);
        }

        return (IRepository<T, TId>)repository;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var changeCount = _pendingChanges.Count;
        foreach (var change in _pendingChanges)
        {
            await change(cancellationToken);
        }

        _pendingChanges.Clear();
        return changeCount;
    }

    private void Enqueue(Func<CancellationToken, Task> change)
        => _pendingChanges.Add(change);

    private sealed class RedisRepository<T, TId>(
        IDistributedCache cache,
        Action<Func<CancellationToken, Task>> enqueue) : IRepository<T, TId>
        where T : notnull
        where TId : notnull
    {
        public Task<T?> TryFindAsync(TId id, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(id);
            return TryFindAsyncCore(CreateKey(id), cancellationToken);
        }

        private async Task<T?> TryFindAsyncCore(string key, CancellationToken cancellationToken)
        {
            var value = await cache.GetStringAsync(key, cancellationToken);
            return value is null ? default : JsonSerializer.Deserialize<T>(value);
        }

        public void Add(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);
            var key = CreateKey(GetId(entity));
            enqueue(async cancellationToken =>
            {
                var value = JsonSerializer.Serialize(entity);
                await cache.SetStringAsync(key, value, new DistributedCacheEntryOptions(), cancellationToken);
            });
        }

        public void Delete(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);
            var key = CreateKey(GetId(entity));
            enqueue(cancellationToken => cache.RemoveAsync(key, cancellationToken));
        }

        private static TId GetId(T entity)
        {
            if (entity is not IIdentifiable<TId> identifiable)
            {
                throw new InvalidOperationException(
                    $"Entities stored in Redis must implement {nameof(IIdentifiable<>)}.");
            }

            return identifiable.Id;
        }

        private static string CreateKey(TId id)
        {
            var idValue = Convert.ToString(id, CultureInfo.InvariantCulture)
                ?? throw new InvalidOperationException("The entity ID cannot be converted to a string.");
            var entityType = typeof(T).FullName ?? typeof(T).Name;
            return $"entity:{entityType}:{Uri.EscapeDataString(idValue)}";
        }
    }
}

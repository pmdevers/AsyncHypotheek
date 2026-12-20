using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.FinancieringsOpzet.Domain;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.FinancieringsOpzet.Infrastructure.Storage;

public partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public const string KafkaOffsetProperty = "KafkaOffset";

    public DbSet<Leningdeel> Leningdelen => Set<Leningdeel>();

    public IRepository<TAggregate, TId> GetRepository<TAggregate, TId>()
        where TAggregate : notnull
        where TId : notnull
        => this as IRepository<TAggregate, TId>
            ?? throw new InvalidOperationException($"No repository is configured for {typeof(TAggregate).Name} with ID {typeof(TId).Name}.");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}

public partial class AppDbContext : IRepository<Leningdeel, Guid>
{
    public void Add(Leningdeel entity) => Leningdelen.Add(entity);
    public void Delete(Leningdeel entity) => Leningdelen.Remove(entity);
    public Task<Leningdeel?> TryFindAsync(Guid id, CancellationToken cancellationToken = default)
        => Leningdelen.FirstOrDefaultAsync(x => x.Id == LeningdeelId.From(id), cancellationToken);
}

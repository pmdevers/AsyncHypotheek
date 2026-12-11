using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace AsyncHypotheek.Infrastructure.Storage;

public partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    , IUnitOfWork
{
    public const string KafkaOffsetProperty = "KafkaOffset";

    public DbSet<User> Users { get; set; }
    public DbSet<Dossier> Dossiers { get; set; }
    public IRepository<TAggregate, TId> GetRepository<TAggregate, TId>()
        where TAggregate : notnull
        where TId : notnull
        => (IRepository<TAggregate, TId>)this;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}


public partial class AppDbContext : IRepository<Dossier, Guid>
{
    public void Add(Dossier entity)
        => Dossiers.Add(entity);

    public void Delete(Dossier entity)
        => Dossiers.Remove(entity);

    public Task<Dossier?> TryFindAsync(Guid id, CancellationToken cancellationToken = default)
        => Dossiers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}

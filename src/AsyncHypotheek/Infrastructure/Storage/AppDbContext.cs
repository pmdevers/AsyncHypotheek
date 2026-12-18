using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Domain.Entities.Financiering;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace AsyncHypotheek.Infrastructure.Storage;

public partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    , IUnitOfWork
{
    public const string KafkaOffsetProperty = "KafkaOffset";

    public DbSet<User> Users { get; set; }
    public DbSet<Dossier> Dossiers { get; set; }
    public DbSet<Document> Documents { get; set; }
    public DbSet<Medewerker> Medewerkers { get; set; }
    public DbSet<Financiering> Financieringen { get; set; }
    public DbSet<Hypotheekgever> Hypotheekgevers { get; set; }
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

public partial class AppDbContext : IRepository<Dossier, DossierId>
{
    public void Add(Dossier entity)
        => Dossiers.Add(entity);

    public void Delete(Dossier entity)
        => Dossiers.Remove(entity);

    public Task<Dossier?> TryFindAsync(DossierId id, CancellationToken cancellationToken = default)
        => Dossiers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}

public partial class AppDbContext : IRepository<User, Email>
{
    public void Add(User entity)
        => Users.Add(entity);
    public void Delete(User entity)
        => Users.Remove(entity);
    public Task<User?> TryFindAsync(Email id, CancellationToken cancellationToken = default)
        => Users.FirstOrDefaultAsync(x => x.UserId == id, cancellationToken);
}

public partial class AppDbContext : IRepository<Document, DocumentId>
{
    public void Add(Document entity)
        => Documents.Add(entity);
    public void Delete(Document entity)
        => Documents.Remove(entity);
    public Task<Document?> TryFindAsync(DocumentId id, CancellationToken cancellationToken = default)
        => Documents.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}

public partial class AppDbContext : IRepository<Medewerker, MedewerkerId>
{
    public void Add(Medewerker entity)
        => Medewerkers.Add(entity);
    public void Delete(Medewerker entity)
        => Medewerkers.Remove(entity);
    public Task<Medewerker?> TryFindAsync(MedewerkerId id, CancellationToken cancellationToken = default)
        => Medewerkers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}

public partial class AppDbContext : IRepository<Financiering, FinancieringId>
{
    public void Add(Financiering entity)
        => Financieringen.Add(entity);
    public void Delete(Financiering entity)
        => Financieringen.Remove(entity);
    public Task<Financiering?> TryFindAsync(FinancieringId id, CancellationToken cancellationToken = default)
        => Financieringen.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}

public partial class AppDbContext : IRepository<Hypotheekgever, HypotheekgeverId>
{
    public void Add(Hypotheekgever entity)
        => Hypotheekgevers.Add(entity);
    public void Delete(Hypotheekgever entity)
        => Hypotheekgevers.Remove(entity);
    public Task<Hypotheekgever?> TryFindAsync(HypotheekgeverId id, CancellationToken cancellationToken = default)
        => Hypotheekgevers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}

using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Security.Domain;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace AsyncHypotheek.Security.Infrastructure.Storage;

public partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    , IUnitOfWork
{
    public const string KafkaOffsetProperty = "KafkaOffset";

    public DbSet<User> Users { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<PasswordToken> PasswordTokens { get; set; }
    public DbSet<SigningKey> SigningKeys { get; set; }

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

public partial class AppDbContext : IRepository<User, UserKey>
{
    public void Add(User entity)
        => Users.Add(entity);
    public void Delete(User entity)
        => Users.Remove(entity);
    public Task<User?> TryFindAsync(UserKey id, CancellationToken cancellationToken = default)
        => Users.FirstOrDefaultAsync(x => x.UserId == id, cancellationToken);
}

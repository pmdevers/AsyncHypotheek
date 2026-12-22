using AsyncHypotheek.Developer.Features.Developer;
using AsyncHypotheek.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace AsyncHypotheek.Developer.Infrastructure.Storage;

public partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<DeveloperWorkflow> DeveloperWorkflows => Set<DeveloperWorkflow>();
    public DbSet<DeveloperWorkflowStep> DeveloperWorkflowSteps => Set<DeveloperWorkflowStep>();

    public IRepository<TAggregate, TId> GetRepository<TAggregate, TId>()
        where TAggregate : notnull
        where TId : notnull
        => throw new InvalidOperationException($"No repository is configured for {typeof(TAggregate).Name}.");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}

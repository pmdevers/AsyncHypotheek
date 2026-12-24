using AsyncHypotheek.Developer.Infrastructure.Storage;
using AsyncHypotheek.Features.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Developer.Features.Developer;

public sealed class DeveloperWorkflowService(
    AppDbContext db,
    EventChannel<DeveloperWorkflowUpdate> updates,
    IOptions<DeveloperWorkflowOptions> options,
    TimeProvider timeProvider)
{
    private static readonly SemaphoreSlim WorkflowWriteLock = new(1, 1);
    private readonly DeveloperWorkflowOptions _options = options.Value;
    private readonly TimeProvider _timeProvider = timeProvider;

    public Task<List<DeveloperWorkflow>> RecentAsync(DeveloperWorkflowQuery query, CancellationToken cancellationToken) =>
        db.Set<DeveloperWorkflow>().AsNoTracking()
            .Where(x => query.ActionKey == null || x.ActionKey == query.ActionKey)
            .Where(x => query.Status == null || x.Status == query.Status)
            .Where(x => query.Since == null || x.CreatedAt >= query.Since)
            .OrderByDescending(x => x.CreatedAt).Take(Math.Clamp(query.Limit, 1, 200))
            .Include(x => x.Steps).ToListAsync(cancellationToken);

    public Task<DeveloperWorkflow?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Set<DeveloperWorkflow>().Include(x => x.Steps).SingleOrDefaultAsync(x => x.WorkflowId == id, cancellationToken);

    public async Task<DeveloperWorkflow?> ReconcileAsync(Guid id, CancellationToken cancellationToken)
    {
        var workflow = await FindAsync(id, cancellationToken);
        if (workflow is null) return null;
        workflow.ReconciliationPending = false;
        if (workflow.Steps.Any(x => x.Name == "UserInvited" && x.Status == "Observed"))
        {
            workflow.Status = DeveloperWorkflowConstants.UserInvited;
            workflow.Terminal = true;
            workflow.Version++;
            workflow.LastUpdated = _timeProvider.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
            await PublishUpdateAsync(workflow, "UserInvited", cancellationToken);
        }
        else
        {
            workflow.ReconciliationPending = true;
            await db.SaveChangesAsync(cancellationToken);
        }
        return workflow;
    }

    public async Task<int> CleanupAsync(CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var expired = await db.Set<DeveloperWorkflow>().Where(x => !x.Terminal && x.ExpiresAt < now).ToListAsync(cancellationToken);
        foreach (var workflow in expired)
        {
            workflow.Status = DeveloperWorkflowConstants.Unknown;
            workflow.ReconciliationPending = true;
            workflow.Version++;
            workflow.LastUpdated = now;
        }
        await db.SaveChangesAsync(cancellationToken);
        var cutoff = now.AddDays(-Math.Max(1, _options.RetentionDays));
        var workflows = await db.Set<DeveloperWorkflow>().Where(x => x.CreatedAt < cutoff).ToListAsync(cancellationToken);
        db.RemoveRange(workflows);
        await db.SaveChangesAsync(cancellationToken);
        return workflows.Count;
    }

    public async Task ObserveAsync(KafkaContext context, string stepName, string eventType, string payload, CancellationToken cancellationToken)
    {
        if (!context.Headers.TryGetValue("x-workflow-id", out var workflowIdText) ||
            !Guid.TryParse(workflowIdText, out var workflowId)) return;

        DeveloperWorkflow workflow;
        await WorkflowWriteLock.WaitAsync(cancellationToken);
        try
        {
            var loaded = await db.Set<DeveloperWorkflow>().Include(x => x.Steps)
                .SingleOrDefaultAsync(x => x.WorkflowId == workflowId, cancellationToken);
            if (loaded is null || loaded.Steps.Any(x => x.Topic == context.Topic && x.Offset == context.Offset)) return;
            workflow = loaded;
            db.Add(AddStep(workflow, stepName, "Observed", context.Topic, eventType, payload, context));
            workflow.Status = stepName switch
            {
                "UserInvited" => DeveloperWorkflowConstants.UserInvited,
                "Error" => DeveloperWorkflowConstants.Failed,
                _ => workflow.Status
            };
            workflow.Terminal = workflow.Status == DeveloperWorkflowConstants.UserInvited;
            workflow.Version++;
            workflow.LastUpdated = _timeProvider.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            WorkflowWriteLock.Release();
        }

        await PublishUpdateAsync(workflow, stepName, cancellationToken);
    }

    private Task PublishUpdateAsync(DeveloperWorkflow workflow, string? changedStep, CancellationToken cancellationToken) =>
        updates.PublishAsync(new DeveloperWorkflowUpdate(workflow.WorkflowId, workflow.Status, workflow.Version,
            changedStep, workflow.LastSummary), cancellationToken);

    private DeveloperWorkflowStep AddStep(DeveloperWorkflow workflow, string name, string status, string topic, string? eventType,
        string payload, KafkaContext? context = null) =>
        new DeveloperWorkflowStep
        {
            Id = Guid.NewGuid(), WorkflowId = workflow.WorkflowId, Name = name, Status = status,
            ObservedAt = _timeProvider.GetUtcNow(), Topic = topic, EventType = eventType,
            MessageId = context?.Headers.TryGetValue("message-id", out var messageId) == true ? messageId : null,
            Partition = context?.Partition, Offset = context?.Offset, Payload = payload
        };
}

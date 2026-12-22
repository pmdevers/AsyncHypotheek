using AsyncHypotheek.Developer.Infrastructure.Storage;
using AsyncHypotheek.Features.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MinimalKafka;
using MinimalKafka.Producing;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Developer.Features.Developer;

public sealed class DeveloperWorkflowService(
    AppDbContext db,
    IKafkaProducer producer,
    EventChannel<DeveloperWorkflowUpdate> updates,
    IOptions<DeveloperWorkflowOptions> options,
    TimeProvider timeProvider)
{
    private static readonly SemaphoreSlim WorkflowWriteLock = new(1, 1);
    private readonly DeveloperWorkflowOptions _options = options.Value;
    private readonly TimeProvider _timeProvider = timeProvider;

    public static IReadOnlyList<DeveloperActionDescriptor> Actions { get; } =
    [
        new(DeveloperWorkflowConstants.AdviseurAanmakenAction, DeveloperWorkflowConstants.ActionVersion,
            "Adviseur aanmaken", "create",
            [new("voornaam", "string", true, "voornaam_verplicht"),
             new("achternaam", "string", true, "achternaam_verplicht"),
             new("email", "email", true, "email_verplicht")],
            [DeveloperWorkflowConstants.Pending, DeveloperWorkflowConstants.CommandPublished,
             DeveloperWorkflowConstants.MedewerkerCreated, DeveloperWorkflowConstants.UserInvited,
             DeveloperWorkflowConstants.Rejected, DeveloperWorkflowConstants.Failed,
             DeveloperWorkflowConstants.TimedOut, DeveloperWorkflowConstants.Unknown,
             DeveloperWorkflowConstants.PartiallyCompleted], true)
    ];

    public async Task<DeveloperWorkflow> StartAdviseurAanmakenAsync(StartAdviseurAanmakenRequest request, CancellationToken cancellationToken)
    {
        var validation = Validate(request);
        if (validation.Count > 0) throw new DeveloperWorkflowValidationException(validation);

        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existing = await db.Set<DeveloperWorkflow>().Include(x => x.Steps).SingleOrDefaultAsync(
                x => x.ActionKey == DeveloperWorkflowConstants.AdviseurAanmakenAction &&
                     x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
            if (existing is not null) return existing;
        }

        var now = _timeProvider.GetUtcNow();
        var workflow = new DeveloperWorkflow
        {
            WorkflowId = Guid.NewGuid(), ActionId = Guid.NewGuid(),
            ActionKey = DeveloperWorkflowConstants.AdviseurAanmakenAction,
            ActionVersion = DeveloperWorkflowConstants.ActionVersion,
            Status = DeveloperWorkflowConstants.Pending, CreatedAt = now, LastUpdated = now,
            ExpiresAt = now.Add(_options.Deadline), Version = 1,
            IdempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey) ? null : request.IdempotencyKey,
            CommandPayload = DeveloperWorkflowJson.Serialize(request)
        };
        db.Add(workflow);
        await db.SaveChangesAsync(cancellationToken);

        var medewerkerId = Guid.NewGuid();
        workflow.MedewerkerId = medewerkerId.ToString();
        workflow.CorrelationId = Guid.NewGuid().ToString();
        var correlationId = workflow.CorrelationId;
        var headers = new KafkaHeaders();
        headers.Set("x-workflow-id", workflow.WorkflowId.ToString());
        headers.Set("x-action-id", workflow.ActionId.ToString());
        headers.Set("x-causation-id", workflow.ActionId.ToString());
        headers.Set("x-correlation-id", workflow.CorrelationId);
        AggregateHeaders.SetEventType(headers, nameof(MedewerkerCreated));
        try
        {
            await producer.ProduceAsync("medewerker-events", medewerkerId,
                new MedewerkerCreated(request.Voornaam!, request.Achternaam!, request.Email!),
                headers: headers, cancellationToken: cancellationToken);
            workflow.Status = DeveloperWorkflowConstants.CommandPublished;
            workflow.Version++;
            workflow.LastUpdated = _timeProvider.GetUtcNow();
            AddStep(workflow, "command", DeveloperWorkflowConstants.CommandPublished, "medewerker-events",
                nameof(MedewerkerCreated), DeveloperWorkflowJson.Serialize(request));
        }
        catch
        {
            workflow.Status = DeveloperWorkflowConstants.Failed;
            workflow.LastErrorCode = "publish_failed";
            workflow.LastSummary = "Het startcommando kon niet aantoonbaar worden gepubliceerd.";
            workflow.Terminal = true;
            workflow.Version++;
            workflow.LastUpdated = _timeProvider.GetUtcNow();
            throw;
        }

        await WorkflowWriteLock.WaitAsync(cancellationToken);
        try
        {
            db.ChangeTracker.Clear();
            workflow = await db.Set<DeveloperWorkflow>()
                .Include(x => x.Steps)
                .SingleAsync(x => x.WorkflowId == workflow.WorkflowId, cancellationToken);

            workflow.MedewerkerId ??= medewerkerId.ToString();
            workflow.CorrelationId ??= correlationId;

            if (workflow.Status == DeveloperWorkflowConstants.Pending)
            {
                workflow.Status = DeveloperWorkflowConstants.CommandPublished;
                workflow.Version++;
                workflow.LastUpdated = _timeProvider.GetUtcNow();
            }

            if (workflow.Steps.All(x => x.Name != "command"))
            {
                db.Add(AddStep(workflow, "command", DeveloperWorkflowConstants.CommandPublished, "medewerker-events",
                    nameof(MedewerkerCreated), DeveloperWorkflowJson.Serialize(request)));
            }

            await db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            WorkflowWriteLock.Release();
        }

        await PublishUpdateAsync(workflow, "command", cancellationToken);
        return workflow;
    }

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
            workflow.Status = workflow.Status == DeveloperWorkflowConstants.MedewerkerCreated
                ? DeveloperWorkflowConstants.PartiallyCompleted : DeveloperWorkflowConstants.Unknown;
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
                "MedewerkerCreated" => DeveloperWorkflowConstants.MedewerkerCreated,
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

    private static IReadOnlyDictionary<string, string> Validate(StartAdviseurAanmakenRequest request)
    {
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(request.Voornaam)) errors["voornaam"] = "voornaam_verplicht";
        if (string.IsNullOrWhiteSpace(request.Achternaam)) errors["achternaam"] = "achternaam_verplicht";
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@', StringComparison.Ordinal))
            errors["email"] = "email_ongeldig";
        return errors;
    }
}

public sealed class DeveloperWorkflowValidationException(IReadOnlyDictionary<string, string> errors)
    : Exception("Invalid developer workflow request.")
{
    public IReadOnlyDictionary<string, string> Errors { get; } = errors;
}

public sealed record MedewerkerCreated(string Voornaam, string Achternaam, string Email);

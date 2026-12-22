using System.Text.Json;

namespace AsyncHypotheek.Developer.Features.Developer;

public static class DeveloperWorkflowConstants
{
    public const string AdviseurAanmakenAction = "adviseur-aanmaken";
    public const string ActionVersion = "1";
    public const string Pending = "Pending";
    public const string CommandPublished = "CommandPublished";
    public const string MedewerkerCreated = "MedewerkerCreated";
    public const string UserInvited = "UserInvited";
    public const string Rejected = "Rejected";
    public const string Failed = "Failed";
    public const string TimedOut = "TimedOut";
    public const string Unknown = "Unknown";
    public const string PartiallyCompleted = "PartiallyCompleted";
}

public sealed class DeveloperWorkflow
{
    public Guid WorkflowId { get; set; }
    public Guid ActionId { get; set; }
    public string ActionKey { get; set; } = null!;
    public string ActionVersion { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastUpdated { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public int Version { get; set; }
    public bool Terminal { get; set; }
    public bool ReconciliationPending { get; set; }
    public string? MedewerkerId { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? CorrelationId { get; set; }
    public string? LastErrorCode { get; set; }
    public string? LastSummary { get; set; }
    public string CommandPayload { get; set; } = "{}";
    public List<DeveloperWorkflowStep> Steps { get; set; } = [];
}

public sealed class DeveloperWorkflowStep
{
    public Guid Id { get; set; }
    public Guid WorkflowId { get; set; }
    public string Name { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTimeOffset ObservedAt { get; set; }
    public string Topic { get; set; } = null!;
    public string? EventType { get; set; }
    public string? MessageId { get; set; }
    public int? Partition { get; set; }
    public long? Offset { get; set; }
    public string Payload { get; set; } = "{}";
    public string? Summary { get; set; }
}

public sealed record DeveloperWorkflowUpdate(Guid WorkflowId, string Status, int Version, string? ChangedStep, string? Summary);
public sealed record DeveloperActionDescriptor(string Key, string Version, string Title, string Capability,
    IReadOnlyList<DeveloperActionField> Fields, IReadOnlyList<string> ExpectedStatuses, bool CanRetryPublishFailure);
public sealed record DeveloperActionField(string Name, string Type, bool Required, string ValidationCode);
public sealed record StartAdviseurAanmakenRequest(string? Voornaam, string? Achternaam, string? Email, string? IdempotencyKey);
public sealed record StartAdviseurAanmakenResponse(Guid ActionId, Guid WorkflowId, string Status);
public sealed record DeveloperWorkflowQuery(string? ActionKey, string? Status, DateTimeOffset? Since, int Limit = 50);

public static class DeveloperWorkflowJson
{
    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
}

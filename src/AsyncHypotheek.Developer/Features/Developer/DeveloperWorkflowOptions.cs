namespace AsyncHypotheek.Developer.Features.Developer;

public sealed class DeveloperWorkflowOptions
{
    public const string SectionName = "DeveloperWorkflow";
    public int RetentionDays { get; set; } = 7;
    public TimeSpan Deadline { get; set; } = TimeSpan.FromMinutes(10);
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromHours(1);
}

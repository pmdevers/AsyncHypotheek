namespace AsyncHypotheek.Developer.Infrastructure.Storage;

public sealed class AppDbContextMigrationServiceOptions
{
    public const string SectionName = "Migration";
    public bool RecreateOnStartup { get; set; }
}

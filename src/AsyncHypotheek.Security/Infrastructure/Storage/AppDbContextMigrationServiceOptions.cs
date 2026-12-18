namespace AsyncHypotheek.Security.Infrastructure.Storage;

public class AppDbContextMigrationServiceOptions
{
    public const string SectionName = "Migration";

    public bool RecreateOnStartup { get; set; }
}

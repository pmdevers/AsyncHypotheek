namespace AsyncHypotheek.Security.Infrastructure.Storage;

public static partial class AppDbContextErrors
{
    [LoggerMessage(
    EventId = 1005,
    Level = LogLevel.Warning,
    Message = "DROPPING database for fresh start (DatabaseOptions:RecreateOnStartup = true)...")]
    public static partial void DroppingDatabaseForFreshStart(this ILogger logger);

    [LoggerMessage(
        EventId = 1006,
        Level = LogLevel.Information,
        Message = "Database dropped.")]
    public static partial void DatabaseDropped(this ILogger logger);

    [LoggerMessage(
        EventId = 1007,
        Level = LogLevel.Information,
        Message = "Applying pending database migrations...")]
    public static partial void ApplyingPendingDatabaseMigrations(this ILogger logger);

    [LoggerMessage(
        EventId = 1008,
        Level = LogLevel.Information,
        Message = "Database migrations applied successfully.")]
    public static partial void DatabaseMigrationsAppliedSuccessfully(this ILogger logger);
    [LoggerMessage(
        EventId = 1009,
        Level = LogLevel.Error,
        Message = "An error occurred while seeding the database.")]
    public static partial void DatabaseSeedingError(this ILogger logger, Exception exception);
}

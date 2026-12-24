namespace AsyncHypotheek.Acceptant;

public static partial class Logger
{
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "{Namespace} services registered")]
    public static partial void ServicesRegistered(this ILogger logger, string @namespace);

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Warning,
        Message = "user-rollen snapshot skipped: {Reason}")]
    public static partial void SnapshotOvergeslagen(this ILogger logger, string reason);
}

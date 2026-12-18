namespace AsyncHypotheek.Acceptant;

public static partial class Logger
{
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "{Namespace} services registered")]
    public static partial void ServicesRegistered(this ILogger logger, string @namespace);
}

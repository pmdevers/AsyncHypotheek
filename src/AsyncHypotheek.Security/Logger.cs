namespace AsyncHypotheek.Security;

public static partial class Logger
{
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "{Namespace} services registered")]
    public static partial void ServicesRegistered(this ILogger logger, string @namespace);

    // Development only: there is no mail delivery yet, so the token is logged to be able to set a password.
    [LoggerMessage(
        EventId = 1004,
        Level = LogLevel.Information,
        Message = "Invite for {User}: POST /auth/password with token {Token}")]
    public static partial void InviteIssuedForDevelopment(this ILogger logger, string user, string token);

    [LoggerMessage(
        EventId = 1005,
        Level = LogLevel.Information,
        Message = "Development password synchronized for {User}")]
    public static partial void PasswordSynchronized(this ILogger logger, string user);

    [LoggerMessage(
        EventId = 1006,
        Level = LogLevel.Information,
        Message = "Hoofdbeheerder upserted from configuration")]
    public static partial void HoofdbeheerderUpserted(this ILogger logger);

    [LoggerMessage(
        EventId = 1007,
        Level = LogLevel.Warning,
        Message = "Hoofdbeheerder configuration is missing or invalid; skipped in Development")]
    public static partial void HoofdbeheerderSkipped(this ILogger logger);

    [LoggerMessage(
        EventId = 1008,
        Level = LogLevel.Information,
        Message = "Hypotheekgever invitation {HypotheekgeverId} handled ({Outcome})")]
    public static partial void UitnodigingVerwerkt(this ILogger logger, Guid hypotheekgeverId, string outcome);

    [LoggerMessage(
        EventId = 1009,
        Level = LogLevel.Warning,
        Message = "Hypotheekgever invitation {HypotheekgeverId} skipped: {Reason}")]
    public static partial void UitnodigingOvergeslagen(this ILogger logger, Guid hypotheekgeverId, string reason);

}

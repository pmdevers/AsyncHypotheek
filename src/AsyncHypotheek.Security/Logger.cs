namespace AsyncHypotheek.Security;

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
        Message = "Medewerker {MedewerkerId} skipped: no valid email or name")]
    public static partial void MedewerkerSkipped(this ILogger logger, Guid medewerkerId);

    [LoggerMessage(
        EventId = 1003,
        Level = LogLevel.Information,
        Message = "Invite issued for Medewerker {MedewerkerId}")]
    public static partial void InviteIssued(this ILogger logger, Guid medewerkerId);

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

}

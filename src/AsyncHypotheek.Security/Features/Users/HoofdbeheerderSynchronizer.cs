using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>
/// Configuration of the Hoofdbeheerder (section <c>Hoofdbeheerder</c>). The password comes from user
/// secrets, an Aspire parameter or a secret store, never from source.
/// </summary>
public sealed class HoofdbeheerderOptions
{
    public const string SectionName = "Hoofdbeheerder";

    /// <summary>Fixed identity (token <c>sub</c>); it must never change for an existing environment.</summary>
    public Guid SubjectId { get; set; } = Guid.Parse("00000000-0000-0000-0000-00000000b001");
    public string Email { get; set; } = "";
    public string Name { get; set; } = "Hoofdbeheerder";
    public string Password { get; set; } = "";
}

/// <summary>
/// Idempotent startup upsert of the Hoofdbeheerder: a real, read-only system user with only the Beheerder
/// role. Changes go through the normal <c>user-events</c> stream (the projector stays the only writer of
/// <c>users</c>); a changed password revokes the user's refresh sessions. Outside Development the service
/// fails fast at startup when the configuration is missing or invalid.
/// </summary>
public sealed class HoofdbeheerderSynchronizer(
    IServiceScopeFactory scopeFactory,
    IOptions<HoofdbeheerderOptions> hoofdbeheerderOptions,
    IOptions<AuthOptions> authOptions,
    IPasswordHasher<User> hasher,
    IKafkaProducer producer,
    IHostEnvironment environment,
    ILogger<HoofdbeheerderSynchronizer> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    private UserKey? _key;
    private bool _createProduced;

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        var error = Validate(hoofdbeheerderOptions.Value, authOptions.Value, out var key);
        if (error is null)
        {
            _key = key;
            return base.StartAsync(cancellationToken);
        }

        if (!environment.IsDevelopment())
            throw new InvalidOperationException(error);

        logger.HoofdbeheerderSkipped();
        return Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_key is not { } key)
            return;

        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var sessions = scope.ServiceProvider.GetRequiredService<SessionService>();

            if (await SynchronizeAsync(context, sessions, key, hoofdbeheerderOptions.Value, stoppingToken))
                return;

            await Task.Delay(RetryDelay, stoppingToken);
        }
    }

    /// <summary>
    /// One pass. Returns true when the projected Hoofdbeheerder is in sync; false while it is not projected yet
    /// (the create event was produced, retry later). Throws on a conflicting configuration.
    /// </summary>
    public async Task<bool> SynchronizeAsync(
        AppDbContext context, SessionService sessions, UserKey key, HoofdbeheerderOptions options,
        CancellationToken cancellationToken)
    {
        var bySubject = await context.Users.AsNoTracking()
            .FirstOrDefaultAsync(x => x.SubjectId == options.SubjectId, cancellationToken);
        if (bySubject is not null && bySubject.UserId != key)
            throw new InvalidOperationException(
                "Hoofdbeheerder:Email differs from the stored Hoofdbeheerder; changing the email is not supported.");

        var user = bySubject ?? await context.Users.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == key, cancellationToken);

        if (user is null)
        {
            if (_createProduced)
                return false;

            var template = new User { UserId = key, SubjectId = options.SubjectId };
            await producer.ProduceAsync(UserProjector.EventsTopic, key,
                new UserCreated(options.SubjectId, options.Name.Trim(), hasher.HashPassword(template, options.Password),
                    [Rol.Beheerder], IsSystem: true),
                cancellationToken: cancellationToken);
            _createProduced = true;
            logger.HoofdbeheerderUpserted();
            return false;
        }

        if (user.SubjectId != options.SubjectId || !user.IsSystem || !user.Rollen.SequenceEqual([Rol.Beheerder]))
            throw new InvalidOperationException(
                "The configured Hoofdbeheerder email belongs to a Gebruiker that is not the Hoofdbeheerder.");

        var name = options.Name.Trim();
        if (user.Name.Value != name)
        {
            await producer.ProduceAsync(UserProjector.EventsTopic, key, new UserNameChanged(name),
                cancellationToken: cancellationToken);
            logger.HoofdbeheerderUpserted();
        }

        var verification = user.PasswordHash is null
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(user, user.PasswordHash, options.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            await producer.ProduceAsync(UserProjector.EventsTopic, key,
                new UserPasswordChanged(hasher.HashPassword(user, options.Password)),
                cancellationToken: cancellationToken);
            await sessions.RevokeUserSessionsAsync(key, cancellationToken);
            logger.HoofdbeheerderUpserted();
        }

        return true;
    }

    private static string? Validate(HoofdbeheerderOptions options, AuthOptions auth, out UserKey key)
    {
        key = default;
        if (options.SubjectId == Guid.Empty)
            return "Hoofdbeheerder:SubjectId must not be empty.";
        if (!UserKey.TryParse(options.Email, null, out key))
            return "Hoofdbeheerder:Email must be configured with a valid email address.";
        if (string.IsNullOrWhiteSpace(options.Name))
            return "Hoofdbeheerder:Name must be configured.";
        if (string.IsNullOrEmpty(options.Password) || options.Password.Length < auth.MinimumPasswordLength)
            return $"Hoofdbeheerder:Password must be configured with at least {auth.MinimumPasswordLength} characters.";

        return null;
    }
}

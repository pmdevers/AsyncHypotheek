using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>Development-only configuration for the seeded Adviseur.</summary>
public sealed class AdviseurSeedOptions
{
    public const string SectionName = "Seed:Adviseur";

    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string Name { get; set; } = "Dev Adviseur";
}

/// <summary>
/// Development only: creates the configured Adviseur Gebruiker when it does not exist yet
/// provisioning anymore) and keeps its password in sync, both through the normal user event stream. Event
/// production is at-least-once; the projector ignores a repeated <c>UserCreated</c> for an existing email.
/// </summary>
public sealed class DevelopmentAdviseurPasswordSynchronizer(
    IServiceScopeFactory scopeFactory,
    IOptions<AdviseurSeedOptions> seedOptions,
    IOptions<AuthOptions> authOptions,
    IPasswordHasher<User> hasher,
    IKafkaProducer producer,
    ILogger<DevelopmentAdviseurPasswordSynchronizer> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    private bool _createProduced;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var seed = seedOptions.Value;
        var key = Validate(seed, authOptions.Value);

        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<Infrastructure.Storage.AppDbContext>();

            if (await SynchronizeAsync(context, key, seed.Password, stoppingToken))
                return;

            await Task.Delay(RetryDelay, stoppingToken);
        }
    }

    public async Task<bool> SynchronizeAsync(
        Infrastructure.Storage.AppDbContext context,
        UserKey key,
        string password,
        CancellationToken cancellationToken)
    {
        var user = await context.Users.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == key, cancellationToken);
        if (user is null)
        {
            if (_createProduced)
                return false;

            var subjectId = Guid.NewGuid();
            var name = string.IsNullOrWhiteSpace(seedOptions.Value.Name) ? "Dev Adviseur" : seedOptions.Value.Name.Trim();
            var template = new User { UserId = key, SubjectId = subjectId };
            await producer.ProduceAsync(
                UserProjector.EventsTopic,
                key,
                new UserCreated(subjectId, name, hasher.HashPassword(template, password), [Rol.Adviseur]),
                cancellationToken: cancellationToken);
            _createProduced = true;
            logger.PasswordSynchronized(key.ToString());
            return false;
        }

        var verification = user.PasswordHash is null
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(user, user.PasswordHash, password);

        if (verification is PasswordVerificationResult.Success)
            return true;

        var hash = hasher.HashPassword(user, password);
        await producer.ProduceAsync(
            UserProjector.EventsTopic,
            key,
            new UserPasswordChanged(hash),
            cancellationToken: cancellationToken);

        logger.PasswordSynchronized(key.ToString());
        return true;
    }

    private static UserKey Validate(AdviseurSeedOptions seed, AuthOptions auth)
    {
        if (!UserKey.TryParse(seed.Email, null, out var key))
            throw new InvalidOperationException("Seed:Adviseur:Email must be a valid email address.");

        if (string.IsNullOrWhiteSpace(seed.Password) || seed.Password.Length < auth.MinimumPasswordLength)
            throw new InvalidOperationException(
                $"Seed:Adviseur:Password must contain at least {auth.MinimumPasswordLength} characters in Development.");

        return key;
    }
}

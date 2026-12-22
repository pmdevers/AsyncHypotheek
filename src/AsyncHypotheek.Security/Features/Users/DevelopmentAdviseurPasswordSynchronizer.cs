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
}

/// <summary>
/// Keeps the configured development Adviseur password in sync through the normal user event stream.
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
            return false;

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
        if (!UserKey.TryParse($"{UserDomain.Adviseur}:{seed.Email}", null, out var key))
            throw new InvalidOperationException("Seed:Adviseur:Email must be a valid Adviseur email address.");

        if (string.IsNullOrWhiteSpace(seed.Password) || seed.Password.Length < auth.MinimumPasswordLength)
            throw new InvalidOperationException(
                $"Seed:Adviseur:Password must contain at least {auth.MinimumPasswordLength} characters in Development.");

        return key;
    }
}

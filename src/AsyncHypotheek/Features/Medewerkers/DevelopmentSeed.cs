using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.Extensions.Options;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Features.Medewerkers;

/// <summary>Configuration section <c>Seed:Medewerker</c>: the first Medewerker, development only.</summary>
public sealed class MedewerkerSeedOptions
{
    public const string SectionName = "Seed:Medewerker";

    public Guid Id { get; set; }
    public string Voornaam { get; set; } = "";
    public string Achternaam { get; set; } = "";
    public string Email { get; set; } = "";
}

/// <summary>
/// Creates the first Medewerker in development so Security can invite an Adviseur for it.
/// The id is fixed, so a restart only produces a duplicate that the projector rejects.
/// </summary>
public sealed class DevelopmentSeed(
    IServiceScopeFactory scopeFactory,
    IOptions<MedewerkerSeedOptions> options,
    ILogger<DevelopmentSeed> logger) : BackgroundService
{
    private const int Attempts = 5;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var seed = options.Value;
        if (seed.Id == Guid.Empty || string.IsNullOrWhiteSpace(seed.Email)
            || string.IsNullOrWhiteSpace(seed.Voornaam) || string.IsNullOrWhiteSpace(seed.Achternaam))
        {
            logger.LogInformation("Medewerker seed is not configured; skipping.");
            return;
        }

        var message = new MedewerkerCreated(seed.Voornaam, seed.Achternaam, Email.Create(seed.Email));
        for (var attempt = 1; attempt <= Attempts; attempt++)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var producer = scope.ServiceProvider.GetRequiredService<IKafkaProducer>();
                await producer.ProduceAsync(MedewerkerProjector.EventsTopic, MedewerkerId.From(seed.Id), message,
                    cancellationToken: stoppingToken);
                logger.LogInformation("Seeded development Medewerker {MedewerkerId}", seed.Id);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex) when (attempt < Attempts)
            {
                logger.LogWarning(ex, "Seeding the development Medewerker failed (attempt {Attempt}); retrying", attempt);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Seeding the development Medewerker failed");
            }
        }
    }
}

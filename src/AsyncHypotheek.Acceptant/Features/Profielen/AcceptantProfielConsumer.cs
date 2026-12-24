using AsyncHypotheek.Acceptant.Domain.Abstractions;
using AsyncHypotheek.Acceptant.Domain;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using MinimalKafka;

namespace AsyncHypotheek.Acceptant.Features.Profielen;

/// <summary>
/// Consumes the compacted <c>user-rollen</c> topic and upserts the <see cref="AcceptantProfiel"/> (ADR 0013).
/// Last snapshot wins; applying the same snapshot twice gives the same profile, so duplicate delivery and replays
/// are harmless (at-least-once, never assumed exactly-once). A snapshot without the Acceptant role deactivates an
/// existing profile and never creates one. Invalid snapshots are logged and skipped (no retry can fix them, no
/// DLQ); unknown roles are ignored. The profile can be rebuilt by replaying the topic with a fresh consumer group.
/// </summary>
public static class AcceptantProfielConsumer
{
    public const string Rol = GebruikerRollen.Acceptant;

    public static async Task HandleAsync(KafkaContext context)
    {
        var services = context.RequestServices;
        await VerwerkAsync(
            services.GetRequiredService<IUnitOfWork>(),
            services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AcceptantProfielConsumer)),
            UserRollenBericht.LeesSleutel(context.Key),
            context.Value is null ? null : UserRollenBericht.Lees(context),
            tombstone: context.Value is null,
            (services.GetService<TimeProvider>() ?? TimeProvider.System).GetUtcNow(),
            context.CancellationToken);
    }

    public static async Task VerwerkAsync(
        IUnitOfWork unitOfWork, ILogger logger, Guid? sleutel, UserRollen? bericht, bool tombstone,
        DateTimeOffset nu, CancellationToken cancellationToken)
    {
        var repository = unitOfWork.GetRepository<AcceptantProfiel, AcceptantId>();

        if (tombstone)
        {
            // A removed key means "no role": deactivate a known profile, never create one.
            if (sleutel is { } verwijderd && verwijderd != Guid.Empty)
                await DeactiveerAsync(unitOfWork, repository, AcceptantId.From(verwijderd), nu, cancellationToken);
            else
                logger.SnapshotOvergeslagen("sleutel ontbreekt");
            return;
        }

        if (!UserRollenSnapshot.TryEvaluate(sleutel, bericht, Rol, out var snapshot, out var reden))
        {
            logger.SnapshotOvergeslagen(reden!);
            return;
        }

        var id = AcceptantId.From(snapshot!.UserId);
        if (!snapshot.Actief)
        {
            await DeactiveerAsync(unitOfWork, repository, id, nu, cancellationToken, snapshot);
            return;
        }

        repository.Add(new AcceptantProfiel
        {
            UserId = id,
            Email = snapshot.Email,
            Voornaam = snapshot.Voornaam,
            Achternaam = snapshot.Achternaam,
            Actief = true,
            Bijgewerkt = nu,
        });
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static async Task DeactiveerAsync(
        IUnitOfWork unitOfWork, IRepository<AcceptantProfiel, AcceptantId> repository, AcceptantId id, DateTimeOffset nu,
        CancellationToken cancellationToken, ProfielSnapshot? snapshot = null)
    {
        var bestaand = await repository.TryFindAsync(id, cancellationToken);
        if (bestaand is null)
            return;

        repository.Add(new AcceptantProfiel
        {
            UserId = id,
            Email = snapshot?.Email ?? bestaand.Email,
            Voornaam = snapshot?.Voornaam ?? bestaand.Voornaam,
            Achternaam = snapshot?.Achternaam ?? bestaand.Achternaam,
            Actief = false,
            Bijgewerkt = nu,
        });
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

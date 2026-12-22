using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AsyncHypotheek.Aanvragen.Infrastructure.Storage;

public sealed class AanvragenTransacties(IDbContextFactory<AanvragenDbContext> factory)
{
    internal async Task VoerUitAsync(Func<AanvragenDbContext, CancellationToken, Task> actie, CancellationToken ct)
    {
        const int laatstePoging = 4;
        for (var poging = 0; poging <= laatstePoging; poging++)
        {
            try
            {
                await using var db = await factory.CreateDbContextAsync(ct);
                await using var transactie = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                await actie(db, ct);
                await db.SaveChangesAsync(ct);
                await transactie.CommitAsync(ct);
                return;
            }
            catch (Exception ex) when (poging < laatstePoging && IsConflict(ex))
            {
                // Retry from a fresh snapshot, not with tracked entities from the failed attempt.
                await Task.Delay(TimeSpan.FromMilliseconds(20 * (poging + 1)), ct);
            }
        }
    }

    private static bool IsConflict(Exception ex)
    {
        for (Exception? oorzaak = ex; oorzaak is not null; oorzaak = oorzaak.InnerException)
        {
            if (oorzaak is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure
                or PostgresErrorCodes.DeadlockDetected or PostgresErrorCodes.UniqueViolation })
                return true;
        }
        return false;
    }
}

using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Infrastructure.Storage;

/// <summary>Draws the next volgnummer of a year for the Dossiernummer.</summary>
public interface IDossiernummerTeller
{
    Task<int> VolgendeAsync(int jaar, CancellationToken cancellationToken = default);
}

/// <summary>Counter row: one per year.</summary>
public sealed class DossiernummerTeller
{
    public int Jaar { get; init; }
    public int LaatsteVolgnummer { get; set; }
}

/// <summary>
/// Atomic per-year counter in Postgres. A single upsert statement increments and returns the value,
/// so concurrent callers never get the same number. Gaps are possible (e.g. when producing fails).
/// </summary>
public sealed class PostgresDossiernummerTeller(AppDbContext db) : IDossiernummerTeller
{
    public async Task<int> VolgendeAsync(int jaar, CancellationToken cancellationToken = default)
    {
        var volgnummers = await db.Database
            .SqlQuery<int>($"""
                INSERT INTO "DossiernummerTellers" ("Jaar", "LaatsteVolgnummer")
                VALUES ({jaar}, 1)
                ON CONFLICT ("Jaar") DO UPDATE
                SET "LaatsteVolgnummer" = "DossiernummerTellers"."LaatsteVolgnummer" + 1
                RETURNING "LaatsteVolgnummer" AS "Value"
                """)
            .ToListAsync(cancellationToken);
        return volgnummers.Single();
    }
}

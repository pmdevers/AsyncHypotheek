using System.Globalization;

namespace AsyncHypotheek.Domain.Entities;

/// <summary>
/// Friendly reference number of a <see cref="Dossier"/>: <c>{jaar}-{volgnummer:D6}</c>, e.g. <c>2026-000123</c>.
/// The sequence restarts each (Dutch) calendar year.
/// </summary>
public static class Dossiernummer
{
    public const string TimeZoneId = "Europe/Amsterdam";

    private static readonly TimeZoneInfo Amsterdam = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    /// <summary>The local Dutch calendar year of the given moment.</summary>
    public static int JaarVan(DateTimeOffset moment)
        => TimeZoneInfo.ConvertTime(moment, Amsterdam).Year;

    public static string Format(int jaar, int volgnummer)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(volgnummer, 1);
        return string.Create(CultureInfo.InvariantCulture, $"{jaar}-{volgnummer:D6}");
    }
}

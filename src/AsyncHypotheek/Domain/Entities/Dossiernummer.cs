using System.Globalization;

namespace AsyncHypotheek.Domain.Entities;

/// <summary>
/// Friendly reference number of a <see cref="Dossier"/>: <c>{jaar}-{partitie+1}-{offset+1:D6}</c>, e.g. <c>2026-3-000417</c>,
/// derived from the Kafka partition and offset of the DossierCreated event (gaps are accepted).
/// </summary>
public static class Dossiernummer
{
    public const string TimeZoneId = "Europe/Amsterdam";

    private static readonly TimeZoneInfo Amsterdam = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    /// <summary>The local Dutch calendar year of the given moment.</summary>
    public static int JaarVan(DateTimeOffset moment)
        => TimeZoneInfo.ConvertTime(moment, Amsterdam).Year;

    public static string Format(int jaar, int partition, long offset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(partition);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        return string.Create(CultureInfo.InvariantCulture, $"{jaar}-{partition + 1}-{offset + 1:D6}");
    }
}

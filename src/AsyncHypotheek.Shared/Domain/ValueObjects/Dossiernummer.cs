using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Serialization;
using AsyncHypotheek.Domain.Abstractions;

namespace AsyncHypotheek.Shared.Domain.ValueObjects;

/// <summary>A dossier reference as issued, including the empty value in historical records.</summary>
[JsonConverter(typeof(ValueObjectJsonConverter))]
[ValueObjectExample("2026-3-000417")]
public sealed record Dossiernummer : IValueObject<Dossiernummer>
{
    private Dossiernummer(string value) => Value = value;

    public string Value { get; }

    public static Dossiernummer Empty => new(string.Empty);

    private static readonly TimeZoneInfo Amsterdam = TimeZoneInfo.FindSystemTimeZoneById("Europe/Amsterdam");

    public static Dossiernummer Create(DateTimeOffset moment, int partition, long offset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(partition);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);

        var jaar = TimeZoneInfo.ConvertTime(moment, Amsterdam).Year;
        return new(string.Create(CultureInfo.InvariantCulture, $"{jaar}-{partition + 1L}-{checked(offset + 1):D6}"));
    }

    public static Dossiernummer VanAanvraagvolgnummer(long volgnummer)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(volgnummer);
        return new(string.Create(CultureInfo.InvariantCulture, $"A-{volgnummer:D8}"));
    }

    public static Dossiernummer Parse(string value)
        => TryParse(value, null, out var nummer) ? nummer : throw new ArgumentNullException(nameof(value));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, [MaybeNullWhen(false)] out Dossiernummer result)
    {
        result = s switch
        {
            null => null,
            "" => Empty,
            _ => new(s)
        };
        return result is not null;
    }

    public override string ToString() => Value;
}

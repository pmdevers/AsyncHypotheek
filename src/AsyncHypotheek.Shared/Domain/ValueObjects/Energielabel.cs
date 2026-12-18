using AsyncHypotheek.Domain.Abstractions;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace AsyncHypotheek.Shared.Domain.ValueObjects;

[JsonConverter(typeof(ValueObjectJsonConverter))]
[ValueObjectExample("A")]
public sealed record Energielabel(string Label) : IValueObject<Energielabel>
{
    public string Label { get; init; } = Validate(Label);

    public static Energielabel A4 => new("A++++");
    public static Energielabel A3 => new("A+++");
    public static Energielabel A2 => new("A++");
    public static Energielabel A1 => new("A+");
    public static Energielabel A => new("A");
    public static Energielabel B => new("B");
    public static Energielabel C => new("C");
    public static Energielabel D => new("D");
    public static Energielabel E => new("E");
    public static Energielabel F => new("F");
    public static Energielabel Unknown => new("?");
    public static Energielabel Empty => new(string.Empty);

    public override string ToString()
        => Label;

    public static Energielabel Parse(string value)
        => Parse(value, null);

    public static Energielabel Parse(string value, IFormatProvider? formatProvider)
        => TryParse(value, formatProvider, out var result)
            ? result
            : throw new FormatException($"'{value}' is not a valid energy label.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, [MaybeNullWhen(false)] out Energielabel result)
    {
        result = s switch
        {
            null or "" => Empty,
            "?" => Unknown,
            "A++++" => A4,
            "A+++" => A3,
            "A++" => A2,
            "A+" => A1,
            "A" => A,
            "B" => B,
            "C" => C,
            "D" => D,
            "E" => E,
            "F" => F,
            _ => null
        };

        return result is not null;
    }

    private static string Validate(string label)
    {
        if (label is "" or "?" or "A++++" or "A+++" or "A++" or "A+" or "A" or "B" or "C" or "D" or "E" or "F")
        {
            return label;
        }

        throw new ArgumentException($"'{label}' is not a valid energy label.", nameof(label));
    }
}

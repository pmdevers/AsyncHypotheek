using AsyncHypotheek.Domain.Abstractions;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Serialization;

namespace AsyncHypotheek.Shared.Domain.ValueObjects;

[JsonConverter(typeof(ValueObjectJsonConverter))]
[ValueObjectExample("12")]
public readonly record struct Months(int Value) : IValueObject<Months>
{
    public int Value { get; init; }
        = Value < 0
        ? throw new ArgumentOutOfRangeException(nameof(Value), "Months cannot be negative.")
        : Value;

    public static Months Create(int value)
        => new(value);

    public override string ToString()
        => Value.ToString(CultureInfo.InvariantCulture);

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, [MaybeNullWhen(false)] out Months result)
    {
        if (!int.TryParse(s, NumberStyles.Integer, formatProvider, out var value) || value < 0)
        {
            result = default;
            return false;
        }

        result = new Months(value);
        return true;
    }

    public static implicit operator int(Months value) => value.Value;
    public static implicit operator Months(int value) => new(value);
}

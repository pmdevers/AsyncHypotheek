using AsyncHypotheek.Domain.Abstractions;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Serialization;

namespace AsyncHypotheek.Shared.Domain.ValueObjects;

[JsonConverter(typeof(ValueObjectJsonConverter))]
[ValueObjectExample("1000.00")]
public readonly record struct Amount(decimal Value) : IValueObject<Amount>
{
    public static Amount Zero => new(0);
    public static Amount One => new(1);
    public static Amount Max => new(decimal.MaxValue);
    public static Amount Min => new(decimal.MinValue);

    public static Amount Create(decimal value)
        => new(value);

    public override string ToString()
        => Value.ToString(CultureInfo.InvariantCulture);

    public static Amount Parse(string value)
        => Parse(value, null);

    public static Amount Parse(string value, IFormatProvider? formatProvider)
        => TryParse(value, formatProvider, out var result)
            ? result
            : throw new FormatException($"'{value}' is not a valid amount.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, [MaybeNullWhen(false)] out Amount result)
    {
        if (!decimal.TryParse(s, NumberStyles.Number, formatProvider ?? CultureInfo.InvariantCulture, out var value))
        {
            result = default;
            return false;
        }

        result = new Amount(value);
        return true;
    }

    public static Amount operator +(Amount left, Amount right) => new(left.Value + right.Value);
    public static Amount operator -(Amount left, Amount right) => new(left.Value - right.Value);
    public static Amount operator *(Amount left, decimal right) => new(left.Value * right);
    public static Amount operator /(Amount left, decimal right) => new(left.Value / right);
    public static Amount operator *(Amount left, Percentage right) => new(left.Value * right.Value);
    public static Amount operator /(Amount left, Percentage right) => new(left.Value / right.Value);

    public static implicit operator Amount(decimal value) => new(value);
    public static explicit operator decimal(Amount value) => value.Value;
}

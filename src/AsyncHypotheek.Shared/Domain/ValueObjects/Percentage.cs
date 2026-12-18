using AsyncHypotheek.Domain.Abstractions;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Serialization;

namespace AsyncHypotheek.Shared.Domain.ValueObjects;

[JsonConverter(typeof(ValueObjectJsonConverter))]
[ValueObjectExample("5%")]
public readonly record struct Percentage : IValueObject<Percentage>
{
    private Percentage(decimal value)
    {
        Value = value;
    }

    public decimal Value { get; }

    public static Percentage Zero => new(0m);
    public static Percentage One => new(1m);

    public static Percentage Create(decimal percentagePoints)
        => FromRatio(percentagePoints / 100m);

    public static Percentage FromRatio(decimal ratio)
        => new(ratio);

    public override string ToString()
        => $"{(Value * 100m).ToString(CultureInfo.InvariantCulture)}%";

    public static Percentage Parse(string value)
        => Parse(value, null);

    public static Percentage Parse(string value, IFormatProvider? formatProvider)
        => TryParse(value, formatProvider, out var result)
            ? result
            : throw new FormatException($"'{value}' is not a valid percentage.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, [MaybeNullWhen(false)] out Percentage result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(s))
        {
            return false;
        }

        var input = s.Trim();
        var divisor = 100m;
        if (input.EndsWith('‰'))
        {
            input = input[..^1].TrimEnd();
            divisor = 1000m;
        }
        else if (input.EndsWith('%'))
        {
            input = input[..^1].TrimEnd();
        }

        if (!decimal.TryParse(input, NumberStyles.Number, formatProvider ?? CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        result = FromRatio(value / divisor);
        return true;
    }

    public static bool TryParse([NotNullWhen(true)] string? s, [MaybeNullWhen(false)] out Percentage result)
        => TryParse(s, null, out result);

    public static implicit operator Percentage(decimal percentagePoints)
        => Create(percentagePoints);

    public static explicit operator decimal(Percentage value)
        => value.Value;

    public static Percentage operator +(Percentage value) => value;
    public static Percentage operator -(Percentage value) => FromRatio(-value.Value);
    public static Percentage operator +(Percentage left, Percentage right) => FromRatio(left.Value + right.Value);
    public static Percentage operator -(Percentage left, Percentage right) => FromRatio(left.Value - right.Value);
    public static Percentage operator *(Percentage left, Percentage right) => FromRatio(left.Value * right.Value);
    public static Percentage operator /(Percentage left, Percentage right) => FromRatio(left.Value / right.Value);
    public static Percentage operator *(Percentage left, decimal right) => FromRatio(left.Value * right);
    public static Percentage operator /(Percentage left, decimal right) => FromRatio(left.Value / right);
    public static Percentage operator ++(Percentage value) => FromRatio(value.Value + 1m);
    public static Percentage operator --(Percentage value) => FromRatio(value.Value - 1m);

    public static bool operator >(Percentage left, Percentage right) => left.Value > right.Value;
    public static bool operator >=(Percentage left, Percentage right) => left.Value >= right.Value;
    public static bool operator <(Percentage left, Percentage right) => left.Value < right.Value;
    public static bool operator <=(Percentage left, Percentage right) => left.Value <= right.Value;
}

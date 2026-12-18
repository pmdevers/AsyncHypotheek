using AsyncHypotheek.Domain.Abstractions;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace AsyncHypotheek.Shared.Domain.ValueObjects;

[JsonConverter(typeof(ValueObjectJsonConverter))]
[ValueObjectExample("EUR")]
public readonly record struct Currency(string Symbol, string Code, string Name) : IValueObject<Currency>
{
    public string Symbol { get; init; }
        = string.IsNullOrWhiteSpace(Symbol)
        ? throw new ArgumentException("Currency symbol cannot be empty.", nameof(Symbol))
        : Symbol;

    public string Code { get; init; }
        = string.IsNullOrWhiteSpace(Code)
        ? throw new ArgumentException("Currency code cannot be empty.", nameof(Code))
        : Code;

    public string Name { get; init; }
        = string.IsNullOrWhiteSpace(Name)
        ? throw new ArgumentException("Currency name cannot be empty.", nameof(Name))
        : Name;

    public static Currency Euro => new("€", "EUR", "Euro");
    public static Currency Dollar => new("$", "USD", "United States Dollar");

    public static Currency Create(string symbol, string code, string name)
        => new(symbol, code, name);

    public override string ToString()
        => Code;

    public static Currency Parse(string value)
        => Parse(value, null);

    public static Currency Parse(string value, IFormatProvider? formatProvider)
        => TryParse(value, formatProvider, out var result)
            ? result
            : throw new FormatException($"'{value}' is not a supported currency.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, [MaybeNullWhen(false)] out Currency result)
    {
        result = s?.Trim().ToUpperInvariant() switch
        {
            "€" or "EUR" => Euro,
            "$" or "USD" => Dollar,
            _ => default
        };

        return result != default;
    }
}

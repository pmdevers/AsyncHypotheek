using AsyncHypotheek.Domain.Abstractions;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace AsyncHypotheek.Shared.Domain.ValueObjects;

[JsonConverter(typeof(ValueObjectJsonConverter))]
[ValueObjectExample("EUR 1000.00")]
public readonly record struct Money(Currency Currency, Amount Amount) : IValueObject<Money>
{
    public Money(string currency, decimal amount)
        : this(Currency.Parse(currency), Amount.Create(amount))
    {
    }

    public static Money Create(Currency currency, Amount amount)
        => new(currency, amount);

    public static Money Create(string currency, decimal amount)
        => new(Currency.Parse(currency), Amount.Create(amount));

    public override string ToString()
        => $"{Currency.Code} {Amount}";

    public static Money Parse(string value)
        => Parse(value, null);

    public static Money Parse(string value, IFormatProvider? formatProvider)
        => TryParse(value, formatProvider, out var result)
            ? result
            : throw new FormatException($"'{value}' is not a valid money value.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, [MaybeNullWhen(false)] out Money result)
    {
        var parts = s?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts is not { Length: 2 }
            || !Currency.TryParse(parts[0], formatProvider, out var currency)
            || !Amount.TryParse(parts[1], formatProvider, out var amount))
        {
            result = default;
            return false;
        }

        result = new Money(currency, amount);
        return true;
    }
}

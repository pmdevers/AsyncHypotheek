using AsyncHypotheek.Domain.Abstractions;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace AsyncHypotheek.Shared.Domain.ValueObjects;

[JsonConverter(typeof(ValueObjectJsonConverter))]
[ValueObjectExample("example")]
public readonly record struct NonEmptyString(string Value) : IValueObject<NonEmptyString>
{
    public string Value { get; init; }
        = string.IsNullOrWhiteSpace(Value)
        ? throw new ArgumentNullException(nameof(Value))
        : Value;

    public static NonEmptyString Create(string value)
        => new(value);

    public override string ToString()
        => Value;

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, [MaybeNullWhen(false)] out NonEmptyString result)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            result = default;
            return false;
        }
        result = new NonEmptyString(s);
        return true;
    }

    public static implicit operator string(NonEmptyString value) => value.Value;
    public static implicit operator NonEmptyString(string value) => new(value);
}

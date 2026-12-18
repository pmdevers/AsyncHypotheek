using AsyncHypotheek.Acceptant.Domain.Abstractions;
using System.Diagnostics.CodeAnalysis;
using System.Net.Mail;
using System.Text.Json.Serialization;

namespace AsyncHypotheek.Acceptant.Domain.ValueObjects;

[JsonConverter(typeof(ValueObjectJsonConverter))]
[ValueObjectExample("jane.doe@example.com")]
public readonly record struct Email(string Value) : IValueObject<Email>
{
    public string Value { get; init; }
        = Validate(Value);

    public static Email Create(string value)
        => new(value);

    public override string ToString()
        => Value;

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, [MaybeNullWhen(false)] out Email result)
    {
        if (!IsValid(s))
        {
            result = default;
            return false;
        }

        result = new Email(s);
        return true;
    }

    public static implicit operator string(Email value) => value.Value;
    public static implicit operator Email(string value) => new(value);

    private static string Validate(string value)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(value);

        if (!IsValid(value))
        {
            throw new ArgumentException($"'{value}' is not a valid email address.", nameof(value));
        }

        return value;
    }

    private static bool IsValid([NotNullWhen(true)] string? value)
        => !string.IsNullOrWhiteSpace(value)
            && MailAddress.TryCreate(value, out var address)
            && address is not null
            && string.Equals(address.Address, value, StringComparison.Ordinal);
}

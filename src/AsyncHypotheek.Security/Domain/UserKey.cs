using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace AsyncHypotheek.Security.Domain;

/// <summary>Identity of a Gebruiker: the normalized (trimmed, lower-cased) email, unique across all roles.</summary>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct UserKey(Email Email) : IValueObject<UserKey>
{
    public static UserKey Create(string email)
        => new(Email.Create(Normalize(email)));

    public override string ToString()
        => Email.Value;

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, [MaybeNullWhen(false)] out UserKey result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(s) || !Email.TryParse(Normalize(s), null, out var email))
            return false;

        result = new UserKey(email);
        return true;
    }

    public static UserKey Parse(string s)
        => TryParse(s, null, out var result) ? result : throw new FormatException($"'{s}' is not a valid user key.");

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}

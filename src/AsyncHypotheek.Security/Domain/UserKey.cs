using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace AsyncHypotheek.Security.Domain;

/// <summary>Identity of a user: the domain plus the (lower-cased) email, unique per domain.</summary>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct UserKey(UserDomain Domain, Email Email) : IValueObject<UserKey>
{
    public static UserKey Create(UserDomain domain, string email)
        => new(domain, Email.Create(email.Trim().ToLowerInvariant()));

    public override string ToString()
        => $"{Domain.ToString().ToLowerInvariant()}:{Email.Value}";

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, [MaybeNullWhen(false)] out UserKey result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(s))
            return false;

        var separator = s.IndexOf(':');
        if (separator <= 0)
            return false;

        if (!Enum.TryParse<UserDomain>(s[..separator], ignoreCase: true, out var domain) || !Enum.IsDefined(domain))
            return false;

        var email = s[(separator + 1)..].Trim().ToLowerInvariant();
        if (!Email.TryParse(email, null, out var parsedEmail))
            return false;

        result = new UserKey(domain, parsedEmail);
        return true;
    }

    public static UserKey Parse(string s)
        => TryParse(s, null, out var result) ? result : throw new FormatException($"'{s}' is not a valid user key.");
}

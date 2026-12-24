using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>Issues and redeems single-use set-password tokens (stored hashed).</summary>
public class PasswordTokenService(AppDbContext context, TimeProvider time, IOptions<AuthOptions> options)
{
    public sealed record IssuedToken(string Token, DateTimeOffset ExpiresAt);

    /// <summary>Adds a new token to the context; the caller saves it.</summary>
    public IssuedToken Issue(UserKey user)
    {
        var now = time.GetUtcNow();
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var expiresAt = now + options.Value.InviteLifetime;
        context.PasswordTokens.Add(new PasswordToken
        {
            TokenHash = Hash(token),
            UserId = user,
            IssuedAt = now,
            ExpiresAt = expiresAt,
        });
        return new IssuedToken(token, expiresAt);
    }

    /// <summary>Marks every outstanding token of the user consumed (reissue); the caller saves.</summary>
    public async Task InvalidateOutstandingAsync(UserKey user, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var outstanding = await context.PasswordTokens
            .Where(x => x.UserId == user && x.ConsumedAt == null && x.ExpiresAt > now)
            .ToListAsync(cancellationToken);
        foreach (var token in outstanding)
            token.ConsumedAt = now;
    }

    public Task<bool> HasOutstandingAsync(UserKey user, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        return context.PasswordTokens.AnyAsync(
            x => x.UserId == user && x.ConsumedAt == null && x.ExpiresAt > now, cancellationToken);
    }

    /// <summary>The unconsumed, unexpired token row for <paramref name="token"/>, or null.</summary>
    public async Task<PasswordToken?> FindValidAsync(string token, CancellationToken cancellationToken)
    {
        var hash = Hash(token);
        var now = time.GetUtcNow();
        var row = await context.PasswordTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        return row is null || row.ConsumedAt is not null || row.ExpiresAt <= now ? null : row;
    }

    public async Task ConsumeAsync(PasswordToken row, CancellationToken cancellationToken)
    {
        row.ConsumedAt = time.GetUtcNow();
        await context.SaveChangesAsync(cancellationToken);
    }

    public static string Hash(string token)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Infrastructure.Storage;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace AsyncHypotheek.Security.Features.Auth;

public sealed record IssuedSession(string AccessToken, string RefreshToken, AccessTokenClaims Claims, DateTimeOffset SessionExpiresAt);

public enum RefreshStatus
{
    Refreshed,

    /// <summary>Unknown, revoked or reused token (a reuse revokes the whole session).</summary>
    Invalid,
    Expired,
}

public sealed record RefreshResult(RefreshStatus Status, IssuedSession? Session);

/// <summary>Creates sessions and rotates opaque refresh tokens with reuse detection.</summary>
public class SessionService(
    AppDbContext context,
    SigningKeyRing keys,
    TimeProvider time,
    IOptions<AuthOptions> options)
{
    public Task<User?> FindUserAsync(UserKey key, CancellationToken cancellationToken)
        => context.Users.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == key, cancellationToken);

    public async Task<IssuedSession> StartAsync(User user, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        return await IssueAsync(user, Guid.NewGuid(), now + options.Value.SessionLifetime, now, cancellationToken);
    }

    public async Task<RefreshResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var hash = Hash(refreshToken);
        var row = await context.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (row is null)
            return new RefreshResult(RefreshStatus.Invalid, null);

        if (row.ConsumedAt is not null || row.RevokedAt is not null)
        {
            // Replay of a rotated or revoked token: assume theft and end the whole session.
            await RevokeAsync(row.SessionId, cancellationToken);
            return new RefreshResult(RefreshStatus.Invalid, null);
        }

        if (now >= row.SessionExpiresAt)
            return new RefreshResult(RefreshStatus.Expired, null);

        var user = await context.Users.FindAsync([row.UserId], cancellationToken);
        // A deactivated or role-less user can no longer refresh; the roles in the new token are the current ones.
        if (user is null || user.Gedeactiveerd || user.Rollen.Length == 0)
        {
            await RevokeAsync(row.SessionId, cancellationToken);
            return new RefreshResult(RefreshStatus.Invalid, null);
        }

        row.ConsumedAt = now;
        var session = await IssueAsync(user, row.SessionId, row.SessionExpiresAt, now, cancellationToken);
        return new RefreshResult(RefreshStatus.Refreshed, session);
    }

    public async Task RevokeAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var tokens = await context.RefreshTokens
            .Where(x => x.SessionId == sessionId && x.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in tokens)
            token.RevokedAt = now;
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Revokes every session of a user (role removed, deactivated, password changed by configuration).</summary>
    public async Task RevokeUserSessionsAsync(UserKey user, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var tokens = await context.RefreshTokens
            .Where(x => x.UserId == user && x.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in tokens)
            token.RevokedAt = now;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Guid?> FindSessionAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = Hash(refreshToken);
        return await context.RefreshTokens
            .Where(x => x.TokenHash == hash)
            .Select(x => (Guid?)x.SessionId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> IsRevokedAsync(Guid sessionId, CancellationToken cancellationToken)
        => context.RefreshTokens.AnyAsync(x => x.SessionId == sessionId && x.RevokedAt != null, cancellationToken);

    private async Task<IssuedSession> IssueAsync(User user, Guid sessionId, DateTimeOffset sessionExpiresAt, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var expiresAt = now + options.Value.AccessTokenLifetime;
        if (expiresAt > sessionExpiresAt)
            expiresAt = sessionExpiresAt;

        var claims = new AccessTokenClaims(
            user.SubjectId, user.Rollen, user.UserId.Email.Value, user.Name.Value, sessionId, now, expiresAt);
        var signingKey = await keys.GetSigningKeyAsync(cancellationToken);
        var accessToken = JwtTokenService.Issue(claims, signingKey, options.Value);

        var refreshToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        context.RefreshTokens.Add(new RefreshToken
        {
            TokenHash = Hash(refreshToken),
            SessionId = sessionId,
            UserId = user.UserId,
            IssuedAt = now,
            SessionExpiresAt = sessionExpiresAt,
        });
        await context.SaveChangesAsync(cancellationToken);

        return new IssuedSession(accessToken, refreshToken, claims, sessionExpiresAt);
    }

    public static string Hash(string token)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

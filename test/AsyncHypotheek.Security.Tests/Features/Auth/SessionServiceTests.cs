using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Security.Tests.Features.Auth;

public class SessionServiceTests
{
    public class Refresh
    {
        [Test]
        public async Task RotatesRefreshTokenAndKeepsSession()
        {
            using var h = new IdentityHarness();
            var user = await h.AddUserAsync();
            var first = await h.Sessions.StartAsync(user, CancellationToken.None);

            h.Time.Advance(TimeSpan.FromMinutes(14));
            var result = await h.Sessions.RefreshAsync(first.RefreshToken, CancellationToken.None);

            await Assert.That(result.Status).IsEqualTo(RefreshStatus.Refreshed);
            await Assert.That(result.Session!.RefreshToken).IsNotEqualTo(first.RefreshToken);
            await Assert.That(result.Session.Claims.SessionId).IsEqualTo(first.Claims.SessionId);
            await Assert.That(result.Session.SessionExpiresAt).IsEqualTo(first.SessionExpiresAt);
            await Assert.That(result.Session.Claims.ExpiresAt).IsGreaterThan(first.Claims.ExpiresAt);
        }

        [Test]
        public async Task StoresOnlyTheHashOfTheRefreshToken()
        {
            using var h = new IdentityHarness();
            var session = await h.Sessions.StartAsync(await h.AddUserAsync(), CancellationToken.None);

            var hashes = await h.Db.RefreshTokens.Select(x => x.TokenHash).ToListAsync();

            await Assert.That(hashes.Count).IsEqualTo(1);
            await Assert.That(hashes[0]).IsNotEqualTo(session.RefreshToken);
            await Assert.That(hashes[0]).IsEqualTo(SessionService.Hash(session.RefreshToken));
        }

        [Test]
        public async Task RevokesSessionWhenRotatedTokenIsReused()
        {
            using var h = new IdentityHarness();
            var first = await h.Sessions.StartAsync(await h.AddUserAsync(), CancellationToken.None);
            var second = (await h.Sessions.RefreshAsync(first.RefreshToken, CancellationToken.None)).Session!;

            var replay = await h.Sessions.RefreshAsync(first.RefreshToken, CancellationToken.None);
            var afterReplay = await h.Sessions.RefreshAsync(second.RefreshToken, CancellationToken.None);

            await Assert.That(replay.Status).IsEqualTo(RefreshStatus.Invalid);
            await Assert.That(afterReplay.Status).IsEqualTo(RefreshStatus.Invalid);
            await Assert.That(await h.Sessions.IsRevokedAsync(first.Claims.SessionId, CancellationToken.None)).IsTrue();
        }

        [Test]
        public async Task RejectsUnknownToken()
        {
            using var h = new IdentityHarness();
            var result = await h.Sessions.RefreshAsync("onbekend", CancellationToken.None);
            await Assert.That(result.Status).IsEqualTo(RefreshStatus.Invalid);
        }

        [Test]
        public async Task StopsAtAbsoluteSessionLifetimeEvenWhenRotatedInTime()
        {
            using var h = new IdentityHarness();
            var session = await h.Sessions.StartAsync(await h.AddUserAsync(), CancellationToken.None);

            // Rotate every 10 minutes for just under 12 hours: allowed.
            for (var i = 0; i < 71; i++)
            {
                h.Time.Advance(TimeSpan.FromMinutes(10));
                var step = await h.Sessions.RefreshAsync(session.RefreshToken, CancellationToken.None);
                await Assert.That(step.Status).IsEqualTo(RefreshStatus.Refreshed);
                session = step.Session!;
            }

            h.Time.Advance(TimeSpan.FromMinutes(10));
            var last = await h.Sessions.RefreshAsync(session.RefreshToken, CancellationToken.None);

            await Assert.That(last.Status).IsEqualTo(RefreshStatus.Expired);
        }

        [Test]
        public async Task CapsAccessTokenAtSessionEnd()
        {
            using var h = new IdentityHarness();
            var session = await h.Sessions.StartAsync(await h.AddUserAsync(), CancellationToken.None);
            h.Time.Advance(TimeSpan.FromHours(12) - TimeSpan.FromMinutes(5));

            var result = await h.Sessions.RefreshAsync(session.RefreshToken, CancellationToken.None);

            await Assert.That(result.Session!.Claims.ExpiresAt).IsEqualTo(session.SessionExpiresAt);
        }
    }

    public class Revoke
    {
        [Test]
        public async Task InvalidatesAllTokensOfTheSession()
        {
            using var h = new IdentityHarness();
            var session = await h.Sessions.StartAsync(await h.AddUserAsync(), CancellationToken.None);

            await h.Sessions.RevokeAsync(session.Claims.SessionId, CancellationToken.None);
            var result = await h.Sessions.RefreshAsync(session.RefreshToken, CancellationToken.None);

            await Assert.That(result.Status).IsEqualTo(RefreshStatus.Invalid);
        }
    }
}

using AsyncHypotheek.Security.Infrastructure.Tokens;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Security.Features.Auth;

/// <summary>
/// Sliding-window login limiter, per IP and per email (both must be under the limit).
/// In-memory: the limit applies per Security instance.
/// </summary>
public sealed class LoginRateLimiter(TimeProvider time, IOptions<AuthOptions> options)
{
    private readonly Dictionary<string, Queue<DateTimeOffset>> _attempts = [];
    private readonly Lock _gate = new();

    public bool TryAcquire(string ip, string email, out TimeSpan retryAfter)
    {
        var now = time.GetUtcNow();
        var window = options.Value.LoginWindow;
        var limit = options.Value.LoginAttemptsPerWindow;
        var keys = new[] { $"ip:{ip}", $"email:{email.Trim().ToLowerInvariant()}" };

        lock (_gate)
        {
            foreach (var stale in _attempts.Where(x => x.Value.Count == 0 || now - x.Value.Peek() >= window).Select(x => x.Key).ToList())
                _attempts.Remove(stale);

            retryAfter = TimeSpan.Zero;
            foreach (var key in keys)
            {
                if (_attempts.TryGetValue(key, out var queue) && queue.Count >= limit)
                {
                    var wait = queue.Peek() + window - now;
                    retryAfter = wait > retryAfter ? wait : retryAfter;
                }
            }

            if (retryAfter > TimeSpan.Zero)
                return false;

            foreach (var key in keys)
            {
                if (!_attempts.TryGetValue(key, out var queue))
                    _attempts[key] = queue = new Queue<DateTimeOffset>();
                queue.Enqueue(now);
            }

            return true;
        }
    }
}

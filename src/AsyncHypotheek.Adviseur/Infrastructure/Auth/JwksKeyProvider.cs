using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Adviseur.Infrastructure.Auth;

public interface IJwksKeyProvider
{
    /// <summary>Returns the public key for <paramref name="kid"/>, or null when it is not (or no longer) published.</summary>
    Task<RSA?> GetKeyAsync(string kid, CancellationToken cancellationToken);
}

/// <summary>
/// Caches Security's JWKS (ADR 0001 amendment: the only allowed service-to-service HTTP call).
/// Refetches on a timer and on an unknown <c>kid</c>, both rate-limited; when Security is
/// unreachable the last good key set keeps being used.
/// </summary>
public sealed class JwksKeyProvider(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    TimeProvider time,
    IOptions<AuthOptions> options,
    ILogger<JwksKeyProvider> logger) : IJwksKeyProvider
{
    public const string HttpClientName = "security-jwks";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private IReadOnlyDictionary<string, RSA> _keys = new Dictionary<string, RSA>();
    private DateTimeOffset? _lastSuccess;
    private DateTimeOffset? _lastAttempt;

    public async Task<RSA?> GetKeyAsync(string kid, CancellationToken cancellationToken)
    {
        var keys = Volatile.Read(ref _keys);
        if (keys.TryGetValue(kid, out var key) && !TimerElapsed(time.GetUtcNow()))
            return key;

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var now = time.GetUtcNow();
            keys = _keys;
            var known = keys.ContainsKey(kid);
            var wantsRefresh = !known || TimerElapsed(now);
            var rateOk = _lastAttempt is null || now - _lastAttempt >= options.Value.JwksMinRefetchInterval;

            if (wantsRefresh && rateOk)
                await RefreshAsync(now, cancellationToken);

            return _keys.GetValueOrDefault(kid);
        }
        finally
        {
            _gate.Release();
        }
    }

    private bool TimerElapsed(DateTimeOffset now)
        => _lastSuccess is null || now - _lastSuccess >= options.Value.JwksRefreshInterval;

    private async Task RefreshAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        _lastAttempt = now;
        try
        {
            var uri = new Uri(ResolveBaseAddress(), options.Value.JwksPath);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(options.Value.JwksFetchTimeout);

            using var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.GetAsync(uri, timeout.Token);
            response.EnsureSuccessStatusCode();
            await using var body = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var document = await JsonDocument.ParseAsync(body, cancellationToken: timeout.Token);

            var fresh = new Dictionary<string, RSA>();
            foreach (var jwk in document.RootElement.GetProperty("keys").EnumerateArray())
            {
                if (jwk.GetProperty("kty").GetString() != "RSA")
                    continue;
                var rsa = RSA.Create();
                rsa.ImportParameters(new RSAParameters
                {
                    Modulus = Base64Url.DecodeFromChars(jwk.GetProperty("n").GetString()),
                    Exponent = Base64Url.DecodeFromChars(jwk.GetProperty("e").GetString()),
                });
                fresh[jwk.GetProperty("kid").GetString()!] = rsa;
            }

            Volatile.Write(ref _keys, fresh);
            _lastSuccess = now;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException
            or KeyNotFoundException or InvalidOperationException or FormatException or ArgumentException
            or CryptographicException)
        {
            if (cancellationToken.IsCancellationRequested)
                throw;
            logger.LogWarning(ex, "Fetching JWKS from Security failed; continuing with {Count} cached key(s)", _keys.Count);
        }
    }

    private Uri ResolveBaseAddress()
    {
        var address = options.Value.SecurityBaseAddress
            ?? configuration["services:security:https:0"]
            ?? configuration["services:security:http:0"]
            ?? throw new InvalidOperationException(
                "Security base address is not configured (Auth:SecurityBaseAddress or services:security:*).");
        return new Uri(address, UriKind.Absolute);
    }
}

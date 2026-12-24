using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AsyncHypotheek.Adviseur.Infrastructure.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Adviseur.Tests.Support;

/// <summary>A fake Security: signs tokens like Security does and serves a switchable JWKS.</summary>
public sealed class TokenHarness : HttpMessageHandler, IHttpClientFactory
{
    public static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly Dictionary<string, RSA> _keys = new();
    private readonly HashSet<string> _published = new();

    public FakeTimeProvider Time { get; } = new(Start);
    public AuthOptions Options { get; } = new() { SecurityBaseAddress = "https://security.test" };
    public bool SecurityDown { get; set; }
    public int JwksRequests { get; private set; }
    public Guid SubjectId { get; } = Guid.NewGuid();

    public JwksKeyProvider Provider => new(
        this, new ConfigurationBuilder().Build(), Time, Microsoft.Extensions.Options.Options.Create(Options),
        NullLogger<JwksKeyProvider>.Instance);

    public AccessTokenValidator Validator(IJwksKeyProvider provider)
        => new(provider, Time, Microsoft.Extensions.Options.Options.Create(Options));

    public string AddKey(string kid, bool publish = true)
    {
        _keys[kid] = RSA.Create(2048);
        if (publish)
            _published.Add(kid);
        return kid;
    }

    public void Publish(string kid) => _published.Add(kid);

    public string Issue(string kid, TimeSpan? lifetime = null, string role = "Adviseur")
    {
        var header = new JsonObject { ["alg"] = "RS256", ["typ"] = "JWT", ["kid"] = kid };
        var now = Time.GetUtcNow();
        var payload = new JsonObject
        {
            ["iss"] = Options.Issuer,
            ["aud"] = Options.Audience,
            ["sub"] = SubjectId.ToString(),
            ["iat"] = now.ToUnixTimeSeconds(),
            ["exp"] = (now + (lifetime ?? TimeSpan.FromMinutes(15))).ToUnixTimeSeconds(),
            ["sid"] = Guid.NewGuid().ToString(),
            ["role"] = new JsonArray(role),
            ["email"] = "jan@example.com",
            ["name"] = "Jan",
        };
        var input = $"{Encode(header.ToJsonString())}.{Encode(payload.ToJsonString())}";
        var signature = _keys[kid].SignData(Encoding.ASCII.GetBytes(input), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{input}.{Base64Url.EncodeToString(signature)}";
    }

    private static string Encode(string json) => Base64Url.EncodeToString(Encoding.UTF8.GetBytes(json));

    public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        JwksRequests++;
        if (SecurityDown)
            throw new HttpRequestException("Security is down");

        var keys = _published.Select(kid =>
        {
            var p = _keys[kid].ExportParameters(false);
            return new
            {
                kty = "RSA", use = "sig", alg = "RS256", kid,
                n = Base64Url.EncodeToString(p.Modulus!), e = Base64Url.EncodeToString(p.Exponent!),
            };
        });
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(new { keys }), Encoding.UTF8, "application/json"),
        });
    }
}

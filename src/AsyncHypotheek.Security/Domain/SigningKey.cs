namespace AsyncHypotheek.Security.Domain;

/// <summary>An RSA key used to sign access tokens and published (public part) through the JWKS.</summary>
public class SigningKey
{
    public string Kid { get; set; } = default!;
    public byte[] PrivateKeyPkcs8 { get; set; } = default!;
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>When set, the key is no longer published from this moment on.</summary>
    public DateTimeOffset? RetiredAt { get; set; }
}

using System.Security.Cryptography;
using System.Text;

namespace SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

/// <summary>
/// Credential vault (CFG-45): AES-256-GCM, key derived (SHA-256) from <c>Discovery:VaultKey</c>,
/// kept outside the database like <c>Jwt:Key</c>. An encrypted secret is "v1:" followed by the
/// nonce, the authentication tag and the ciphertext, in base64: a value tampered with in the
/// database is refused on decryption. Without a configured key, the vault refuses to save (the
/// secret must never be stored in clear text).
/// </summary>
public class CredentialVault(IConfiguration config)
{
    private const string Prefix = "v1:";
    private const int NonceSize = 12, TagSize = 16;

    private byte[]? Key
    {
        get
        {
            var raw = config["Discovery:VaultKey"];
            return string.IsNullOrWhiteSpace(raw) || raw.Length < 32 ? null : SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        }
    }

    /// <summary>Key configured (at least 32 characters): the vault can encrypt and decrypt.</summary>
    public bool Configured => Key is not null;

    public const string NotConfigured =
        "Credential vault not configured: set Discovery:VaultKey (32 characters at least) in the API configuration.";

    public string Protect(string secret)
    {
        var key = Key ?? throw new InvalidOperationException(NotConfigured);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var plain = Encoding.UTF8.GetBytes(secret);
        var cipher = new byte[plain.Length];
        var tag = new byte[TagSize];
        using (var aes = new AesGcm(key, TagSize)) aes.Encrypt(nonce, plain, cipher, tag);
        return Prefix + Convert.ToBase64String([.. nonce, .. tag, .. cipher]);
    }

    public string Unprotect(string stored)
    {
        var key = Key ?? throw new InvalidOperationException(NotConfigured);
        if (!stored.StartsWith(Prefix)) throw new CryptographicException("Vault secret in an unknown format.");
        var data = Convert.FromBase64String(stored[Prefix.Length..]);
        var plain = new byte[data.Length - NonceSize - TagSize];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(data.AsSpan(0, NonceSize), data.AsSpan(NonceSize + TagSize), data.AsSpan(NonceSize, TagSize), plain);
        return Encoding.UTF8.GetString(plain);
    }
}

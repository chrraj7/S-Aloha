using System.Net.Security;
using System.Security.Cryptography;
using Novell.Directory.Ldap;
using System.Security.Cryptography.X509Certificates;

namespace SAloha.Api.Core.Auth;

/// <summary>
/// Trust in the certification authority of an internal directory for LDAPS (S2). A corporate AD
/// presents a certificate issued by its own authority, absent from the container's store:
/// without this setting, LDAPS fails. <c>Ldap:CaCertificatePath</c> names a PEM file (one or more
/// authorities); the server's chain must then end in it, and the certificate must carry the
/// "server authentication" usage, as the system's validation requires. Validation is <b>never</b>
/// disabled: an error other than an unknown chain (server name different from <c>Ldap:Host</c>,
/// missing certificate) stays a refusal.
/// </summary>
public static class LdapTls
{
    /// <summary>Extended "server authentication" usage (RFC 5280, id-kp-serverAuth).</summary>
    private const string ServerAuthentication = "1.3.6.1.5.5.7.3.1";

    /// <summary>
    /// Validator to plug into the connection, or <c>null</c> (the system's default validation)
    /// when no authority is configured.
    /// </summary>
    public static System.Net.Security.RemoteCertificateValidationCallback? Validator(string? caCertificatePath)
    {
        if (string.IsNullOrWhiteSpace(caCertificatePath)) return null;
        var authorities = Load(caCertificatePath);
        return (_, certificate, _, errors) => Accepts(certificate, errors, authorities);
    }

    /// <summary>
    /// Plugs the configured authority into an LDAPS connection (no effect outside LDAPS or without
    /// <c>Ldap:CaCertificatePath</c>). Raises <see cref="InvalidOperationException"/> if the file is
    /// missing or invalid.
    /// </summary>
    public static void Apply(LdapConnection conn, IConfiguration config)
    {
        if (!conn.SecureSocketLayer) return;
        if (Validator(config["Ldap:CaCertificatePath"]) is { } validator)
            conn.UserDefinedServerCertValidationDelegate += new Novell.Directory.Ldap.RemoteCertificateValidationCallback(validator.Invoke);
    }

    /// <summary>Loads the PEM file; a clear error rather than an obscure LDAPS failure.</summary>
    public static X509Certificate2Collection Load(string path)
    {
        if (!File.Exists(path))
            throw new InvalidOperationException($"Ldap:CaCertificatePath: file not found ({path}).");
        var authorities = new X509Certificate2Collection();
        try { authorities.ImportFromPemFile(path); }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Ldap:CaCertificatePath: {path} is not a PEM certificate file.", ex);
        }
        if (authorities.Count == 0)
            throw new InvalidOperationException($"Ldap:CaCertificatePath: {path} contains no certificate.");
        return authorities;
    }

    public static bool Accepts(X509Certificate? certificate, SslPolicyErrors errors, X509Certificate2Collection authorities)
    {
        if (errors == SslPolicyErrors.None) return true;
        // Only an unrecognised chain is caught by the configured authority; the rest (different
        // name, missing certificate) stays a refusal.
        if (certificate is null || errors != SslPolicyErrors.RemoteCertificateChainErrors) return false;

        using var leaf = new X509Certificate2(certificate);
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.AddRange(authorities);
        // No online revocation check: an internal directory often has neither a reachable CRL nor OCSP.
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        // Same requirement as the system's validation: a certificate issued by the authority for
        // another usage (client authentication only) is not a server certificate.
        chain.ChainPolicy.ApplicationPolicy.Add(new Oid(ServerAuthentication));
        return chain.Build(leaf);
    }
}

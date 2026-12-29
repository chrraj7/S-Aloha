using System.Net.Security;
using System.Security.Cryptography;
using Novell.Directory.Ldap;
using System.Security.Cryptography.X509Certificates;

namespace Tafarina.Api.Core.Auth;

/// <summary>
/// Confiance en l'autorité de certification d'un annuaire interne pour LDAPS (S2).
/// Une AD d'entreprise présente un certificat émis par sa propre autorité, absente du magasin
/// du conteneur : sans ce réglage, LDAPS échoue. <c>Ldap:CaCertificatePath</c> désigne un fichier
/// PEM (une ou plusieurs autorités) ; la chaîne du serveur doit alors y aboutir, et le certificat
/// porter l'usage « authentification serveur », comme l'exige la validation du système.
/// La validation n'est <b>jamais</b> désactivée : une erreur autre qu'une chaîne inconnue
/// (nom du serveur différent de <c>Ldap:Host</c>, certificat absent) reste un refus.
/// </summary>
public static class LdapTls
{
    /// <summary>Usage étendu « authentification serveur » (RFC 5280, id-kp-serverAuth).</summary>
    private const string ServerAuthentication = "1.3.6.1.5.5.7.3.1";

    /// <summary>
    /// Validateur à brancher sur la connexion, ou <c>null</c> (validation par défaut du système)
    /// quand aucune autorité n'est configurée.
    /// </summary>
    public static System.Net.Security.RemoteCertificateValidationCallback? Validator(string? caCertificatePath)
    {
        if (string.IsNullOrWhiteSpace(caCertificatePath)) return null;
        var authorities = Load(caCertificatePath);
        return (_, certificate, _, errors) => Accepts(certificate, errors, authorities);
    }

    /// <summary>
    /// Options d'une connexion LDAP : LDAPS si <paramref name="useSsl"/>, avec l'autorité configurée
    /// (sans effet hors LDAPS ou sans <c>Ldap:CaCertificatePath</c> : validation par défaut du système).
    /// Lève <see cref="InvalidOperationException"/> si le fichier est introuvable ou invalide.
    /// </summary>
    /// <remarks>
    /// Novell.Directory.Ldap 4.1 déclare obsolète le délégué <c>UserDefinedServerCertValidationDelegate</c>
    /// de <see cref="LdapConnection"/> ; ses options le remplacent, et la bibliothèque les consulte
    /// avant lui à la poignée de main TLS (#899).
    /// </remarks>
    public static LdapConnectionOptions Options(bool useSsl, IConfiguration config)
    {
        var options = new LdapConnectionOptions();
        if (!useSsl) return options;
        options.UseSsl();
        if (Validator(config["Ldap:CaCertificatePath"]) is { } validator)
            options.ConfigureRemoteCertificateValidationCallback(validator);
        return options;
    }

    /// <summary>Charge le fichier PEM ; une erreur claire plutôt qu'un échec LDAPS obscur.</summary>
    public static X509Certificate2Collection Load(string path)
    {
        if (!File.Exists(path))
            throw new InvalidOperationException($"Ldap:CaCertificatePath : fichier introuvable ({path}).");
        var authorities = new X509Certificate2Collection();
        try { authorities.ImportFromPemFile(path); }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Ldap:CaCertificatePath : {path} n'est pas un fichier PEM de certificats.", ex);
        }
        if (authorities.Count == 0)
            throw new InvalidOperationException($"Ldap:CaCertificatePath : {path} ne contient aucun certificat.");
        return authorities;
    }

    public static bool Accepts(X509Certificate? certificate, SslPolicyErrors errors, X509Certificate2Collection authorities)
    {
        if (errors == SslPolicyErrors.None) return true;
        // Seule une chaîne non reconnue est rattrapée par l'autorité configurée ; le reste
        // (nom différent, certificat absent) reste un refus.
        if (certificate is null || errors != SslPolicyErrors.RemoteCertificateChainErrors) return false;

        using var leaf = new X509Certificate2(certificate);
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.AddRange(authorities);
        // Pas de contrôle de révocation en ligne : un annuaire interne n'a souvent ni CRL ni OCSP joignable.
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        // Même exigence que la validation du système : un certificat émis par l'autorité pour un
        // autre usage (authentification client seule) ne vaut pas certificat de serveur.
        chain.ChainPolicy.ApplicationPolicy.Add(new Oid(ServerAuthentication));
        return chain.Build(leaf);
    }
}

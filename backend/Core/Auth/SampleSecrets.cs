namespace SAloha.Api.Core.Auth;

/// <summary>
/// S7: outside development, the API refuses to start with the sample values shipped in
/// <c>appsettings.json</c> and <c>docker-compose.demo.yml</c> (JWT key, vault key, token of the
/// <c>features</c> container, passwords) — a JWT key known to everyone allows forging valid
/// tokens —, or with a JWT key that is too short or an empty directory password. Demo mode, public
/// by design, accepts them explicitly (<c>Security:AllowSampleSecrets</c>) and logs a warning.
/// </summary>
public static class SampleSecrets
{
    public const string SampleJwtKey = "CHANGEZ-CETTE-CLE-SECRETE-DE-64-CARACTERES-MINIMUM-0123456789ab";
    private const string SampleBindPassword = "MotDePasseServiceAccount";
    private const string SampleDbPassword = "ChangeMe_Str0ng!";
    public const string SampleVaultKey = "CHANGEZ-CETTE-CLE-DU-COFFRE-DE-32-CARACTERES-MINIMUM-0123456789";
    /// <summary>Sample token of the <c>features</c> container (OPT-10), the same one the container refuses.</summary>
    public const string SampleFeaturesToken = "CHANGEZ-CE-JETON-DU-CONTENEUR-FEATURES-DE-32-CARACTERES-MINIMUM";

    /// <summary>Settings left at their sample value, or too weak.</summary>
    public static IReadOnlyList<string> Problems(IConfiguration config)
    {
        var problems = new List<string>();
        var key = config["Jwt:Key"] ?? "";
        if (key == SampleJwtKey) problems.Add("Jwt:Key is the sample key");
        else if (key.Length < 64) problems.Add("Jwt:Key is shorter than 64 characters");
        // CFG-45: the vault's sample key would make the scan secrets decryptable by everyone.
        if (config["Discovery:VaultKey"] == SampleVaultKey) problems.Add("Discovery:VaultKey is the sample key");
        // OPT-10: the sample token would open the internal port to anyone who reads docker-compose.demo.yml.
        if (config["Features:Token"] == SampleFeaturesToken) problems.Add("Features:Token is the sample token");
        // S1: empty in the compose file when LDAP_BIND_PASSWORD is missing. A simple bind without a password is an
        // anonymous bind (RFC 4513 § 5.1.2), which some directories accept: it is never the service account.
        var bindPassword = config["Ldap:BindPassword"];
        if (bindPassword == SampleBindPassword) problems.Add("Ldap:BindPassword is the sample password");
        else if (string.IsNullOrEmpty(bindPassword)) problems.Add("Ldap:BindPassword is empty");
        if ((config.GetConnectionString("Default") ?? "").Contains(SampleDbPassword, StringComparison.Ordinal))
            problems.Add("ConnectionStrings:Default contains the sample password");
        return problems;
    }

    /// <summary>Check at start-up; raises an explicit exception if start-up must be refused.</summary>
    public static void Check(IConfiguration config, IHostEnvironment env, ILogger logger)
    {
        if (env.IsDevelopment()) return;
        var problems = Problems(config);
        if (problems.Count == 0) return;
        var list = string.Join(" ; ", problems);
        if (config.GetValue<bool>("Security:AllowSampleSecrets"))
        {
            logger.LogWarning("Sample values accepted (Security:AllowSampleSecrets, demo mode): {Problems}. Never in production.", list);
            return;
        }
        throw new InvalidOperationException(
            $"Startup refused: {list}. Provide real secrets (environment variables or orchestrator secrets) — docs/reference/security.md.");
    }
}

using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using SAloha.Api.Core.Auth;
using SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace SAloha.Api.Tests;

/// <summary>
/// S1: <c>docker-compose.yml</c> carries no sample secret (empty values, supplied by
/// the environment); only <c>docker-compose.demo.yml</c>, public by design, keeps them,
/// and they are indeed the ones S7 recognises to accept them in demonstration.
/// </summary>
public class ComposeSecretsTests
{
    // Value of SampleSecrets.SampleDbPassword, private.
    private const string SampleDbPassword = "ChangeMe_Str0ng!";

    private static string Read(string name)
    {
        // The tests run from bin/…: we go up to the root of the repository.
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, name);
            if (File.Exists(path)) return File.ReadAllText(path);
        }
        throw new FileNotFoundException(name);
    }

    [Fact]
    public void S1_docker_compose_carries_no_sample_secret()
    {
        var compose = Read("docker-compose.yml");
        Assert.DoesNotContain(SampleSecrets.SampleJwtKey, compose);
        Assert.DoesNotContain(SampleSecrets.SampleVaultKey, compose);
        Assert.DoesNotContain(SampleDbPassword, compose);
        Assert.Contains("${POSTGRES_PASSWORD:-}", compose);
        Assert.Contains("${JWT_KEY:-}", compose);
        Assert.Contains("${DISCOVERY_VAULT_KEY:-}", compose);
    }

    [Fact]
    public void S1_the_service_account_password_comes_from_the_environment_and_empty_it_is_refused()
    {
        var compose = Read("docker-compose.yml");
        Assert.DoesNotContain("MotDePasseServiceAccount", compose);
        Assert.Contains("Ldap__BindPassword: \"${LDAP_BIND_PASSWORD:-}\"", compose);
        // The demonstration keeps its service account, the one of the directory it starts.
        Assert.Contains("Ldap__BindPassword: \"Demo-Service-2026\"", Read("docker-compose.demo.yml"));
        // What docker-compose.yml gives without LDAP_BIND_PASSWORD: an empty value, which wins over the one
        // from appsettings.json; a bind without a password would be anonymous, the API refuses to start (S7).
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = new string('x', 64), ["Ldap:BindPassword"] = "", ["ConnectionStrings:Default"] = "Host=db;Password=autre"
        }).Build();
        Assert.Contains("Ldap:BindPassword is empty", Assert.Single(SampleSecrets.Problems(config)));
    }

    [Fact]
    public void S7_the_refusal_to_start_points_to_the_security_page_which_exists()
    {
        // English edition: the page is named security.md; the message must not point to a file that is gone.
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = SampleSecrets.SampleJwtKey, ["Ldap:BindPassword"] = "x", ["ConnectionStrings:Default"] = "Host=db;Password=autre"
        }).Build();
        var env = new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = "Production" };
        var refused = Assert.Throws<InvalidOperationException>(() =>
            SampleSecrets.Check(config, env, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance));
        var page = Regex.Match(refused.Message, @"docs/reference/[\w-]+\.md").Value;
        Assert.Equal("docs/reference/security.md", page);
        Assert.NotEmpty(Read(page));
    }

    [Fact]
    public void S1_the_demonstration_keeps_the_sample_values_recognised_by_S7()
    {
        var demo = Read("docker-compose.demo.yml");
        Assert.Contains(SampleSecrets.SampleJwtKey, demo);
        Assert.Contains(SampleSecrets.SampleVaultKey, demo);
        Assert.Contains(SampleDbPassword, demo);
        Assert.Contains("Security__AllowSampleSecrets: \"true\"", demo);
    }

    [Fact]
    public void OPT_10_the_container_s_sample_token_lives_only_in_the_demonstration_and_S7_refuses_it()
    {
        var compose = Read("docker-compose.yml");
        Assert.DoesNotContain(SampleSecrets.SampleFeaturesToken, compose);
        Assert.Contains("Features__Token: \"${FEATURES_TOKEN:-}\"", compose);
        Assert.Contains("profiles: [\"fonctionnalites\"]", compose);
        // OPT-11: the internal port of the API is never published.
        Assert.DoesNotContain("8081:", compose);
        // In demonstration, the API and the container receive the same sample token.
        var demo = Read("docker-compose.demo.yml");
        Assert.Equal(2, Regex.Matches(demo, Regex.Escape($"Features__Token: \"{SampleSecrets.SampleFeaturesToken}\"")).Count);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = new string('x', 64), ["Ldap:BindPassword"] = "vrai-secret", ["ConnectionStrings:Default"] = "Host=db;Password=autre",
            ["Features:Token"] = SampleSecrets.SampleFeaturesToken
        }).Build();
        Assert.Contains("Features:Token", Assert.Single(SampleSecrets.Problems(config)));
    }

    [Fact]
    public void S1_a_vault_left_empty_by_the_compose_file_does_not_prevent_start_up_but_refuses_to_save()
    {
        // What docker-compose.yml gives without DISCOVERY_VAULT_KEY: an empty value, which
        // wins over the one from appsettings.json.
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = new string('x', 64), ["Ldap:BindPassword"] = "vrai-secret", ["ConnectionStrings:Default"] = "Host=db;Password=autre",
            ["Discovery:VaultKey"] = ""
        }).Build();
        Assert.Empty(SampleSecrets.Problems(config));
        var vault = new CredentialVault(config);
        Assert.False(vault.Configured);
        Assert.Throws<InvalidOperationException>(() => vault.Protect("secret"));
    }
}

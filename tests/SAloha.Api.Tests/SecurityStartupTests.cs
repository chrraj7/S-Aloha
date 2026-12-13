using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;
using SAloha.Api.Core.Auth;

namespace SAloha.Api.Tests;

/// <summary>Hardening from the audit of 2026-10-16: sample secrets refused (S7), audience of the token (S8).</summary>
[Collection("api")]
public class SecurityStartupTests(ApiFixture api)
{
    private static IConfiguration Config(string jwtKey, string bindPassword, string db, bool allow = false) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = jwtKey, ["Ldap:BindPassword"] = bindPassword, ["ConnectionStrings:Default"] = db,
            ["Security:AllowSampleSecrets"] = allow ? "true" : null
        }).Build();

    private static HostingEnvironment Env(string name) => new() { EnvironmentName = name };

    [Fact]
    public void S7_the_vault_sample_key_is_refused_like_the_other_secrets()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = new string('x', 64), ["Ldap:BindPassword"] = "vrai-secret", ["ConnectionStrings:Default"] = "Host=db;Password=autre",
            ["Discovery:VaultKey"] = SampleSecrets.SampleVaultKey
        }).Build();
        Assert.Contains("Discovery:VaultKey", Assert.Single(SampleSecrets.Problems(config)));
        // The value delivered in appsettings.json is indeed the one the check recognises.
        var shipped = new ConfigurationBuilder().AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json")).Build();
        Assert.Equal(SampleSecrets.SampleVaultKey, shipped["Discovery:VaultKey"]);
    }

    [Fact]
    public void S7_sample_values_detected_and_refused_outside_development()
    {
        var sample = Config(SampleSecrets.SampleJwtKey, "MotDePasseServiceAccount", "Host=db;Password=ChangeMe_Str0ng!");
        Assert.Equal(3, SampleSecrets.Problems(sample).Count);
        Assert.Contains("shorter than 64", Assert.Single(SampleSecrets.Problems(Config("courte", "vrai-secret", "Host=db;Password=autre"))));
        Assert.Empty(SampleSecrets.Problems(Config(new string('x', 64), "vrai-secret", "Host=db;Password=autre")));

        var refused = Assert.Throws<InvalidOperationException>(() => SampleSecrets.Check(sample, Env("Production"), NullLogger.Instance));
        Assert.Contains("Startup refused", refused.Message);
        Assert.DoesNotContain("ChangeMe_Str0ng!", refused.Message);   // the message names the setting, not its value
        SampleSecrets.Check(sample, Env("Development"), NullLogger.Instance);   // development workstation: accepted
        SampleSecrets.Check(Config(SampleSecrets.SampleJwtKey, "MotDePasseServiceAccount", "x", allow: true), Env("Production"), NullLogger.Instance);   // demonstration
    }

    private static string Token(string? audience, string key = ApiFixture.JwtKey)
    {
        var token = new JwtSecurityToken(issuer: "S-Aloha", audience: audience,
            claims: [new Claim(ClaimTypes.Name, "s8.user"), new Claim(ClaimTypes.Role, "User")],
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task S8_a_token_without_the_S_Aloha_audience_is_refused()
    {
        async Task<HttpStatusCode> Get(string token)
        {
            var c = api.Client();
            c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return (await c.GetAsync("/api/incidents")).StatusCode;
        }
        Assert.Equal(HttpStatusCode.OK, await Get(Token("S-Aloha")));
        Assert.Equal(HttpStatusCode.Unauthorized, await Get(Token(null)));
        Assert.Equal(HttpStatusCode.Unauthorized, await Get(Token("autre-service")));
    }
}

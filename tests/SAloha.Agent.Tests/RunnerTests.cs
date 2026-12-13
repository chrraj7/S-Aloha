using System.Net;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using SAloha.Agent;

namespace SAloha.Agent.Tests;

/// <summary>
/// CFG-59, CFG-60, CFG-63 : enrôlement puis rapport, identité gardée et protégée, jeton effacé,
/// identité révoquée, nouvelles tentatives, certificat de l'organisation ; jamais de secret au journal.
/// </summary>
public sealed class RunnerTests : IDisposable
{
    private readonly DirectoryInfo dir = Directory.CreateTempSubdirectory("agent-");
    private readonly FakeApi api = new();
    private readonly ListLogger log = new();
    private string ConfigPath => Path.Combine(dir.FullName, "agent.json");
    private IdentityStore Store => new(Path.Combine(dir.FullName, "identity.json"));

    public void Dispose() => dir.Delete(true);

    private void Config(string? token = "sae_jeton-secret", string server = "https://saloha.exemple.org")
    {
        var json = new JsonObject { ["server"] = server };
        if (token is not null) json["enrollmentToken"] = token;
        File.WriteAllText(ConfigPath, json.ToJsonString());
    }

    private static Report Sample() => new("pc-01", "pc-01.corp.local", "corp.local", "Windows 11 Pro", "24H2", "workstation", "Dell Inc.",
        "Latitude 7450", "5CG1234XYZ", [new NetworkInterfaceInfo("Ethernet", "00:1A:2B:3C:4D:5E", ["10.58.0.21"])],
        [new SoftwareInfo("7-Zip", "24.08")], ["WinDefend"], "1.2.0");

    private AgentRunner Runner() => new(ConfigPath, Store, Sample, new Schedule(new Random(7)), log,
        _ => new HttpClient(api) { BaseAddress = new Uri("https://saloha.exemple.org/") });

    [Fact]
    public async Task CFG_59_63_enrolement_puis_rapport_identite_gardee_et_jeton_efface()
    {
        Config();
        api.Enroll = _ => (HttpStatusCode.Created, """{ "agentId": 42, "secret": "saa_secret-de-l-agent", "intervalHours": 12 }""");
        api.Report = _ => (HttpStatusCode.OK, """{ "intervalHours": 12 }""");
        using var runner = Runner();

        var cycle = await runner.RunAsync(CancellationToken.None);
        Assert.True(cycle.Reported);
        Assert.InRange(cycle.Next.TotalHours, 12 * 0.9, 12 * 1.1);

        // Enrôlement : le jeton, le nom et le système ; puis le rapport, sous l'identité d'agent.
        var enroll = JsonNode.Parse(api.Requests[0].Body)!;
        Assert.Equal("api/agent/enroll", api.Requests[0].Path);
        Assert.Equal("sae_jeton-secret", (string?)enroll["token"]);
        Assert.Equal("pc-01", (string?)enroll["hostname"]);
        Assert.Equal("Windows 11 Pro", (string?)enroll["operatingSystem"]);
        Assert.Null(api.Requests[0].Authorization);
        Assert.Equal("api/agent/report", api.Requests[1].Path);
        Assert.Equal("Agent 42.saa_secret-de-l-agent", api.Requests[1].Authorization);
        Assert.Equal("5CG1234XYZ", (string?)JsonNode.Parse(api.Requests[1].Body)!["serialNumber"]);

        Assert.Equal(new AgentIdentity(42, "saa_secret-de-l-agent"), Store.Load());
        Assert.DoesNotContain("sae_jeton-secret", File.ReadAllText(ConfigPath));
        if (!OperatingSystem.IsWindows())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(Store.FilePath));

        // Cycle suivant : plus d'enrôlement, un rapport.
        Assert.True((await runner.RunAsync(CancellationToken.None)).Reported);
        Assert.Equal(["api/agent/enroll", "api/agent/report", "api/agent/report"], api.Requests.Select(r => r.Path));
        Assert.DoesNotContain(log.Lines, l => l.Contains("sae_jeton-secret") || l.Contains("saa_secret"));
    }

    [Fact]
    public async Task CFG_59_jeton_refuse_ou_absent_on_reessaie_dans_une_heure()
    {
        Config();
        api.Enroll = _ => (HttpStatusCode.Unauthorized, "");
        using var runner = Runner();
        var cycle = await runner.RunAsync(CancellationToken.None);
        Assert.False(cycle.Reported);
        Assert.Equal(TimeSpan.FromHours(1), cycle.Next);
        Assert.Null(Store.Load());
        Assert.Contains("sae_jeton-secret", File.ReadAllText(ConfigPath)); // gardé : l'Admin peut le remplacer
        Assert.Contains(log.Lines, l => l.Contains("Enrolment token refused"));

        Config(token: null);
        cycle = await runner.RunAsync(CancellationToken.None);
        Assert.Equal(TimeSpan.FromHours(1), cycle.Next);
        Assert.Contains(log.Lines, l => l.Contains("No agent identity and no enrolment token"));
        Assert.DoesNotContain(log.Lines, l => l.Contains("sae_jeton-secret"));
    }

    [Fact]
    public async Task CFG_63_identite_revoquee_effacee_puis_reenrolement_si_un_jeton_est_fourni()
    {
        Config(token: null);
        Store.Save(new AgentIdentity(7, "saa_ancien"));
        api.Report = _ => (HttpStatusCode.Unauthorized, "");
        using var runner = Runner();

        var cycle = await runner.RunAsync(CancellationToken.None);
        Assert.False(cycle.Reported);
        Assert.Null(Store.Load());
        Assert.Equal(TimeSpan.FromHours(1), cycle.Next);

        // Avec un nouveau jeton : nouvel enrôlement sans attendre.
        Store.Save(new AgentIdentity(7, "saa_ancien"));
        Config("sae_nouveau");
        cycle = await runner.RunAsync(CancellationToken.None);
        Assert.Equal(TimeSpan.Zero, cycle.Next);
        api.Enroll = _ => (HttpStatusCode.Created, """{ "agentId": 8, "secret": "saa_nouveau", "intervalHours": 24 }""");
        api.Report = _ => (HttpStatusCode.OK, """{ "intervalHours": 24 }""");
        Assert.True((await runner.RunAsync(CancellationToken.None)).Reported);
        Assert.Equal(8, Store.Load()!.AgentId);
    }

    [Fact]
    public async Task CFG_61_reseau_absent_trop_tot_ou_rapport_refuse()
    {
        Config(token: null);
        Store.Save(new AgentIdentity(5, "saa_x"));
        using var runner = Runner();

        api.Report = _ => throw new HttpRequestException(HttpRequestError.NameResolutionError);
        Assert.Equal(TimeSpan.FromMinutes(5), (await runner.RunAsync(CancellationToken.None)).Next);
        Assert.Equal(TimeSpan.FromMinutes(10), (await runner.RunAsync(CancellationToken.None)).Next);
        api.Report = _ => (HttpStatusCode.BadGateway, "");
        Assert.Equal(TimeSpan.FromMinutes(20), (await runner.RunAsync(CancellationToken.None)).Next);

        api.Report = _ => (HttpStatusCode.TooManyRequests, "retry:900");
        Assert.Equal(TimeSpan.FromSeconds(900), (await runner.RunAsync(CancellationToken.None)).Next);

        // Refusé tel quel (413, 400) : inutile d'insister avant l'intervalle.
        api.Report = _ => (HttpStatusCode.RequestEntityTooLarge, "");
        Assert.Equal(TimeSpan.FromHours(24), (await runner.RunAsync(CancellationToken.None)).Next);
        api.Report = _ => (HttpStatusCode.BadRequest, """{ "message": "Report without a host name." }""");
        Assert.Equal(TimeSpan.FromHours(24), (await runner.RunAsync(CancellationToken.None)).Next);
        Assert.Contains(log.Lines, l => l.Contains("Report without a host name."));
        Assert.Equal(5, Store.Load()!.AgentId); // l'identité reste
    }

    [Fact]
    public async Task CFG_63_adresse_http_refusee_sans_rien_envoyer()
    {
        Config(server: "http://saloha.exemple.org");
        using var runner = Runner();
        var cycle = await runner.RunAsync(CancellationToken.None);
        Assert.False(cycle.Reported);
        Assert.Equal(TimeSpan.FromHours(1), cycle.Next);
        Assert.Empty(api.Requests);
        Assert.Contains(log.Lines, l => l.Contains("HTTPS"));
    }

    [Fact]
    public void CFG_63_identite_en_0600_et_secret_jamais_affiche()
    {
        var identity = new AgentIdentity(3, "saa_tres-secret");
        Store.Save(identity);
        Assert.Equal(identity, Store.Load());
        Assert.Equal("agent 3", identity.ToString());
        if (!OperatingSystem.IsWindows())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(Store.FilePath));
        File.WriteAllText(Store.FilePath, "abîmé");
        Assert.Null(Store.Load());
        Store.Delete();
        Assert.Null(Store.Load());
    }

    [Fact]
    public void CFG_63_certificat_valide_par_le_systeme_ou_par_l_autorite_fournie_jamais_un_autre_nom()
    {
        using var caKey = RSA.Create(2048);
        var caRequest = new CertificateRequest("CN=Autorité de l'organisation", caKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        caRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        using var ca = caRequest.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=saloha.exemple.org", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var server = request.Create(ca, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddMonths(6), [1, 2, 3, 4]);

        var trusted = new X509Certificate2Collection(ca);
        Assert.True(AgentApi.TrustedBy([], server, SslPolicyErrors.None));
        Assert.True(AgentApi.TrustedBy(trusted, server, SslPolicyErrors.RemoteCertificateChainErrors));
        Assert.False(AgentApi.TrustedBy(trusted, server, SslPolicyErrors.RemoteCertificateNameMismatch | SslPolicyErrors.RemoteCertificateChainErrors));
        Assert.False(AgentApi.TrustedBy(trusted, null, SslPolicyErrors.RemoteCertificateNotAvailable));

        using var otherKey = RSA.Create(2048);
        using var other = new CertificateRequest("CN=Autre autorité", otherKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            .CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        Assert.False(AgentApi.TrustedBy([other], server, SslPolicyErrors.RemoteCertificateChainErrors));
    }

    /// <summary>API simulée : réponses par route, requêtes gardées (chemin, en-tête, corps).</summary>
    private sealed class FakeApi : HttpMessageHandler
    {
        public Func<string, (HttpStatusCode, string)> Enroll { get; set; } = _ => (HttpStatusCode.InternalServerError, "");
        public Func<string, (HttpStatusCode, string)> Report { get; set; } = _ => (HttpStatusCode.InternalServerError, "");
        public List<(string Path, string? Authorization, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
            var path = request.RequestUri!.AbsolutePath.TrimStart('/');
            Requests.Add((path, request.Headers.Authorization?.ToString(), body));
            var (status, text) = path switch
            {
                "api/agent/enroll" => Enroll(body),
                "api/agent/report" => Report(body),
                _ => (HttpStatusCode.NotFound, ""),
            };
            var response = new HttpResponseMessage(status);
            if (text.StartsWith("retry:")) response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(int.Parse(text[6..])));
            else response.Content = new StringContent(text, System.Text.Encoding.UTF8, "application/json");
            return response;
        }
    }

    private sealed class ListLogger : ILogger
    {
        public List<string> Lines { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Add(formatter(state, exception) + (exception is null ? "" : " " + exception));
    }
}

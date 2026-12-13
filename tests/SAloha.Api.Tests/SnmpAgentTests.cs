using System.Net;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.Logging.Abstractions;
using SAloha.Api.Modules.ServiceConfigurationManagement;
using SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace SAloha.Api.Tests;

/// <summary>
/// Real SNMP agent (net-snmp in a container, locally): a v2c community and an
/// authenticated and encrypted v3 user (SHA-256, AES). Unprivileged port in the container.
/// </summary>
public sealed class SnmpAgentFixture : IAsyncLifetime
{
    public const string Community = "communaute-test", User = "saloha", Auth = "auth-pass-123", Priv = "priv-pass-123";
    private const string Script = """
        apk add --no-cache net-snmp >/dev/null && mkdir -p /var/lib/net-snmp && cat > /etc/snmp/snmpd.conf <<'C'
        agentAddress udp:1161
        rocommunity communaute-test
        createUser saloha SHA-256 "auth-pass-123" AES "priv-pass-123"
        rouser saloha priv
        sysName agent-test
        sysLocation Salle de test
        sysDescr Linux agent-test 6.1 test
        C
        exec snmpd -f -Lo -C -c /etc/snmp/snmpd.conf
        """;

    private readonly IContainer _agent = new ContainerBuilder("alpine:3.20")
        .WithCommand("sh", "-c", Script)
        .WithPortBinding("1161/udp", true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("NET-SNMP version"))
        .Build();

    public IPEndPoint Endpoint { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _agent.StartAsync();
        Endpoint = new IPEndPoint(IPAddress.Loopback, _agent.GetMappedPublicPort("1161/udp"));
    }

    public Task DisposeAsync() => _agent.DisposeAsync().AsTask();
}

/// <summary>SNMP collector against the real agent: v2c, v3 (USM), ifTable (CFG-51).</summary>
public class SnmpAgentTests(SnmpAgentFixture agent) : IClassFixture<SnmpAgentFixture>
{
    private readonly SnmpCollector _collector = new(NullLogger<SnmpCollector>.Instance);

    private static void AssertAgent(Observation? seen)
    {
        Assert.NotNull(seen);
        Assert.Equal(("agent-test", "Salle de test"), (seen.Hostname, seen.Location));
        Assert.StartsWith("Linux agent-test", seen.Os);
        // ifTable: the container's eth0 interface, loopback excluded.
        Assert.Contains("eth0 · ethernet · active", seen.Interfaces);
        Assert.DoesNotContain("lo ·", seen.Interfaces);
    }

    [Fact]
    public async Task SNMP_v2c_reads_MIB_II_and_interfaces() =>
        AssertAgent(await _collector.ReadAsync(agent.Endpoint, SnmpAccess.V2c(SnmpAgentFixture.Community), CancellationToken.None));

    [Fact]
    public async Task CFG_51_SNMP_v3_authenticated_and_encrypted() =>
        AssertAgent(await _collector.ReadAsync(agent.Endpoint,
            SnmpAccess.V3(SnmpAgentFixture.User, "SHA256", SnmpAgentFixture.Auth, "AES", SnmpAgentFixture.Priv), CancellationToken.None));

    [Theory]
    [InlineData("saloha", "mauvaise-phrase", "priv-pass-123")]
    [InlineData("inconnu", "auth-pass-123", "priv-pass-123")]
    public async Task CFG_51_SNMP_v3_refused_without_the_right_secret(string user, string auth, string priv) =>
        Assert.Null(await _collector.ReadAsync(agent.Endpoint, SnmpAccess.V3(user, "SHA256", auth, "AES", priv), CancellationToken.None));

    [Fact]
    public async Task SNMP_wrong_community_or_silent_agent_without_observation()
    {
        Assert.Null(await _collector.ReadAsync(agent.Endpoint, SnmpAccess.V2c("other"), CancellationToken.None));
        Assert.Null(await _collector.ReadAsync(new IPEndPoint(IPAddress.Loopback, 9), SnmpAccess.V2c("x"), CancellationToken.None));
    }

    [Fact]
    public async Task CFG_51_collection_of_a_task_with_a_v3_credential_from_the_vault()
    {
        var collector = new SnmpCollector(NullLogger<SnmpCollector>.Instance) { AgentPort = agent.Endpoint.Port };
        var credential = new DiscoveryCredential { CredentialType = "SnmpV3", Username = SnmpAgentFixture.User, AuthProtocol = "SHA256", PrivProtocol = "AES" };
        var job = new DiscoveryJob { ScanType = "Snmp", TargetRange = "127.0.0.1" };
        var seen = Assert.Single(await collector.CollectAsync(
            new CollectContext(job, credential, new SnmpV3Secret(SnmpAgentFixture.Auth, SnmpAgentFixture.Priv).Serialize(), 4), CancellationToken.None));
        Assert.Equal(("Snmp", "127.0.0.1", "agent-test"), (seen.Source, seen.IpAddress, seen.Hostname));
        // The container's interface has a locally administered address (Docker): not kept as the asset's MAC.
        Assert.Null(seen.MacAddress);
        Assert.Contains("eth0 · ethernet", seen.Interfaces);
    }
}

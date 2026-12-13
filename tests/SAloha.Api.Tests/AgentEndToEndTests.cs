using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.EntityFrameworkCore;
using SAloha.Agent;
using SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;
using AgentReport = SAloha.Agent.Report;

namespace SAloha.Api.Tests;

/// <summary>
/// CFG-63: the agent executable (its enrolment and report logic) against the real API —
/// the CFG-59 and CFG-60 contract is held on both sides, and the workstation reaches the staging area.
/// </summary>
[Collection("api-cmdb")]
public class AgentEndToEndTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    [Fact]
    public async Task CFG_63_the_agent_enrols_and_its_report_reaches_the_staging_area()
    {
        AgentEnrollGuard.Reset();
        const string tag = "cfg63";
        var admin = api.Client("Admin", $"admin.{tag}");
        var perimeter = (await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" }))).GetProperty("id").GetInt32();
        await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{perimeter}/assignments",
            new { principalType = "User", principalId = $"chef.{tag}", principalDisplayName = "Chef", role = "Manager" }));
        var manager = api.Client("User", $"chef.{tag}");
        var token = (await Json(await manager.PostAsJsonAsync("/api/discovery/agent-tokens", new { name = "Portables", perimeterId = perimeter })))
            .GetProperty("token").GetString()!;

        var dir = Directory.CreateTempSubdirectory("agent-e2e-");
        try
        {
            var config = Path.Combine(dir.FullName, "agent.json");
            File.WriteAllText(config, new JsonObject { ["server"] = "https://saloha.exemple.org", ["enrollmentToken"] = token }.ToJsonString());
            var report = new AgentReport("PC-CFG63", null, "corp.local", "Windows 11 Pro", "24H2", "workstation", "Dell Inc.", "Latitude 7450",
                "SN-CFG63", [new NetworkInterfaceInfo("Ethernet", "00:1A:2B:3C:63:01", ["10.63.0.21", "fe80::1"])],
                [new SoftwareInfo("7-Zip", "24.08"), new SoftwareInfo("Mozilla Firefox", "133.0")], ["WinDefend", "Spooler"], "1.2.0");
            var identities = new IdentityStore(Path.Combine(dir.FullName, "identity.json"));
            using var runner = new AgentRunner(config, identities, () => report, new Schedule(), NullLogger.Instance, _ => api.AnonymousClient());

            var cycle = await runner.RunAsync(CancellationToken.None);
            Assert.True(cycle.Reported);
            Assert.InRange(cycle.Next.TotalHours, 24 * 0.9, 24 * 1.1);
            Assert.DoesNotContain(token, File.ReadAllText(config));
            var identity = identities.Load()!;

            // The workstation is in the perimeter's staging area, source "Agent", with its inventory; nothing in the CMDB.
            var staging = (await Json(await manager.GetAsync($"/api/discovery/staging?perimeter={perimeter}"))).EnumerateArray().ToList();
            var asset = Assert.Single(staging);
            Assert.Equal("pc-cfg63.corp.local", asset.GetProperty("hostname").GetString()!.ToLowerInvariant());
            await using (var db = api.Database())
            {
                var stored = await db.DiscoveredAssets.Include(a => a.Software).AsNoTracking().SingleAsync(a => a.PerimeterId == perimeter);
                Assert.Contains("Agent", stored.Sources);
                Assert.Equal("SN-CFG63", stored.SerialNumber);
                Assert.Equal("10.63.0.21", stored.IpAddress);
                Assert.Equal(2, stored.Software.Count);
                var agent = await db.DiscoveryAgents.AsNoTracking().SingleAsync(a => a.Id == identity.AgentId);
                Assert.Equal(stored.Id, agent.AssetId);
                Assert.Equal("1.2.0", agent.AgentVersion);
            }

            // Right after: too early according to the API (30 minutes); the agent waits for the given delay.
            var again = await runner.RunAsync(CancellationToken.None);
            Assert.False(again.Reported);
            Assert.InRange(again.Next.TotalMinutes, 29, 31);

            // Revoked by the manager: the identity is refused then cleared, without a token to come back.
            Assert.True((await manager.DeleteAsync($"/api/discovery/agents/{identity.AgentId}")).IsSuccessStatusCode);
            var revoked = await runner.RunAsync(CancellationToken.None);
            Assert.False(revoked.Reported);
            Assert.Null(identities.Load());
            Assert.Equal(TimeSpan.FromHours(1), revoked.Next);
        }
        finally { dir.Delete(true); }
    }
}

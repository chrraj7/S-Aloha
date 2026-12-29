using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace Tafarina.Api.Tests;

/// <summary>
/// Agent d'inventaire, côté API (CFG-58 à CFG-62, ADR-0026) : jetons d'enrôlement, enrôlement,
/// rapports au sas, fréquence d'envoi, suivi et révocation.
/// </summary>
[Collection("api-cmdb")]
public class InventoryAgentTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    /// <summary>Périmètre propre au test et son gestionnaire.</summary>
    private async Task<(int Perimeter, HttpClient Manager)> Perimeter(string tag)
    {
        var admin = api.Client("Admin", $"admin.{tag}");
        var p = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" })));
        await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{p}/assignments",
            new { principalType = "User", principalId = $"chef.{tag}", principalDisplayName = "Chef", role = "Manager" }));
        return (p, api.Client("User", $"chef.{tag}"));
    }

    private static async Task<string> Token(HttpClient manager, int perimeter, int? maxUses = null) =>
        (await Json(await manager.PostAsJsonAsync("/api/discovery/agent-tokens", new { name = "Postes du site", perimeterId = perimeter, maxUses })))
        .GetProperty("token").GetString()!;

    private static object Enrollment(string token, string hostname = "PC-01.corp.local") =>
        new { token, hostname, operatingSystem = "Windows 11 Pro", agentVersion = "1.1.0" };

    private async Task<(int Id, string Secret)> Enroll(string token, string hostname = "PC-01.corp.local")
    {
        var e = await Json(await api.AnonymousClient().PostAsJsonAsync("/api/agent/enroll", Enrollment(token, hostname)));
        return (e.GetProperty("agentId").GetInt32(), e.GetProperty("secret").GetString()!);
    }

    private static object Report(string serial = "SN-AGT-1", params string[] software) => new
    {
        hostname = "PC-01", domain = "corp.local", operatingSystem = "Windows 11 Pro", osVersion = "24H2", kind = "workstation",
        manufacturer = "Dell Inc.", model = "Latitude 7450", serialNumber = serial,
        interfaces = new[] { new { name = "Ethernet", mac = "00:1A:2B:3C:4D:5E", addresses = new[] { "127.0.0.1", "10.58.0.21", "fe80::1" } } },
        software = software.Select(s => new { name = s, version = "1.0" }), services = new[] { "WinDefend", "Spooler" }, agentVersion = "1.1.0"
    };

    private HttpClient AgentClient((int Id, string Secret) agent)
    {
        var c = api.AnonymousClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Agent", $"{agent.Id}.{agent.Secret}");
        return c;
    }

    private async Task Rewind(int agentId, TimeSpan by)
    {
        await using var db = api.Database();
        var a = await db.DiscoveryAgents.FirstAsync(x => x.Id == agentId);
        a.LastReportAt = (a.LastReportAt ?? DateTime.UtcNow) - by;
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task CFG_58_le_jeton_d_enrolement_s_affiche_une_fois_et_se_revoque()
    {
        var (p, manager) = await Perimeter("cfg58");
        var created = await Json(await manager.PostAsJsonAsync("/api/discovery/agent-tokens", new { name = "Postes du siège", perimeterId = p }));
        Assert.StartsWith("sae_", created.GetProperty("token").GetString());
        Assert.Equal("Actif", created.GetProperty("detail").GetProperty("state").GetString());
        var id = Id(created.GetProperty("detail"));

        // La liste ne rend ni le jeton ni son empreinte.
        var list = await manager.GetAsync("/api/discovery/agent-tokens");
        var text = await list.Content.ReadAsStringAsync();
        Assert.DoesNotContain("sae_", text);
        Assert.DoesNotContain("hash", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(JsonDocument.Parse(text).RootElement.EnumerateArray(), t => Id(t) == id && t.GetProperty("maxUses").GetInt32() == 100);

        // Bornes : validité 1 à 90 jours, 1 à 10 000 enrôlements.
        foreach (var dto in new object[] { new { name = "x", perimeterId = p, validityDays = 0 }, new { name = "x", perimeterId = p, validityDays = 91 },
                     new { name = "x", perimeterId = p, maxUses = 0 }, new { name = "x", perimeterId = p, maxUses = 10_001 } })
            Assert.Equal(HttpStatusCode.BadRequest, (await manager.PostAsJsonAsync("/api/discovery/agent-tokens", dto)).StatusCode);

        // Ni un utilisateur, ni le gestionnaire d'un autre périmètre.
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", "simple.cfg58").GetAsync("/api/discovery/agent-tokens")).StatusCode);
        var (_, other) = await Perimeter("cfg58b");
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/discovery/agent-tokens/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.PostAsJsonAsync("/api/discovery/agent-tokens", new { name = "x", perimeterId = p })).StatusCode);

        var revoked = await Json(await manager.DeleteAsync($"/api/discovery/agent-tokens/{id}"));
        Assert.Equal("Révoqué", revoked.GetProperty("state").GetString());
    }

    [Fact]
    public async Task CFG_59_l_agent_echange_une_fois_le_jeton_contre_son_identite()
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter("cfg59");
        var token = await Token(manager, p);
        var anon = api.AnonymousClient();

        var enrolled = await anon.PostAsJsonAsync("/api/agent/enroll", Enrollment(token));
        Assert.Equal(HttpStatusCode.Created, enrolled.StatusCode);
        var e = await Json(enrolled);
        Assert.StartsWith("saa_", e.GetProperty("secret").GetString());
        Assert.Equal(24, e.GetProperty("intervalHours").GetInt32());

        // Jeton inconnu, épuisé, expiré ou révoqué : 401 sans détail.
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/agent/enroll", Enrollment("sae_inconnu"))).StatusCode);
        var single = await Token(manager, p, maxUses: 1);
        await Enroll(single, "pc-02");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/agent/enroll", Enrollment(single, "pc-03"))).StatusCode);
        var expiring = await Token(manager, p);
        await using (var db = api.Database())
        {
            var t = await db.AgentEnrollmentTokens.OrderByDescending(x => x.Id).FirstAsync(x => x.PerimeterId == p);
            t.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/agent/enroll", Enrollment(expiring, "pc-04"))).StatusCode);
        // Un jeton d'enrôlement ne dépose jamais de rapport.
        var tokenAsAgent = api.AnonymousClient();
        tokenAsAgent.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Agent", $"1.{token}");
        Assert.Equal(HttpStatusCode.Unauthorized, (await tokenAsAgent.PostAsJsonAsync("/api/agent/report", Report())).StatusCode);

        // Réenrôlé, le même poste reçoit une identité neuve ; l'ancienne est révoquée, l'actif gardé.
        var first = (e.GetProperty("agentId").GetInt32(), e.GetProperty("secret").GetString()!);
        await Json(await AgentClient(first).PostAsJsonAsync("/api/agent/report", Report()));
        var second = await Enroll(token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AgentClient(first).PostAsJsonAsync("/api/agent/report", Report())).StatusCode);
        await using (var db = api.Database())
        {
            var agents = await db.DiscoveryAgents.AsNoTracking().Where(a => a.PerimeterId == p && a.Hostname == "pc-01.corp.local").ToListAsync();
            Assert.Equal("Réenrôlement", agents.Single(a => a.Id == first.Item1).RevokedBy);
            Assert.Equal(agents.Single(a => a.Id == first.Item1).AssetId, agents.Single(a => a.Id == second.Id).AssetId);
            Assert.NotNull(agents.Single(a => a.Id == second.Id).AssetId);
        }

        // Dix refus dans la minute : 429, même avec un jeton valable. La fenêtre est la minute
        // d'horloge (CFG-59) : une boucle à cheval sur deux minutes repart de zéro et le onzième
        // appel passe ; elle commence donc loin de la fin de la minute.
        AgentEnrollGuard.Reset();
        await LoinDeLaFinDeLaMinute();
        for (var i = 0; i < AgentEnrollGuard.MaxFailures; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/agent/enroll", Enrollment("sae_faux"))).StatusCode);
        Assert.Equal((HttpStatusCode)429, (await anon.PostAsJsonAsync("/api/agent/enroll", Enrollment(token, "pc-05"))).StatusCode);
        AgentEnrollGuard.Reset();
    }

    private static async Task LoinDeLaFinDeLaMinute()
    {
        var reste = TimeSpan.FromMinutes(1) - TimeSpan.FromTicks(DateTime.UtcNow.Ticks % TimeSpan.TicksPerMinute);
        if (reste < TimeSpan.FromSeconds(10)) await Task.Delay(reste + TimeSpan.FromMilliseconds(100));
    }

    [Fact]
    public async Task CFG_60_CFG_61_le_rapport_entre_au_sas_et_donne_l_intervalle()
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter("cfg60");
        var agent = await Enroll(await Token(manager, p));
        var client = AgentClient(agent);

        // Sans identité, ou avec un mauvais secret : 401.
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.AnonymousClient().PostAsJsonAsync("/api/agent/report", Report())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AgentClient((agent.Id, "saa_faux")).PostAsJsonAsync("/api/agent/report", Report())).StatusCode);

        var answer = await Json(await client.PostAsJsonAsync("/api/agent/report", Report("SN-AGT-1", "7-Zip", "Firefox")));
        Assert.Equal(24, answer.GetProperty("intervalHours").GetInt32());
        var staged = (await Json(await manager.GetAsync($"/api/discovery/staging?perimeter={p}"))).EnumerateArray().Single();
        Assert.Equal("pc-01.corp.local", staged.GetProperty("hostname").GetString());
        Assert.Contains("Agent", staged.GetProperty("sources").GetString());
        Assert.Equal("10.58.0.21", staged.GetProperty("ipAddress").GetString());
        Assert.Equal("Poste de travail", staged.GetProperty("detectedType").GetString());
        var detail = await Json(await manager.GetAsync($"/api/discovery/staging/{Id(staged)}"));
        Assert.Equal(2, detail.GetProperty("software").GetArrayLength());
        Assert.Contains("Ethernet · 00:1A:2B:3C:4D:5E", detail.GetProperty("asset").GetProperty("interfaces").GetString());

        // Moins de 30 minutes après le précédent : 429 avec Retry-After.
        var tooSoon = await client.PostAsJsonAsync("/api/agent/report", Report());
        Assert.Equal((HttpStatusCode)429, tooSoon.StatusCode);
        Assert.True(int.Parse(tooSoon.Headers.GetValues("Retry-After").Single()) > 0);

        // CFG-61 : l'intervalle du périmètre, réglé par le gestionnaire (1 à 168 heures).
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.PutAsJsonAsync("/api/discovery/agents/settings", new { perimeterId = p, intervalHours = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.PutAsJsonAsync("/api/discovery/agents/settings", new { perimeterId = p, intervalHours = 169 })).StatusCode);
        await Json(await manager.PutAsJsonAsync("/api/discovery/agents/settings", new { perimeterId = p, intervalHours = 12 }));

        // Le rapport suivant remplace les logiciels, et dit le nouvel intervalle.
        await Rewind(agent.Id, TimeSpan.FromMinutes(31));
        Assert.Equal(12, (await Json(await client.PostAsJsonAsync("/api/agent/report", Report("SN-AGT-1", "LibreOffice")))).GetProperty("intervalHours").GetInt32());
        detail = await Json(await manager.GetAsync($"/api/discovery/staging/{Id(staged)}"));
        Assert.Equal("LibreOffice", Assert.Single(detail.GetProperty("software").EnumerateArray()).GetProperty("name").GetString());

        // Mal formé : 400 ; plus d'1 Mio : 413.
        await Rewind(agent.Id, TimeSpan.FromMinutes(31));
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsync("/api/agent/report", new StringContent("{pas du json", Encoding.UTF8, "application/json"))).StatusCode);
        var huge = new StringContent("{\"hostname\":\"" + new string('a', 1024 * 1024) + "\"}", Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await client.PostAsync("/api/agent/report", huge)).StatusCode);

        // Révoqué par le gestionnaire : 401 au rapport suivant, l'actif reste au sas.
        Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync($"/api/discovery/agents/{agent.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/agent/report", Report())).StatusCode);
        Assert.Single((await Json(await manager.GetAsync($"/api/discovery/staging?perimeter={p}"))).EnumerateArray());
    }

    [Fact]
    public async Task CFG_62_un_agent_silencieux_est_signale_au_gestionnaire()
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter("cfg62");
        var agent = await Enroll(await Token(manager, p), "pc-silence");
        await Json(await AgentClient(agent).PostAsJsonAsync("/api/agent/report", Report("SN-AGT-62")));

        var list = await Json(await manager.GetAsync("/api/discovery/agents"));
        var row = list.GetProperty("agents").EnumerateArray().Single(a => Id(a) == agent.Id);
        Assert.Equal(JsonValueKind.Null, row.GetProperty("followUp").ValueKind);
        Assert.Equal("pc-01.corp.local", row.GetProperty("asset").GetProperty("hostname").GetString());
        Assert.Contains(list.GetProperty("perimeters").EnumerateArray(), x => Id(x) == p && x.GetProperty("intervalHours").GetInt32() == 24);

        await Rewind(agent.Id, TimeSpan.FromDays(31));
        row = (await Json(await manager.GetAsync("/api/discovery/agents"))).GetProperty("agents").EnumerateArray().Single(a => Id(a) == agent.Id);
        Assert.StartsWith("Silencieux depuis 31 jours", row.GetProperty("followUp").GetString());
        var console = await Json(await manager.GetAsync($"/api/console?perimeter={p}"));
        Assert.Contains(console.GetProperty("management").GetProperty("agentsToFollow").EnumerateArray(),
            x => Id(x) == agent.Id && x.GetProperty("type").GetString() == "agent");

        // Version : seules des versions lisibles se comparent.
        Assert.True(AgentReports.Outdated("1.0.2", "1.1.0"));
        Assert.False(AgentReports.Outdated("1.1.0", "1.1.0"));
        Assert.False(AgentReports.Outdated("v1.2.0", "1.1.0"));
        Assert.False(AgentReports.Outdated("dev", "1.1.0"));
    }
}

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

    /// <summary>CFG-59 : accord d'un gestionnaire aux enrôlements en attente (un seul ou groupés).</summary>
    private static async Task<HttpResponseMessage> Approve(HttpClient manager, params int[] ids) =>
        await manager.PostAsJsonAsync("/api/discovery/agents/approve", new { ids });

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

        // Réenrôlé, le même poste reçoit une identité neuve, en attente d'accord ; accordée, l'ancienne est
        // révoquée, l'actif gardé.
        var first = (e.GetProperty("agentId").GetInt32(), e.GetProperty("secret").GetString()!);
        await Json(await AgentClient(first).PostAsJsonAsync("/api/agent/report", Report()));
        var second = await Enroll(token);
        await Json(await Approve(manager, second.Id));
        Assert.Equal(HttpStatusCode.Unauthorized, (await AgentClient(first).PostAsJsonAsync("/api/agent/report", Report())).StatusCode);
        await using (var db = api.Database())
        {
            var agents = await db.DiscoveryAgents.AsNoTracking().Where(a => a.PerimeterId == p && a.Hostname == "pc-01.corp.local").ToListAsync();
            Assert.Equal("Réenrôlement", agents.Single(a => a.Id == first.Item1).RevokedBy);
            Assert.Equal(agents.Single(a => a.Id == first.Item1).AssetId, agents.Single(a => a.Id == second.Id).AssetId);
            Assert.NotNull(agents.Single(a => a.Id == second.Id).AssetId);
        }

        // Dix refus dans la minute : 429 aux jetons refusés ; un jeton valable passe. La fenêtre est la minute
        // d'horloge (CFG-59) : une boucle à cheval sur deux minutes repart de zéro et le onzième
        // appel passe ; elle commence donc loin de la fin de la minute.
        AgentEnrollGuard.Reset();
        await LoinDeLaFinDeLaMinute();
        for (var i = 0; i < AgentEnrollGuard.MaxFailures; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/agent/enroll", Enrollment("sae_faux"))).StatusCode);
        var blocked = await anon.PostAsJsonAsync("/api/agent/enroll", Enrollment("sae_faux"));
        Assert.Equal((HttpStatusCode)429, blocked.StatusCode);
        Assert.True(int.Parse(blocked.Headers.GetValues("Retry-After").Single()) > 0);
        Assert.Equal(HttpStatusCode.Created, (await anon.PostAsJsonAsync("/api/agent/enroll", Enrollment(token, "pc-05"))).StatusCode);
        AgentEnrollGuard.Reset();
    }

    private static async Task LoinDeLaFinDeLaMinute()
    {
        var reste = TimeSpan.FromMinutes(1) - TimeSpan.FromTicks(DateTime.UtcNow.Ticks % TimeSpan.TicksPerMinute);
        if (reste < TimeSpan.FromSeconds(10)) await Task.Delay(reste + TimeSpan.FromMilliseconds(100));
    }

    [Fact]
    public async Task CFG_59_un_enrolement_sous_un_nom_connu_attend_l_accord_d_un_gestionnaire()
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter($"cfg59a-{Guid.NewGuid():N}"[..16]);
        var (_, stranger) = await Perimeter($"cfg59b-{Guid.NewGuid():N}"[..16]);
        var name = $"srv-59-{p}";
        var ci = await Server(manager, p, name, $"SN-59-{p}", "00:1A:2B:3C:59:01");
        var token = await Token(manager, p);
        var report = ReportOf(name, $"SN-59-{p}", "00:1A:2B:3C:59:01", "10.59.0.5");

        // Témoin : un nom inconnu du périmètre s'enrôle et rapporte comme avant.
        var fresh = await Enroll(token, $"pc-neuf-{p}");
        await Json(await AgentClient(fresh).PostAsJsonAsync("/api/agent/report", ReportOf($"pc-neuf-{p}", null, "00:1A:2B:3C:59:77", "10.59.0.77")));

        // Le nom d'un CI sans agent : identité rendue, mais en attente ; son rapport attend (429), rien n'entre au sas.
        var pending = await Enroll(token, name);
        var waiting = await AgentClient(pending).PostAsJsonAsync("/api/agent/report", report);
        Assert.Equal((HttpStatusCode)429, waiting.StatusCode);
        Assert.True(int.Parse(waiting.Headers.GetValues("Retry-After").Single()) > 0);
        Assert.Equal(("10.60.0.10", "Debian 13"), await Technical(manager, ci));
        var staged = (await Json(await manager.GetAsync($"/api/discovery/staging?perimeter={p}"))).EnumerateArray().ToList();
        Assert.DoesNotContain(staged, a => a.GetProperty("hostname").GetString() == name);
        var listed = (await Json(await manager.GetAsync("/api/discovery/agents"))).GetProperty("agents").EnumerateArray()
            .Single(a => Id(a) == pending.Id);
        Assert.Equal(JsonValueKind.String, listed.GetProperty("pendingSince").ValueKind);

        // Seul un gestionnaire du périmètre l'accorde ; accordée, l'identité rapporte.
        Assert.Equal(HttpStatusCode.NotFound, (await Approve(stranger, pending.Id)).StatusCode);
        await Json(await Approve(manager, pending.Id));
        Assert.Equal(HttpStatusCode.BadRequest, (await Approve(manager, pending.Id)).StatusCode);
        await Json(await AgentClient(pending).PostAsJsonAsync("/api/agent/report", report));
        Assert.Equal(("10.59.0.5", "Windows 11 Pro"), await Technical(manager, ci));

        // Le nom d'un agent en place : l'agent en place reste actif tant que la nouvelle identité attend.
        var again = await Enroll(token, name);
        var other = await Enroll(token, name.ToUpperInvariant());
        await Rewind(pending.Id, TimeSpan.FromMinutes(31));
        await Json(await AgentClient(pending).PostAsJsonAsync("/api/agent/report", report));
        Assert.Equal((HttpStatusCode)429, (await AgentClient(again).PostAsJsonAsync("/api/agent/report", report)).StatusCode);

        // Refusée par la révocation, une identité en attente n'a plus cours ; l'accord groupé ne laisse rien à moitié.
        Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync($"/api/discovery/agents/{other.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AgentClient(other).PostAsJsonAsync("/api/agent/report", report)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Approve(manager, again.Id, other.Id)).StatusCode);
        Assert.Equal((HttpStatusCode)429, (await AgentClient(again).PostAsJsonAsync("/api/agent/report", report)).StatusCode);
        await Json(await Approve(manager, again.Id));
        Assert.Equal(HttpStatusCode.Unauthorized, (await AgentClient(pending).PostAsJsonAsync("/api/agent/report", report)).StatusCode);
        await using var db = api.Database();
        var agents = await db.DiscoveryAgents.AsNoTracking().Where(a => a.PerimeterId == p).ToListAsync();
        Assert.Equal("Réenrôlement", agents.Single(a => a.Id == pending.Id).RevokedBy);
        Assert.NotNull(agents.Single(a => a.Id == pending.Id).AssetId);
        Assert.Equal(agents.Single(a => a.Id == pending.Id).AssetId, agents.Single(a => a.Id == again.Id).AssetId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CFG_59_le_nom_court_d_un_ci_titre_en_nom_complet_est_connu(bool otherDomain)
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter($"cfg59c-{Guid.NewGuid():N}"[..16]);
        var shortName = $"srv-59c-{p}";
        var ci = await Server(manager, p, $"{shortName}.corp.local", $"SN-59C-{p}", "00:1A:2B:3C:59:0C");
        var token = await Token(manager, p);

        // Témoin : un nom qui n'est que le début du nom court du titre reste inconnu.
        var near = await Enroll(token, "srv-59c");
        await using (var db = api.Database())
            Assert.Null((await db.DiscoveryAgents.AsNoTracking().SingleAsync(a => a.Id == near.Id)).PendingSince);

        // Le nom court du titre, seul ou sous un autre domaine : l'identité attend, son rapport aussi, le CI reste tel quel.
        var pending = await Enroll(token, otherDomain ? $"{shortName.ToUpperInvariant()}.autre.local" : shortName);
        var report = new
        {
            hostname = shortName, domain = "corp.local", operatingSystem = "Windows 11 Pro", kind = "workstation",
            serialNumber = $"SN-59C-{p}", interfaces = new[] { new { name = "Ethernet", mac = "00:1A:2B:3C:59:0C", addresses = new[] { "10.66.6.6" } } }
        };
        Assert.Equal((HttpStatusCode)429, (await AgentClient(pending).PostAsJsonAsync("/api/agent/report", report)).StatusCode);
        Assert.Equal(("10.60.0.10", "Debian 13"), await Technical(manager, ci));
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
    public async Task CFG_59_des_enrolements_simultanes_ne_depassent_pas_le_nombre_permis()
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter("cfg59s");
        var token = await Token(manager, p, maxUses: 2);
        var answers = await Task.WhenAll(Enumerable.Range(1, 8).Select(i =>
            api.AnonymousClient().PostAsJsonAsync("/api/agent/enroll", Enrollment(token, $"pc-s{i}"))));
        Assert.Equal(2, answers.Count(a => a.StatusCode == HttpStatusCode.Created));
        Assert.Equal(6, answers.Count(a => a.StatusCode == HttpStatusCode.Unauthorized));
        await using var db = api.Database();
        Assert.Equal(2, await db.DiscoveryAgents.CountAsync(a => a.PerimeterId == p));
        Assert.Equal(2, (await db.AgentEnrollmentTokens.SingleAsync(t => t.PerimeterId == p)).Uses);
        AgentEnrollGuard.Reset();
    }

    private static object ReportOf(string hostname, string? serial, string mac, string ip) => new
    {
        hostname, operatingSystem = "Windows 11 Pro", kind = "workstation", serialNumber = serial,
        interfaces = new[] { new { name = "Ethernet", mac, addresses = new[] { ip } } }
    };

    private static async Task<JsonElement> Server(HttpClient manager, int perimeter, string title, string? serial, string? mac) =>
        await Json(await manager.PostAsJsonAsync("/api/configuration-items", new
        {
            title, ciType = "Serveur", environment = "Production", perimeterId = perimeter, serialNumber = serial, macAddress = mac,
            ipAddress = "10.60.0.10", operatingSystem = "Debian 13", ownerType = "User", ownerId = "owner.cfg60", ownerDisplayName = "Owner"
        }));

    private static async Task<(string? Ip, string? Os)> Technical(HttpClient c, JsonElement ci)
    {
        var e = await Json(await c.GetAsync($"/api/configuration-items/{Id(ci)}"));
        return (e.GetProperty("ipAddress").GetString(), e.GetProperty("operatingSystem").GetString());
    }

    [Theory]
    [InlineData("srv-paie", null, "00:1A:2B:3C:60:99")]                 // le nom d'un autre
    [InlineData("srv-paie", "SN-PAIE", "00:1A:2B:3C:60:01")]            // toute son identité
    [InlineData("pc-60", "SN-PAIE", "00:1A:2B:3C:60:99")]               // son nom à lui, la série d'un autre
    public async Task CFG_60_un_agent_ne_decrit_que_le_poste_enrole(string hostname, string? serial, string mac)
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter($"cfg60-{Guid.NewGuid():N}"[..16]);
        var name = $"srv-paie-{p}";
        var server = await Server(manager, p, name, $"SN-PAIE-{p}", "00:1A:2B:3C:60:01");
        var known = serial is null ? null : $"{serial}-{p}";
        // Le serveur est déjà connu du sas, rapproché de son CI par un scan.
        await using (var db = api.Database())
        {
            db.Add(new Tafarina.Api.Modules.ServiceConfigurationManagement.DiscoveredAsset
            {
                PerimeterId = p, Hostname = name, SerialNumber = $"SN-PAIE-{p}", MacAddress = "00:1A:2B:3C:60:01", IpAddress = "10.60.0.10",
                DetectedOs = "Debian 13", Sources = "Ssh", MatchedCiId = Id(server),
                Status = Tafarina.Api.Modules.ServiceConfigurationManagement.DiscoveredAsset.Reconciled
            });
            await db.SaveChangesAsync();
        }
        var agent = await Enroll(await Token(manager, p), "pc-60");
        await Json(await AgentClient(agent).PostAsJsonAsync("/api/agent/report", ReportOf(hostname == "srv-paie" ? name : hostname, known, mac, "10.60.0.66")));

        Assert.Equal(("10.60.0.10", "Debian 13"), await Technical(manager, server));
        var assets = (await Json(await manager.GetAsync($"/api/discovery/staging?perimeter={p}"))).EnumerateArray().ToList();
        Assert.Equal(2, assets.Count);
        var scanned = assets.Single(a => a.GetProperty("hostname").GetString() == name);
        Assert.Equal(("Rapproché", "10.60.0.10"), (scanned.GetProperty("status").GetString(), scanned.GetProperty("ipAddress").GetString()));
        var own = assets.Single(a => a.GetProperty("hostname").GetString() == "pc-60");
        Assert.Equal("En conflit", own.GetProperty("status").GetString());
        Assert.Contains("L'agent enrôlé sur pc-60", own.GetProperty("conflictReason").GetString());

        // Revenu à son identité, le poste reprend son actif.
        await Rewind(agent.Id, TimeSpan.FromMinutes(31));
        await Json(await AgentClient(agent).PostAsJsonAsync("/api/agent/report", ReportOf("pc-60", $"SN-60-{p}", "00:1A:2B:3C:60:60", "10.60.0.66")));
        own = (await Json(await manager.GetAsync($"/api/discovery/staging?perimeter={p}"))).EnumerateArray()
            .Single(a => a.GetProperty("hostname").GetString() == "pc-60");
        Assert.Equal("À rapprocher", own.GetProperty("status").GetString());
    }

    [Fact]
    public async Task CFG_60_le_rapport_du_poste_tient_son_CI_a_jour_au_nom_de_l_agent()
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter("cfg60j");
        // Même nom, mais aucune carte ne porte la MAC du CI : au gestionnaire de décider.
        var doubtful = await Server(manager, p, "pc-61", null, "00:1A:2B:3C:61:01");
        var first = await Enroll(await Token(manager, p), "pc-61");
        await Json(await Approve(manager, first.Id));
        await Json(await AgentClient(first).PostAsJsonAsync("/api/agent/report", ReportOf("pc-61", null, "00:1A:2B:3C:61:99", "10.61.0.5")));
        Assert.Equal(("10.60.0.10", "Debian 13"), await Technical(manager, doubtful));

        // Même nom et même MAC : rapproché, et l'historique du CI nomme l'agent.
        var ci = await Server(manager, p, "pc-62", null, "00:1A:2B:3C:62:01");
        var second = await Enroll(await Token(manager, p), "pc-62");
        await Json(await Approve(manager, second.Id));
        await Json(await AgentClient(second).PostAsJsonAsync("/api/agent/report", ReportOf("pc-62", null, "00:1A:2B:3C:62:01", "10.62.0.5")));
        Assert.Equal(("10.62.0.5", "Windows 11 Pro"), await Technical(manager, ci));
        var history = (await Json(await manager.GetAsync($"/api/audit?type=ci&id={Id(ci)}"))).EnumerateArray().ToList();
        Assert.Contains(history, a => a.GetProperty("field").GetString() == "ipAddress" && a.GetProperty("author").GetString() == "agent pc-62");
    }

    [Theory]
    [InlineData("SN-99", "00:1A:2B:3C:64:01", "numéro de série différent")]  // une autre série
    [InlineData(null, "00:1A:2B:3C:64:99", "aucune carte")]                  // une autre carte, sans série
    [InlineData("SN-64", "00:1A:2B:3C:64:01", null)]                         // témoin : le même poste, réinstallé
    public async Task CFG_60_un_agent_reenrole_repasse_le_controle_du_numero_de_serie_et_de_la_MAC(string? serial, string mac, string? conflict)
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter($"cfg60r-{Guid.NewGuid():N}"[..16]);
        var name = $"pc-64-{p}";
        var ci = await Server(manager, p, name, $"SN-64-{p}", "00:1A:2B:3C:64:01");
        var token = await Token(manager, p);
        var first = await Enroll(token, name);
        await Json(await Approve(manager, first.Id)); // nom d'un CI : l'enrôlement attend l'accord (CFG-59)
        await Json(await AgentClient(first).PostAsJsonAsync("/api/agent/report", ReportOf(name, $"SN-64-{p}", "00:1A:2B:3C:64:01", "10.64.0.5")));
        Assert.Equal(("10.64.0.5", "Windows 11 Pro"), await Technical(manager, ci));

        // Réenrôlé sous le même nom : la nouvelle identité reprend l'actif du poste, mais son premier
        // rapport repasse le contrôle du numéro de série et de la MAC contre le CI.
        var again = await Enroll(token, name);
        await Json(await Approve(manager, again.Id)); // nom d'un agent en place : accordé, il le remplace (CFG-59)
        var report = ReportOf(name, serial is null ? null : $"{serial}-{p}", mac, "10.64.0.99");
        await Json(await AgentClient(again).PostAsJsonAsync("/api/agent/report", report));
        var own = (await Json(await manager.GetAsync($"/api/discovery/staging?perimeter={p}"))).EnumerateArray().Single();
        if (conflict is null)
        {
            Assert.Equal(("10.64.0.99", "Windows 11 Pro"), await Technical(manager, ci));
            Assert.Equal("Rapproché", own.GetProperty("status").GetString());
            return;
        }
        Assert.Equal(("10.64.0.5", "Windows 11 Pro"), await Technical(manager, ci));
        Assert.Equal("En conflit", own.GetProperty("status").GetString());
        Assert.Contains(conflict, own.GetProperty("conflictReason").GetString());

        // Le rapport suivant ne passe pas davantage : le conflit reste au gestionnaire.
        await Rewind(again.Id, TimeSpan.FromMinutes(31));
        await Json(await AgentClient(again).PostAsJsonAsync("/api/agent/report", report));
        Assert.Equal(("10.64.0.5", "Windows 11 Pro"), await Technical(manager, ci));
        own = (await Json(await manager.GetAsync($"/api/discovery/staging?perimeter={p}"))).EnumerateArray().Single();
        Assert.Equal("En conflit", own.GetProperty("status").GetString());
    }

    [Fact]
    public async Task CFG_60_un_rapport_rapproche_d_un_ci_d_un_autre_nom_attend_le_gestionnaire()
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter($"cfg60t-{Guid.NewGuid():N}"[..16]);
        var token = await Token(manager, p);
        // Enrôlés avant que leur nom ne soit en CMDB : ni l'un ni l'autre n'attend d'accord (CFG-59).
        var agent = await Enroll(token, $"x-60t-{p}");
        var witness = await Enroll(token, $"pc-60t-{p}");
        var ci = await Server(manager, p, $"srv-60t-{p}", $"SN-60T-{p}", "00:1A:2B:3C:60:7A");
        var named = await Server(manager, p, $"pc-60t-{p}.corp.local", $"SN-60W-{p}", "00:1A:2B:3C:60:7B");
        var report = ReportOf($"x-60t-{p}", $"SN-60T-{p}", "00:1A:2B:3C:60:7A", "10.77.0.66");

        // Le numéro de série et la MAC du CI, sous un autre nom : l'actif passe En conflit, le CI reste tel quel.
        await Json(await AgentClient(agent).PostAsJsonAsync("/api/agent/report", report));
        Assert.Equal(("10.60.0.10", "Debian 13"), await Technical(manager, ci));
        var asset = (await Json(await manager.GetAsync($"/api/discovery/staging?perimeter={p}"))).EnumerateArray()
            .Single(a => a.GetProperty("hostname").GetString() == $"x-60t-{p}");
        Assert.Equal("En conflit", asset.GetProperty("status").GetString());
        Assert.Contains($"srv-60t-{p}", asset.GetProperty("conflictReason").GetString());

        // Témoin : un poste rapproché d'un CI à son nom (nom court du rapport, CI titré en nom complet) passe comme avant.
        await Json(await AgentClient(witness).PostAsJsonAsync("/api/agent/report",
            new
            {
                hostname = $"pc-60t-{p}", domain = "corp.local", operatingSystem = "Windows 11 Pro", kind = "workstation", serialNumber = $"SN-60W-{p}",
                interfaces = new[] { new { name = "Ethernet", mac = "00:1A:2B:3C:60:7B", addresses = new[] { "10.60.7.11" } } }
            }));
        Assert.Equal(("10.60.7.11", "Windows 11 Pro"), await Technical(manager, named));

        // Tranché par un gestionnaire en faveur du CI, le conflit ne revient pas au rapport suivant.
        await Json(await manager.PostAsJsonAsync($"/api/discovery/staging/{Id(asset)}/reconcile", new { action = "update", targetCiId = Id(ci) }));
        await Rewind(agent.Id, TimeSpan.FromMinutes(31));
        await Json(await AgentClient(agent).PostAsJsonAsync("/api/agent/report", ReportOf($"x-60t-{p}", $"SN-60T-{p}", "00:1A:2B:3C:60:7A", "10.77.0.67")));
        Assert.Equal(("10.77.0.67", "Windows 11 Pro"), await Technical(manager, ci));
        asset = (await Json(await manager.GetAsync($"/api/discovery/staging?perimeter={p}"))).EnumerateArray()
            .Single(a => a.GetProperty("hostname").GetString() == $"x-60t-{p}");
        Assert.Equal("Rapproché", asset.GetProperty("status").GetString());
    }

    [Fact]
    public async Task CFG_62_un_agent_silencieux_est_signale_au_gestionnaire()
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter("cfg62");
        var agent = await Enroll(await Token(manager, p));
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

    [Fact]
    public async Task CFG_62_une_identite_en_attente_d_accord_est_signalee_au_gestionnaire()
    {
        AgentEnrollGuard.Reset();
        var (p, manager) = await Perimeter($"cfg62b-{Guid.NewGuid():N}"[..16]);
        var name = $"srv-62-{p}";
        await Server(manager, p, name, $"SN-62-{p}", "00:1A:2B:3C:62:01");
        var token = await Token(manager, p);
        var pending = await Enroll(token, name);
        var fresh = await Enroll(token, $"pc-neuf-{p}");

        // Le nom d'un CI : l'identité attend l'accord, signalée dans la liste et dans les relances de la console.
        JsonElement Row(JsonElement list, int id) => list.GetProperty("agents").EnumerateArray().Single(a => Id(a) == id);
        var list = await Json(await manager.GetAsync("/api/discovery/agents"));
        Assert.StartsWith("En attente d'accord", Row(list, pending.Id).GetProperty("followUp").GetString());
        Assert.Equal(JsonValueKind.Null, Row(list, fresh.Id).GetProperty("followUp").ValueKind);
        var console = await Json(await manager.GetAsync($"/api/console?perimeter={p}"));
        Assert.Contains(console.GetProperty("management").GetProperty("agentsToFollow").EnumerateArray(),
            x => Id(x) == pending.Id && x.GetProperty("title").GetString()!.StartsWith("En attente d'accord"));

        // Une attente de plus de 30 jours reste une attente d'accord : l'agent n'a pas pu rapporter.
        await using (var db = api.Database())
        {
            var a = await db.DiscoveryAgents.FirstAsync(x => x.Id == pending.Id);
            (a.EnrolledAt, a.PendingSince) = (a.EnrolledAt.AddDays(-31), a.PendingSince!.Value.AddDays(-31));
            await db.SaveChangesAsync();
        }
        list = await Json(await manager.GetAsync("/api/discovery/agents"));
        Assert.StartsWith("En attente d'accord", Row(list, pending.Id).GetProperty("followUp").GetString());

        // Accordée, l'identité n'est plus à suivre pour ce motif.
        await Json(await Approve(manager, pending.Id));
        await Json(await AgentClient(pending).PostAsJsonAsync("/api/agent/report", ReportOf(name, $"SN-62-{p}", "00:1A:2B:3C:62:01", "10.62.0.5")));
        list = await Json(await manager.GetAsync("/api/discovery/agents"));
        Assert.Equal(JsonValueKind.Null, Row(list, pending.Id).GetProperty("followUp").ValueKind);
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Incidents and problems, batch 2: INC-04, INC-05, INC-10, INC-15, INC-17, PRB-07, PRB-20, PRB-22.</summary>
[Collection("api-pratiques")]
public class IncidentProblemLot2Tests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string? Str(JsonElement e, string p) => e.GetProperty(p).GetString();

    private static object Incident(string title, string? status = null, bool major = false, string ownerType = "User", string owner = "tech.inc",
        string? channel = null, string? caller = null, string? escalation = null) => new
        {
            title, description = "d", impact = "Medium", urgency = "Medium", category = "", affectedService = "", status, isMajor = major,
            ownerType, ownerId = owner, ownerDisplayName = owner, channel, callerId = caller, callerDisplayName = caller,
            escalationReason = escalation, resolution = status is "Resolved" or "Closed" ? "Rétabli" : null, resolutionCode = status is "Resolved" or "Closed" ? "Fix applied" : null
        };

    private static object Problem(string title, string? status = null, string? source = null, string? rootCause = null) => new
    {
        title, description = "d", status, impact = "Medium", urgency = "Medium", category = "", affectedService = "", source, rootCause
    };

    [Fact]
    public async Task INC_04_INC_05_channel_and_affected_user_notified_of_the_resolution()
    {
        var agent = api.Client("User", "agent.inc05");
        var unknown = await agent.PostAsJsonAsync("/api/incidents", Incident("Canal inconnu", channel: "Pigeon"));
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Contains("Invalid value for Channel", await unknown.Content.ReadAsStringAsync());
        var i = await Json(await agent.PostAsJsonAsync("/api/incidents", Incident("Messagerie bloquée", channel: "Phone", caller: "utilisateur.inc05")));
        Assert.Equal(("Phone", "utilisateur.inc05", "agent.inc05"), (Str(i, "channel"), Str(i, "callerId"), Str(i, "createdBy")));
        await Json(await agent.PutAsJsonAsync($"/api/incidents/{Id(i)}", Incident("Messagerie bloquée", "Resolved", channel: "Phone", caller: "utilisateur.inc05")));
        await using var db = api.Database();
        Assert.True(await db.Notifications.AnyAsync(n => n.TargetType == "incident" && n.TargetId == Id(i)
                                                         && n.RecipientId == "utilisateur.inc05" && n.Event == "Incident resolved"));
    }

    [Fact]
    public async Task INC_10_only_a_manager_closes_a_resolved_incident()
    {
        var user = api.Client("User", "user.inc10");
        var i = await Json(await user.PostAsJsonAsync("/api/incidents", Incident("Boîte pleine INC-10", owner: "user.inc10")));
        var url = $"/api/incidents/{Id(i)}";
        await Json(await user.PutAsJsonAsync(url, Incident("Boîte pleine INC-10", "Resolved", owner: "user.inc10")));

        // The User resolves, but does not close: closure is a manager's decision.
        Assert.Equal(HttpStatusCode.Forbidden, (await user.PutAsJsonAsync(url, Incident("Boîte pleine INC-10", "Closed", owner: "user.inc10"))).StatusCode);
        var closed = await Json(await api.Client("Manager", "chef.inc10").PutAsJsonAsync(url, Incident("Boîte pleine INC-10", "Closed", owner: "user.inc10")));
        Assert.Equal("Closed", Str(closed, "status"));
    }

    [Fact]
    public async Task INC_10_a_resolved_incident_closes_on_its_own_after_the_reopening_window()
    {
        var user = api.Client("User", "user.inc10a");
        var admin = api.Client("Admin", "admin.inc10a");
        async Task<int> Resolved(string title, int daysAgo, bool security = false)
        {
            var i = await Json(await (security ? admin : user).PostAsJsonAsync("/api/incidents", new
            {
                title, impact = "High", urgency = "High", isSecurity = security,
                ownerType = "User", ownerId = "user.inc10a", ownerDisplayName = "user.inc10a", callerId = "appelant.inc10a", callerDisplayName = "appelant"
            }));
            if (security)
                await Json(await admin.PostAsJsonAsync($"/api/incidents/{Id(i)}/qualification",
                    new { nis2Important = true, personalDataBreach = false, personalDataBreachReason = "Aucune donnée" }));
            await Json(await (security ? admin : user).PutAsJsonAsync($"/api/incidents/{Id(i)}", new
            {
                title, description = "d", impact = "High", urgency = "High", status = "Resolved", isSecurity = security,
                ownerType = "User", ownerId = "user.inc10a", ownerDisplayName = "user.inc10a", callerId = "appelant.inc10a", callerDisplayName = "appelant",
                resolution = "Rétabli", resolutionCode = "Fix applied"
            }));
            await using var db = api.Database();
            var e = await db.Incidents.SingleAsync(x => x.Id == Id(i));
            e.ResolvedAt = DateTime.UtcNow.AddDays(-daysAgo);
            await db.SaveChangesAsync();
            return Id(i);
        }
        var old = await Resolved("Imprimante INC-10 ancienne", 20);
        // #335: 8 calendar days, at least 6 working days — INC-11 reopening stays possible.
        var recent = await Resolved("Imprimante INC-10 récente", 8);
        // INC-43: a cyber incident is not closed, even automatically, with a notification in progress.
        var cyber = await Resolved("Intrusion INC-10", 20, security: true);

        await Json(await admin.PostAsync("/api/notifications/run", null));
        await using var check = api.Database();
        var states = await check.Incidents.Where(x => x.Id == old || x.Id == recent || x.Id == cyber).ToDictionaryAsync(x => x.Id);
        Assert.Equal("Closed", states[old].Status);
        Assert.NotNull(states[old].ClosedAt);
        Assert.Equal("Resolved", states[recent].Status);
        Assert.Equal("Resolved", states[cyber].Status);
        Assert.True(await check.Notifications.AnyAsync(n => n.TargetType == "incident" && n.TargetId == old
                                                            && n.RecipientId == "appelant.inc10a" && n.Event == "Incident closed automatically"));
        // Closed, it can no longer be reopened (INC-11): automatic closure happens only beyond the window.
        Assert.False((await user.PutAsJsonAsync($"/api/incidents/{old}", new
        {
            title = "Imprimante INC-10 ancienne", description = "d", impact = "High", urgency = "High", status = "In progress", reopenReason = "Revenu",
            ownerType = "User", ownerId = "user.inc10a", ownerDisplayName = "user.inc10a", resolution = "Rétabli", resolutionCode = "Fix applied"
        })).IsSuccessStatusCode);
    }

    [Fact]
    public async Task INC_15_PRB_22_a_major_incident_is_resolved_linked_to_a_problem()
    {
        var manager = api.Client("Manager", "chef.inc15");
        var i = await Json(await manager.PostAsJsonAsync("/api/incidents", Incident("Panne générale du SI", major: true, owner: "chef.inc15")));
        var url = $"/api/incidents/{Id(i)}";
        var refused = await manager.PutAsJsonAsync(url, Incident("Panne générale du SI", "Resolved", major: true, owner: "chef.inc15"));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("problem", await refused.Content.ReadAsStringAsync());
        var p = await Json(await manager.PostAsJsonAsync("/api/problems", Problem("Cause de la panne générale", source: "Proactive")));
        await Json(await manager.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(i), toReference = Str(p, "reference") }));
        await Json(await manager.PutAsJsonAsync(url, Incident("Panne générale du SI", "Resolved", major: true, owner: "chef.inc15")));

        // PRB-22: a major incident resolved without a problem (from before the rule) calls for a problem to open.
        var legacy = await Json(await manager.PostAsJsonAsync("/api/incidents", Incident("Ancien majeur", major: true, owner: "chef.inc15")));
        await using (var db = api.Database())
        {
            var e = await db.Incidents.SingleAsync(x => x.Id == Id(legacy));
            (e.Status, e.ResolvedAt) = ("Resolved", DateTime.UtcNow);
            await db.SaveChangesAsync();
        }
        var decisions = (await Json(await manager.GetAsync("/api/console"))).GetProperty("management").GetProperty("decisions").EnumerateArray().ToList();
        Assert.Contains(decisions, d => Str(d, "type") == "incident" && Id(d) == Id(legacy) && Str(d, "status") == "Problem to open");
        Assert.DoesNotContain(decisions, d => Str(d, "type") == "incident" && Id(d) == Id(i));
    }

    [Fact]
    public async Task INC_17_escalation_to_another_group_with_a_reason()
    {
        var agent = api.Client("User", "agent.inc17");
        var i = await Json(await agent.PostAsJsonAsync("/api/incidents", Incident("VPN instable", ownerType: "Group", owner: "GRP-N1")));
        var url = $"/api/incidents/{Id(i)}";
        Assert.Equal(HttpStatusCode.BadRequest, (await agent.PutAsJsonAsync(url, Incident("VPN instable", ownerType: "Group", owner: "GRP-RESEAU"))).StatusCode);
        var escalated = await Json(await agent.PutAsJsonAsync(url, Incident("VPN instable", ownerType: "Group", owner: "GRP-RESEAU",
            escalation: "Diagnostic réseau requis")));
        Assert.Equal(("GRP-RESEAU", "Diagnostic réseau requis"), (Str(escalated, "ownerId"), Str(escalated, "escalationReason")));
        // A new escalation asks for a new reason; the same group keeps the reason without asking for one.
        Assert.Equal(HttpStatusCode.BadRequest, (await agent.PutAsJsonAsync(url, Incident("VPN instable", ownerType: "Group", owner: "GRP-SYSTEME",
            escalation: "Diagnostic réseau requis"))).StatusCode);
        await Json(await agent.PutAsJsonAsync(url, Incident("VPN instable (précisé)", ownerType: "Group", owner: "GRP-RESEAU", escalation: "Diagnostic réseau requis")));
        var history = await Json(await agent.GetAsync($"/api/audit?type=incident&id={Id(i)}"));
        Assert.Contains("Diagnostic réseau requis", history.GetRawText());
    }

    [Fact]
    public async Task PRB_20_a_reactive_problem_leaves_New_linked_to_an_incident()
    {
        var m = api.Client("Manager", "chef.prb20");
        var p = await Json(await m.PostAsJsonAsync("/api/problems", Problem("Lenteurs récurrentes")));
        Assert.Equal("Reactive", Str(p, "source"));
        var url = $"/api/problems/{Id(p)}";
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync(url, Problem("Lenteurs récurrentes", "Under analysis"))).StatusCode);
        // An analysis does not move it to Under analysis as long as no incident is linked.
        await Json(await m.PostAsJsonAsync($"/api/problems/{Id(p)}/analyses", new { method = "FIVE_WHYS", dataJson = "{}", conclusion = (string?)null }));
        Assert.Equal("New", Str(await Json(await m.GetAsync(url)), "status"));
        var i = await Json(await m.PostAsJsonAsync("/api/incidents", Incident("Lenteur du portail")));
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "problem", fromId = Id(p), toReference = Str(i, "reference") }));
        Assert.Equal("Under analysis", Str(await Json(await m.PutAsJsonAsync(url, Problem("Lenteurs récurrentes", "Under analysis"))), "status"));
        // Proactive: no incident required.
        var proactive = await Json(await m.PostAsJsonAsync("/api/problems", Problem("Fin de support du SGBD", source: "Proactive")));
        await Json(await m.PutAsJsonAsync($"/api/problems/{Id(proactive)}", Problem("Fin de support du SGBD", "Under analysis", "Proactive")));
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync("/api/problems", Problem("Source inconnue", source: "Curatif"))).StatusCode);
    }

    [Fact]
    public async Task PRB_07_validating_the_conclusion_of_an_analysis_as_root_cause()
    {
        var m = api.Client("Manager", "chef.prb07");
        var p = await Json(await m.PostAsJsonAsync("/api/problems", Problem("Coupures Wi-Fi", source: "Proactive")));
        var empty = await Json(await m.PostAsJsonAsync($"/api/problems/{Id(p)}/analyses", new { method = "FIVE_WHYS", dataJson = "{}", conclusion = (string?)null }));
        var a = await Json(await m.PostAsJsonAsync($"/api/problems/{Id(p)}/analyses",
            new { method = "ISHIKAWA", dataJson = "{}", conclusion = "Micrologiciel des bornes défaillant" }));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", "agent.prb07").PostAsync($"/api/problems/{Id(p)}/analyses/{Id(a)}/validate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsync($"/api/problems/{Id(p)}/analyses/{Id(empty)}/validate", null)).StatusCode);
        var validated = await Json(await m.PostAsync($"/api/problems/{Id(p)}/analyses/{Id(a)}/validate", null));
        Assert.NotEqual(JsonValueKind.Null, validated.GetProperty("validatedAt").ValueKind);
        Assert.Equal("Micrologiciel des bornes défaillant", Str(await Json(await m.GetAsync($"/api/problems/{Id(p)}")), "rootCause"));
    }
}

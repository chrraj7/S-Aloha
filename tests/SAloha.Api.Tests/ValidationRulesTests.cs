using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>Step 3 of batch 1: validations and mandatory fields of the practices.</summary>
[Collection("api")]
public class ValidationRulesTests(ApiFixture api)
{
    private const string Owner = "hery.rakoto";

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task<string> Refused(HttpResponseMessage res, HttpStatusCode code = HttpStatusCode.BadRequest)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == code, $"Attendu {(int)code}, reçu {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;
    private static bool IsNull(JsonElement e, string p) => e.GetProperty(p).ValueKind == JsonValueKind.Null;
    /// <summary>Date to the microsecond: the response of a save carries the value in memory, a re-read the PostgreSQL one.</summary>
    private static long Micro(string? iso) => DateTime.Parse(iso!).ToUniversalTime().Ticks / 10;

    // ---------- Incidents ----------

    private static object Incident(string title, string? status = null, string? owner = null,
        string? code = null, string? resolution = "Redémarrage", string? reopenReason = null) => new
        {
            title, impact = "Medium", urgency = "Medium", status, resolution, resolutionCode = code,
            reopenReason,
            ownerType = owner is null ? null : "User", ownerId = owner, ownerDisplayName = owner
        };

    [Fact]
    public async Task INC_06_taking_on_with_an_owner_and_first_response_timestamped()
    {
        var c = api.Client();
        var i = await Json(await c.PostAsJsonAsync("/api/incidents", Incident("INC-06")));
        Assert.Contains("owner", await Refused(await c.PutAsJsonAsync($"/api/incidents/{Id(i)}", Incident("INC-06", "In progress"))));

        var taken = await Json(await c.PutAsJsonAsync($"/api/incidents/{Id(i)}", Incident("INC-06", "In progress", Owner)));
        var first = taken.GetProperty("firstResponseAt").GetString();
        Assert.NotNull(first);
        await Json(await c.PutAsJsonAsync($"/api/incidents/{Id(i)}", Incident("INC-06", "Resolved", Owner, "Fix applied")));
        var reopened = await Json(await c.PutAsJsonAsync($"/api/incidents/{Id(i)}", Incident("INC-06", "In progress", Owner, "Fix applied", reopenReason: "Symptôme réapparu")));
        Assert.Equal(Micro(first), Micro(reopened.GetProperty("firstResponseAt").GetString()));   // first taking on, never rewritten
    }

    [Fact]
    public async Task INC_08_closed_resolution_code_and_linked_duplicate()
    {
        var c = api.Client();
        var kept = await Json(await c.PostAsJsonAsync("/api/incidents", Incident("INC-08 conservé")));
        var dup = await Json(await c.PostAsJsonAsync("/api/incidents", Incident("INC-08 doublon")));
        var url = $"/api/incidents/{Id(dup)}";

        Assert.Contains("resolution code", await Refused(await c.PutAsJsonAsync(url, Incident("INC-08 doublon", "Resolved"))));
        await Refused(await c.PutAsJsonAsync(url, Incident("INC-08 doublon", "Resolved", code: "Réparé")));
        Assert.Contains("linked", await Refused(await c.PutAsJsonAsync(url, Incident("INC-08 doublon", "Resolved", code: "Duplicate"))));

        await Json(await c.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(dup), toReference = Ref(kept) }));
        var resolved = await Json(await c.PutAsJsonAsync(url, Incident("INC-08 doublon", "Resolved", code: "Duplicate")));
        Assert.Equal("Duplicate", resolved.GetProperty("resolutionCode").GetString());
    }

    // ---------- Requests ----------

    [Fact]
    public async Task REQ_06_reasoned_rejection()
    {
        var m = api.Client("Manager");
        object Dto(string? status, string? reason = null) => new { title = "REQ-06", requestedItem = "Accès", status, rejectionReason = reason };
        var r = await Json(await m.PostAsJsonAsync("/api/requests", Dto(null)));
        Assert.Contains("Give a reason for the rejection", await Refused(await m.PutAsJsonAsync($"/api/requests/{Id(r)}", Dto("Rejected"))));
        var rejected = await Json(await m.PutAsJsonAsync($"/api/requests/{Id(r)}", Dto("Rejected", "Accès non justifié")));
        Assert.Equal("Accès non justifié", rejected.GetProperty("rejectionReason").GetString());
    }

    // ---------- Changes ----------

    private static readonly DateTime Slot = DateTime.UtcNow.Date.AddDays(40).AddHours(20);

    private static object Change(string? status, string plan = "", string? reason = null, bool end = true) => new
    {
        title = "CHG-12", changeType = "Normal", risk = "Medium", status,
        implementationPlan = plan, backoutPlan = plan, rejectionReason = reason,
        plannedStart = Slot, plannedEnd = end ? Slot.AddHours(1) : (DateTime?)null
    };

    [Fact]
    public async Task CHG_12_13_17_plans_at_assessment_planned_end_and_reasoned_rejection()
    {
        var m = api.Client("Manager");
        var c = await Json(await m.PostAsJsonAsync("/api/changes", Change(null)));
        var url = $"/api/changes/{Id(c)}";
        await ChangeTestData.LinkCiAsync(m, Id(c));   // CHG-16
        Assert.Contains("implementation plan", await Refused(await m.PutAsJsonAsync(url, Change("Assessed"))));
        await Json(await m.PutAsJsonAsync(url, Change("Assessed", "Procedure")));
        Assert.Contains("Give a reason for the rejection", await Refused(await m.PutAsJsonAsync(url, Change("Rejected", "Procedure"))));

        var authority = api.Client("Manager", "chef.chg12");
        await Json(await authority.PutAsJsonAsync(url, Change("Authorised", "Procedure")));   // CHG-21
        // The authority, not the requester: the slot changed by the requester would send it back to Assessed (CHG-07).
        Assert.Contains("planned start and end", await Refused(await authority.PutAsJsonAsync(url, Change("Scheduled", "Procedure", end: false))));
        await Json(await m.PutAsJsonAsync(url, Change("Scheduled", "Procedure")));

        var other = await Json(await m.PostAsJsonAsync("/api/changes", Change(null, "Procedure")));
        await ChangeTestData.LinkCiAsync(m, Id(other));
        await Json(await m.PutAsJsonAsync($"/api/changes/{Id(other)}", Change("Assessed", "Procedure")));
        await Json(await m.PutAsJsonAsync($"/api/changes/{Id(other)}", Change("Rejected", "Procedure", "Créneau de gel")));
    }

    // ---------- Configuration ----------

    private static object Ci(string title, string env = "Production", string? status = null, string? owner = Owner) => new
    {
        title, ciType = "Server", environment = env, status,
        ownerType = owner is null ? null : "User", ownerId = owner, ownerDisplayName = owner
    };

    [Fact]
    public async Task CFG_11_owner_mandatory_in_service()
    {
        var c = api.Client();
        Assert.Contains("owner", await Refused(await c.PostAsJsonAsync("/api/configuration-items", Ci("cfg11-a", owner: null))));
        var planned = await Json(await c.PostAsJsonAsync("/api/configuration-items", Ci("cfg11-b", status: "Scheduled", owner: null)));
        await Refused(await c.PutAsJsonAsync($"/api/configuration-items/{Id(planned)}", Ci("cfg11-b", status: "In service", owner: null)));
        await Json(await c.PutAsJsonAsync($"/api/configuration-items/{Id(planned)}", Ci("cfg11-b", status: "In service")));
    }

    [Fact]
    public async Task CFG_17_unique_name_per_environment_excluding_retired_CIs()
    {
        var c = api.Client("Manager");
        var first = await Json(await c.PostAsJsonAsync("/api/configuration-items", Ci("SRV-UNIQUE-01")));
        Assert.Contains("already exists", await Refused(await c.PostAsJsonAsync("/api/configuration-items", Ci("srv-unique-01")), HttpStatusCode.Conflict));
        await Json(await c.PostAsJsonAsync("/api/configuration-items", Ci("SRV-UNIQUE-01", "Acceptance")));

        await Json(await c.PutAsJsonAsync($"/api/configuration-items/{Id(first)}", Ci("SRV-UNIQUE-01", status: "Retired")));
        await Json(await c.PostAsJsonAsync("/api/configuration-items", Ci("SRV-UNIQUE-01")));   // the old one is retired
    }

    // ---------- Service levels ----------

    [Fact]
    public async Task SLM_11_and_SLM_03_owner_service_and_consistent_SLA()
    {
        var m = api.Client("Manager");
        object Svc(string? status, string? owner) => new
        {
            title = "SLM ERP", criticality = "High", status,
            ownerType = owner is null ? null : "User", ownerId = owner, ownerDisplayName = owner
        };
        Assert.Contains("service owner", await Refused(await m.PostAsJsonAsync("/api/services", Svc("In service", null))));
        var designing = await Json(await m.PostAsJsonAsync("/api/services", Svc(null, null)));
        var running = await Json(await m.PostAsJsonAsync("/api/services", Svc("In service", Owner)));

        object Sla(int serviceId, string? status, int? p4 = 48, int p3 = 16) => new
        {
            title = "SLA", serviceId, customer = "Finance", status, validFrom = DateTime.UtcNow.Date,
            resolutionHoursP1 = 2, resolutionHoursP2 = 6, resolutionHoursP3 = p3, resolutionHoursP4 = p4
        };
        async Task<string> Activate(int serviceId, object dto)
        {
            var a = await Json(await m.PostAsJsonAsync("/api/agreements", Sla(serviceId, null)));
            return await Refused(await m.PutAsJsonAsync($"/api/agreements/{Id(a)}", dto));
        }
        Assert.Contains("P1 to P4", await Activate(Id(running), Sla(Id(running), "Active", p4: null)));
        Assert.Contains("increase", await Activate(Id(running), Sla(Id(running), "Active", p3: 60)));
        Assert.Contains("in service", await Activate(Id(designing), Sla(Id(designing), "Active")));

        var ok = await Json(await m.PostAsJsonAsync("/api/agreements", Sla(Id(running), null)));
        await Json(await m.PutAsJsonAsync($"/api/agreements/{Id(ok)}", Sla(Id(running), "Active")));
        Assert.Contains("already in force", await Activate(Id(running), Sla(Id(running), "Active")));
    }

    // ---------- Continual improvement ----------

    [Fact]
    public async Task CSI_13_14_16_measurements_step_and_reasoned_abandonment()
    {
        var m = api.Client("Manager");
        object Dto(string? status, int step = 1, bool measured = true, string? abandon = null, string? outcome = null) => new
        {
            title = "CSI", step, priority = "Medium", status, outcome, abandonReason = abandon,
            benefit = measured ? "Délai réduit" : "", baseline = measured ? "5 j" : "", target = measured ? "2 j" : "", value = 2, effort = 2,
            ownerType = "User", ownerId = "porteur.csi13", ownerDisplayName = "porteur.csi13"   // § 4: owner filled in to commit it
        };
        var a = await Json(await m.PostAsJsonAsync("/api/improvements", Dto(null, measured: false)));
        var url = $"/api/improvements/{Id(a)}";
        Assert.Contains("is measured", await Refused(await m.PutAsJsonAsync(url, Dto("Validated", measured: false))));
        await Json(await m.PutAsJsonAsync(url, Dto("Validated")));
        await Json(await m.PutAsJsonAsync(url, Dto("In progress", 5)));
        Assert.Contains("step 6", await Refused(await m.PutAsJsonAsync(url, Dto("Completed", 5, outcome: "2,5 j"))));
        Assert.Contains("Give a reason for abandoning", await Refused(await m.PutAsJsonAsync(url, Dto("Abandoned", 5))));
        await Json(await m.PutAsJsonAsync(url, Dto("Completed", 6, outcome: "2,5 j")));
    }

    // ---------- Problems ----------

    private static object Problem(string? status = null, string impact = "Medium", string? workaround = null,
        string? rootCause = null, string? closure = null) => new
        {
            title = "PRB", description = "d", status, impact, urgency = "Medium", category = "c", affectedService = "s",
            knownErrorWorkaround = workaround, rootCause, closureCode = closure, reopenReason = "Réouverture motivée (PRB-10)", source = "Proactive"
        };

    private static object Action(string? status = null, string a = "lova.rabe", int approvers = 1) => new
    {
        title = "Corriger", description = "", status, dueDate = (DateTime?)null,
        raci = new[] { new { role = "R", assigneeType = "User", assigneeId = "fara.rasoa", assigneeDisplayName = "Fara" } }
            .Concat(Enumerable.Range(0, approvers).Select(i => new { role = "A", assigneeType = "User", assigneeId = a + i, assigneeDisplayName = "A" }))
            .ToArray()
    };

    [Fact]
    public async Task PRB_02_closed_values_of_the_problems_module()
    {
        var m = api.Client("Manager");
        await Refused(await m.PostAsJsonAsync("/api/problems", Problem(impact: "Énorme")));
        var p = await Json(await m.PostAsJsonAsync("/api/problems", Problem()));
        await Refused(await m.PutAsJsonAsync($"/api/problems/{Id(p)}", Problem(impact: "Énorme")));
        await Refused(await m.PostAsJsonAsync($"/api/problems/{Id(p)}/analyses", new { method = "PARETO", dataJson = "{}", conclusion = (string?)null }));
        var bad = new
        {
            title = "x", description = "", status = (string?)null, dueDate = (DateTime?)null,
            raci = new[] { new { role = "X", assigneeType = "User", assigneeId = "a", assigneeDisplayName = "a" } }
        };
        await Refused(await m.PostAsJsonAsync($"/api/problems/{Id(p)}/actions", bad));
        var action = await Json(await m.PostAsJsonAsync($"/api/problems/{Id(p)}/actions", Action()));
        await Refused(await m.PutAsJsonAsync($"/api/actions/{Id(action)}", Action("Finie")));
    }

    [Fact]
    public async Task PRB_11_12_13_14_lifecycle_conditions()
    {
        var m = api.Client("Manager");
        var p = await Json(await m.PostAsJsonAsync("/api/problems", Problem()));
        var url = $"/api/problems/{Id(p)}";
        await Json(await m.PutAsJsonAsync(url, Problem("Under analysis")));
        Assert.Contains("workaround", await Refused(await m.PutAsJsonAsync(url, Problem("Known error"))));
        await Json(await m.PutAsJsonAsync(url, Problem("Known error", workaround: "Relancer")));

        var action = await Json(await m.PostAsJsonAsync($"{url}/actions", Action()));
        Assert.Contains("root cause", await Refused(await m.PutAsJsonAsync(url, Problem("Resolved", workaround: "Relancer"))));
        Assert.Contains("still open", await Refused(await m.PutAsJsonAsync(url, Problem("Resolved", workaround: "Relancer", rootCause: "Fuite"))));
        await Json(await m.PutAsJsonAsync($"/api/actions/{Id(action)}", Action("Cancelled")));
        Assert.Contains("at least one", await Refused(await m.PutAsJsonAsync(url, Problem("Resolved", workaround: "Relancer", rootCause: "Fuite"))));
        await Json(await m.PutAsJsonAsync($"/api/actions/{Id(action)}", Action("Done")));
        var resolved = await Json(await m.PutAsJsonAsync(url, Problem("Resolved", workaround: "Relancer", rootCause: "Fuite")));
        Assert.False(IsNull(resolved, "resolvedAt"));   // PRB-14

        Assert.Contains("Fixed", await Refused(await m.PutAsJsonAsync(url, Problem("Closed", workaround: "Relancer", rootCause: "Fuite", closure: "Duplicate"))));
        var closed = await Json(await m.PutAsJsonAsync(url, Problem("Closed", workaround: "Relancer", rootCause: "Fuite", closure: "Fixed")));
        Assert.Equal("Fixed", closed.GetProperty("closureCode").GetString());

        var reopened = await Json(await m.PutAsJsonAsync(url, Problem("Under analysis", workaround: "Relancer", rootCause: "Fuite", closure: "Fixed")));
        Assert.True(IsNull(reopened, "resolvedAt") && IsNull(reopened, "closureCode") && IsNull(reopened, "closedAt"));
    }

    [Fact]
    public async Task PRB_13_duplicate_linked_to_the_kept_problem()
    {
        var m = api.Client("Manager");
        var kept = await Json(await m.PostAsJsonAsync("/api/problems", Problem()));
        var dup = await Json(await m.PostAsJsonAsync("/api/problems", Problem()));
        var url = $"/api/problems/{Id(dup)}";
        Assert.Contains("linked", await Refused(await m.PutAsJsonAsync(url, Problem("Closed", closure: "Duplicate"))));
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "problem", fromId = Id(dup), toReference = Ref(kept) }));
        await Json(await m.PutAsJsonAsync(url, Problem("Closed", closure: "Duplicate")));
    }

    [Fact]
    public async Task PRB_17_18_RACI_on_update_and_completion_date()
    {
        var m = api.Client("Manager");
        var p = await Json(await m.PostAsJsonAsync("/api/problems", Problem()));
        var a = await Json(await m.PostAsJsonAsync($"/api/problems/{Id(p)}/actions", Action()));
        var url = $"/api/actions/{Id(a)}";
        Assert.Contains("exactly one Approver", await Refused(await m.PutAsJsonAsync(url, Action(approvers: 2))));

        var done = await Json(await m.PutAsJsonAsync(url, Action("Done")));
        var completedAt = done.GetProperty("completedAt").GetString();
        Assert.NotNull(completedAt);
        var renamed = await Json(await m.PutAsJsonAsync(url, Action("Done")));
        Assert.Equal(Micro(completedAt), Micro(renamed.GetProperty("completedAt").GetString()));   // not rewritten (#24)
        var reopened = await Json(await m.PutAsJsonAsync(url, Action("In progress")));
        Assert.True(IsNull(reopened, "completedAt"));
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SAloha.Api.Tests;

/// <summary>ITIL modules (MVP): references, closed values, manager decisions, links, console.</summary>
[Collection("api-pratiques")]
public class ItilModulesTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task<JsonElement> Create(HttpClient client, string path, object dto) =>
        await Json(await client.PostAsJsonAsync(path, dto));

    private static Task<HttpResponseMessage> Put(HttpClient client, string path, int id, object dto) =>
        client.PutAsJsonAsync($"{path}/{id}", dto);

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Str(JsonElement e, string p) => e.GetProperty(p).GetString()!;

    private static object Incident(string title, string? status = null, string? resolution = null,
        string? owner = null, bool major = false, string? reopenReason = null) => new
        {
            title, description = "d", status, impact = "High", urgency = "Medium", category = "Network",
            affectedService = "Mail", isMajor = major, resolution, reopenReason,
            resolutionCode = resolution is null ? null : "Fix applied",
            // An owner: taking on (In progress) requires one (INC-06).
            ownerType = "User", ownerId = owner ?? "hery.rakoto", ownerDisplayName = owner ?? "Hery Rakoto"
        };

    private static object Request(string title, string? status = null, string? owner = null) =>
        new
        {
            title, status, requestedItem = "Accès VPN",
            ownerType = owner is null ? null : "User", ownerId = owner, ownerDisplayName = owner
        };

    // Fixed slot: a slot that moved with each call would be a
    // change to the change, which withdraws its authorisation (F10).
    private static readonly DateTime Slot = DateTime.UtcNow.Date.AddDays(2).AddHours(20);

    private static object Change(string title, string type, string? status = null, string? outcome = null,
        string risk = "Medium", string? owner = null) => new
        {
            title, status, changeType = type, risk, outcome, plannedStart = Slot, plannedEnd = Slot.AddHours(2),
            ownerType = owner is null ? null : "User", ownerId = owner, ownerDisplayName = owner,
            implementationPlan = "Appliquer", backoutPlan = "Restaurer", rejectionReason = "Hors périmètre",
            actualStart = Slot, actualEnd = Slot.AddHours(1)   // CHG-14
        };

    /// <summary>Default user of <c>api.Client("User")</c>.</summary>
    private const string Me = "hery.rakoto";

    /// <summary>CHG-26: a Standard change is created from a model.</summary>
    private static object StandardChange(string title, int model, string? owner = null) => new
    {
        title, changeType = "Standard", risk = "Low", standardModelId = model, plannedStart = Slot, plannedEnd = Slot.AddHours(2),
        ownerType = owner is null ? null : "User", ownerId = owner, ownerDisplayName = owner,
        implementationPlan = "Appliquer", backoutPlan = "Restaurer", actualStart = Slot, actualEnd = Slot.AddHours(1)
    };

    public static TheoryData<string, string, object> Modules => new()
    {
        { "/api/incidents", "INC", Incident("Smoke incident") },
        { "/api/requests", "REQ", Request("Smoke demande") },
        { "/api/changes", "CHG", Change("Smoke changement", "Normal") },
        { "/api/configuration-items", "CI", new { title = "srv-smoke", ciType = "Server", environment = "Production", ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto" } },
        { "/api/services", "SVC", new { title = "Messagerie smoke", criticality = "High" } },
        { "/api/knowledge", "KB", new { title = "Smoke article", articleType = "Solution", content = "c" } },
        { "/api/improvements", "AMI", new { title = "Smoke amélioration", step = 1, priority = "Medium" } },
    };

    [Theory]
    [MemberData(nameof(Modules))]
    public async Task Each_module_creates_reads_and_refuses_an_unknown_status(string path, string code, object dto)
    {
        var client = api.Client("Manager");
        var created = await Create(client, path, dto);
        Assert.Matches(new Regex($"^{code}-{DateTime.UtcNow.Year}-\\d{{4}}$"), Str(created, "reference"));

        var read = await Json(await client.GetAsync($"{path}/{Id(created)}"));
        Assert.Equal(Str(created, "reference"), Str(read, "reference"));

        var invalid = JsonSerializer.SerializeToElement(dto).Clone();
        var withBadStatus = JsonSerializer.Deserialize<Dictionary<string, object?>>(invalid.GetRawText())!;
        withBadStatus["status"] = "Inexistant";
        Assert.Equal(HttpStatusCode.BadRequest, (await Put(client, path, Id(created), withBadStatus)).StatusCode);
    }

    [Fact]
    public async Task Invalid_closed_value_refused_at_creation()
    {
        var res = await api.Client().PostAsJsonAsync("/api/incidents",
            new { title = "x", impact = "Énorme", urgency = "Medium" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Simultaneous_incident_creations_all_succeed()
    {
        var client = api.Client();
        var results = await Task.WhenAll(Enumerable.Range(1, 8)
            .Select(i => client.PostAsJsonAsync("/api/incidents", Incident($"Simultané {i}"))));
        Assert.All(results, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var refs = await Task.WhenAll(results.Select(async r => Str(await Json(r), "reference")));
        Assert.Equal(refs.Length, refs.Distinct().Count());
    }

    [Fact]
    public async Task Incident_resolved_only_with_a_resolution_and_reopened_without_a_date()
    {
        var client = api.Client("User");
        var i = await Create(client, "/api/incidents", Incident("Résolution"));
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Put(client, "/api/incidents", Id(i), Incident("Résolution", "Resolved"))).StatusCode);

        var resolved = await Json(await Put(client, "/api/incidents", Id(i), Incident("Résolution", "Resolved", "Redémarrage")));
        Assert.NotEqual(JsonValueKind.Null, resolved.GetProperty("resolvedAt").ValueKind);

        var reopened = await Json(await Put(client, "/api/incidents", Id(i), Incident("Résolution", "In progress", "Redémarrage", reopenReason: "Symptôme réapparu")));
        Assert.Equal(JsonValueKind.Null, reopened.GetProperty("resolvedAt").ValueKind);
    }

    [Fact]
    public async Task Request_approved_by_a_manager_before_fulfilment()
    {
        var user = api.Client("User");
        var r = await Create(user, "/api/requests", Request("Approbation"));
        Assert.Equal("Submitted", Str(r, "status"));

        Assert.Equal(HttpStatusCode.BadRequest, (await Put(user, "/api/requests", Id(r), Request("Approbation", "In progress"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Put(user, "/api/requests", Id(r), Request("Approbation", "Approved"))).StatusCode);

        var approved = await Json(await Put(api.Client("Manager"), "/api/requests", Id(r), Request("Approbation", "Approved")));
        Assert.NotEqual(JsonValueKind.Null, approved.GetProperty("approvedAt").ValueKind);
        // REQ-13: an approved free request without an owner does not go In progress.
        var refused = await Put(user, "/api/requests", Id(r), Request("Approbation", "In progress"));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("owner", (await refused.Content.ReadAsStringAsync()).ToLowerInvariant());
        Assert.Equal("Approved", Str(await Json(await user.GetAsync($"/api/requests/{Id(r)}")), "status"));
        // Owner designated: it goes In progress (same submission).
        var started = await Json(await Put(user, "/api/requests", Id(r), Request("Approbation", "In progress", Me)));
        Assert.Equal("In progress", Str(started, "status"));
    }

    [Fact]
    public async Task Standard_change_pre_authorised_normal_authorised_then_closed_with_outcome()
    {
        var user = api.Client("User");
        var standard = await Create(user, "/api/changes", StandardChange("Standard", await ChangeTestData.StandardModelIdAsync(api)));
        Assert.Equal("Authorised", Str(standard, "status"));

        var normal = await Create(user, "/api/changes", Change("Normal", "Normal"));
        Assert.Equal("Requested", Str(normal, "status"));
        Assert.Equal(HttpStatusCode.BadRequest, (await Put(user, "/api/changes", Id(normal), Change("Normal", "Normal", "Scheduled"))).StatusCode);
        await ChangeTestData.LinkCiAsync(user, Id(normal));   // CHG-16
        // CHG-07: the requester designates themselves owner before authorisation; afterwards, a manager would do it.
        await Json(await Put(user, "/api/changes", Id(normal), Change("Normal", "Normal", "Assessed", owner: Me)));
        Assert.Equal(HttpStatusCode.Forbidden, (await Put(user, "/api/changes", Id(normal), Change("Normal", "Normal", "Authorised", owner: Me))).StatusCode);

        await Json(await Put(api.Client("Manager", "chef.itil"), "/api/changes", Id(normal), Change("Normal", "Normal", "Authorised", owner: Me)));   // CHG-21: someone other than the requester
        // § 4: implementation and closure fall to the owner of the change, here the requester.
        await Json(await Put(user, "/api/changes", Id(normal), Change("Normal", "Normal", "Scheduled", owner: Me)));
        await Json(await Put(user, "/api/changes", Id(normal), Change("Normal", "Normal", "Implemented", owner: Me)));
        Assert.Equal(HttpStatusCode.BadRequest, (await Put(user, "/api/changes", Id(normal), Change("Normal", "Normal", "Closed", owner: Me))).StatusCode);
        await Json(await Put(user, "/api/changes", Id(normal), Change("Normal", "Normal", "Closed", "Successful", owner: Me)));

        var schedule = await Json(await user.GetAsync("/api/changes/schedule"));
        Assert.Contains(schedule.EnumerateArray(), c => Id(c) == Id(standard));
    }

    [Fact]
    public async Task Catalogue_and_SLA_reserved_for_managers()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User").PostAsJsonAsync("/api/services",
            new { title = "Interdit", criticality = "Low" })).StatusCode);

        var manager = api.Client("Manager");
        var svc = await Create(manager, "/api/services", new { title = "ERP", criticality = "High" });
        var sla = await Create(manager, "/api/agreements", new
        {
            title = "SLA ERP", serviceId = Id(svc), customer = "Finance",
            availabilityTarget = 99.5, resolutionHoursP1 = 4
        });
        Assert.Equal("Draft", Str(sla, "status"));
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.PostAsJsonAsync("/api/agreements",
            new { title = "Orphelin", serviceId = 999999 })).StatusCode);

        var detail = await Json(await manager.GetAsync($"/api/services/{Id(svc)}"));
        Assert.Single(detail.GetProperty("agreements").EnumerateArray());
    }

    [Fact]
    public async Task Relationships_between_CIs()
    {
        var client = api.Client();
        var app = await Create(client, "/api/configuration-items", new { title = "app-paie", ciType = "Application", environment = "Production", status = "Scheduled", ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto" });
        var srv = await Create(client, "/api/configuration-items", new { title = "srv-paie", ciType = "Server", environment = "Production", ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto" });

        await Json(await client.PostAsJsonAsync($"/api/configuration-items/{Id(app)}/relations",
            new { targetReference = Str(srv, "reference"), type = "Depends on" }));
        var detail = await Json(await client.GetAsync($"/api/configuration-items/{Id(srv)}"));
        Assert.Single(detail.GetProperty("incoming").EnumerateArray());
    }

    [Fact]
    public async Task Incident_problem_link_read_on_both_sides_and_removed_on_deletion()
    {
        var admin = api.Client();
        var inc = await Create(admin, "/api/incidents", Incident("Lien"));
        var prb = await Create(admin, "/api/problems", new
        {
            title = "Lien", description = "d", impact = "Medium", urgency = "Medium", category = "c", affectedService = "s"
        });

        await Json(await admin.PostAsJsonAsync("/api/links",
            new { fromType = "incident", fromId = Id(inc), toReference = Str(prb, "reference").ToLower() }));
        var fromProblem = await Json(await admin.GetAsync($"/api/links?type=problem&id={Id(prb)}"));
        Assert.Contains(fromProblem.EnumerateArray(), l => Str(l, "reference") == Str(inc, "reference"));

        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/links",
            new { fromType = "problem", fromId = Id(prb), toReference = Str(inc, "reference") })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/links",
            new { fromType = "incident", fromId = Id(inc), toReference = "XYZ-2026-0001" })).StatusCode);

        await admin.DeleteAsync($"/api/incidents/{Id(inc)}");
        var after = await Json(await admin.GetAsync($"/api/links?type=problem&id={Id(prb)}"));
        Assert.Empty(after.EnumerateArray());
    }

    [Fact]
    public async Task Console_assignments_and_pending_decisions()
    {
        var user = api.Client("User", "Fara.Rasoa");
        var inc = await Create(api.Client(), "/api/incidents", Incident("Pour Fara", owner: "fara.rasoa"));
        // A major incident has a manager as owner (INC-13): Fara, a plain User, is not one.
        var major = await Create(api.Client(), "/api/incidents", Incident("Majeur à coordonner", major: true));
        var mine = await Json(await user.GetAsync("/api/console"));
        Assert.Contains(mine.GetProperty("myAssignments").EnumerateArray(), a => Id(a) == Id(inc) && Str(a, "type") == "incident");

        var req = await Create(user, "/api/requests", Request("À approuver"));
        var manager = await Json(await api.Client("Manager").GetAsync("/api/console"));
        var m = manager.GetProperty("management");
        Assert.Contains(m.GetProperty("decisions").EnumerateArray(), d => Id(d) == Id(req) && Str(d, "type") == "request");
        Assert.Contains(m.GetProperty("majorIncidents").EnumerateArray(), d => Id(d) == Id(major));
    }

    // --- Code review of 2026-10-06 ---

    [Fact]
    public async Task Rejected_change_can_be_neither_scheduled_nor_implemented_nor_closed()
    {
        var user = api.Client("User");
        var c = await Create(user, "/api/changes", Change("Rejected", "Normal"));
        await ChangeTestData.LinkCiAsync(user, Id(c));
        await Json(await Put(user, "/api/changes", Id(c), Change("Rejected", "Normal", "Assessed")));
        await Json(await Put(api.Client("Manager"), "/api/changes", Id(c), Change("Rejected", "Normal", "Rejected")));

        foreach (var to in new[] { "Scheduled", "Implemented", "Closed" })
            Assert.Equal(HttpStatusCode.BadRequest,
                (await Put(user, "/api/changes", Id(c), Change("Rejected", "Normal", to, "Successful"))).StatusCode);
    }

    [Fact]
    public async Task F10_authorised_change_edited_by_a_user_requests_authorisation_again()
    {
        var user = api.Client("User");
        var standard = await Create(user, "/api/changes", StandardChange("Standard détourné", await ChangeTestData.StandardModelIdAsync(api)));
        var edited = await Json(await Put(user, "/api/changes", Id(standard), Change("Standard détourné", "Emergency", "Authorised")));
        Assert.Equal("Assessed", Str(edited, "status"));
        Assert.Equal(JsonValueKind.Null, edited.GetProperty("authorizedAt").ValueKind);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Put(user, "/api/changes", Id(standard), Change("Standard détourné", "Emergency", "Scheduled"))).StatusCode);

        var manager = api.Client("Manager", "chef.itil");   // CHG-21: someone other than the requester
        var normal = await Create(user, "/api/changes", Change("Risque revu", "Normal"));
        await ChangeTestData.LinkCiAsync(user, Id(normal));
        await Json(await Put(user, "/api/changes", Id(normal), Change("Risque revu", "Normal", "Assessed")));
        await Json(await Put(manager, "/api/changes", Id(normal), Change("Risque revu", "Normal", "Authorised")));
        await Json(await Put(user, "/api/changes", Id(normal), Change("Risque revu", "Normal", "Scheduled")));
        var riskier = await Json(await Put(user, "/api/changes", Id(normal), Change("Risque revu", "Normal", "Scheduled", risk: "High")));
        Assert.Equal("Assessed", Str(riskier, "status"));

        // The manager is the change authority: their update counts as authorisation…
        // … except at High risk, which the CAB authorises (CHG-20).
        Assert.Equal(HttpStatusCode.BadRequest, (await Put(manager, "/api/changes", Id(normal), Change("Risque revu", "Normal", "Authorised", risk: "High"))).StatusCode);
        var byManager = await Json(await Put(manager, "/api/changes", Id(normal), Change("Risque revu", "Normal", "Authorised", risk: "Low")));
        Assert.Equal("Authorised", Str(byManager, "status"));

        // Renaming or describing is not a change to the change itself.
        var renamed = await Json(await Put(user, "/api/changes", Id(normal), Change("Risque revu (titre)", "Normal", "Authorised", risk: "Low")));
        Assert.Equal("Authorised", Str(renamed, "status"));
    }

    [Fact]
    public async Task F9_published_article_edited_by_a_user_goes_back_to_draft()
    {
        var user = api.Client("User", "redacteur.f9");   // KB-16: writer distinct from the manager who publishes
        var manager = api.Client("Manager");
        object Dto(string content, string? status) => new { title = "Procédure VPN", articleType = "Procedure", content, status };
        var a = await Create(user, "/api/knowledge", Dto("v1", null));
        await Json(await Put(manager, "/api/knowledge", Id(a), Dto("v1", "Published")));

        var byManager = await Json(await Put(manager, "/api/knowledge", Id(a), Dto("v2", "Published")));
        Assert.Equal("Published", Str(byManager, "status"));

        var byUser = await Json(await Put(user, "/api/knowledge", Id(a), Dto("v3", "Published")));
        Assert.Equal("Draft", Str(byUser, "status"));
        Assert.Equal(JsonValueKind.Null, byUser.GetProperty("publishedAt").ValueKind);
    }

    [Fact]
    public async Task Abandoned_improvement_does_not_restart_without_a_new_validation()
    {
        var user = api.Client("User");
        var manager = api.Client("Manager");
        object Dto(string? status) => new
        {
            title = "Abandon", step = 1, priority = "Medium", status, benefit = "b", baseline = "5 j", target = "2 j", value = 2, effort = 2,
            abandonReason = "Priorité revue"
        };
        var a = await Create(user, "/api/improvements", Dto(null));
        await Json(await Put(manager, "/api/improvements", Id(a), Dto("Validated")));
        await Json(await Put(manager, "/api/improvements", Id(a), Dto("Abandoned")));

        Assert.Equal(HttpStatusCode.BadRequest, (await Put(user, "/api/improvements", Id(a), Dto("In progress"))).StatusCode);
    }

    [Fact]
    public async Task The_conditions_of_a_status_also_hold_when_editing_without_changing_status()
    {
        var user = api.Client("User");
        var i = await Create(user, "/api/incidents", Incident("Invariant"));
        await Json(await Put(user, "/api/incidents", Id(i), Incident("Invariant", "Resolved", "Redémarrage")));
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Put(user, "/api/incidents", Id(i), Incident("Invariant", "Resolved", ""))).StatusCode);

        // CHG-07: a standard change is created authorised; its owner is designated at creation.
        var c = await Create(user, "/api/changes", StandardChange("Invariant", await ChangeTestData.StandardModelIdAsync(api), Me));
        await Json(await Put(user, "/api/changes", Id(c), Change("Invariant", "Standard", "Scheduled", null, risk: "Low", owner: Me)));
        await Json(await Put(user, "/api/changes", Id(c), Change("Invariant", "Standard", "Implemented", null, risk: "Low", owner: Me)));
        await Json(await Put(user, "/api/changes", Id(c), Change("Invariant", "Standard", "Closed", "Successful", risk: "Low", owner: Me)));
        // SOC-15: a closed change is edited only by a manager; the invariant holds for them too.
        Assert.Equal(HttpStatusCode.Forbidden,
            (await Put(user, "/api/changes", Id(c), Change("Invariant", "Standard", "Closed", "Successful", risk: "Low"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Put(api.Client("Manager", "chef.invariant"), "/api/changes", Id(c), Change("Invariant", "Standard", "Closed", null, risk: "Low"))).StatusCode);
    }

    [Theory]
    [InlineData("/api/incidents")]
    [InlineData("/api/problems")]
    public async Task Text_too_long_refused_with_400_and_not_500(string path)
    {
        var res = await api.Client().PostAsJsonAsync(path, new
        {
            title = new string('x', 201), description = "d", impact = "Medium", urgency = "Medium",
            category = "c", affectedService = "s"
        });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task The_list_of_articles_does_not_return_their_content()
    {
        var client = api.Client();
        await Create(client, "/api/knowledge", new { title = "Léger", articleType = "FAQ", content = new string('c', 5000) });
        var list = await Json(await client.GetAsync("/api/knowledge"));
        Assert.All(list.EnumerateArray(), a => Assert.False(a.TryGetProperty("content", out _)));
    }
}

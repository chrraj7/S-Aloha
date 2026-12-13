using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Step 6 of batch 1, rights per perimeter (PER-03 to PER-07).</summary>
[Collection("api")]
public class PerimeterRightsTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;
    private static IEnumerable<string> Refs(JsonElement list) => list.EnumerateArray().Select(Ref);

    /// <summary>Siège and Usine; Lova Manager of Siège and User of Usine; Tiana User of Siège; the GRP-USINE group Manager of Usine.</summary>
    private async Task<(int Siege, int Usine, string Lova, string Tiana, string Group)> Setup(string tag)
    {
        var admin = api.Client();
        var siege = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Siège {tag}" })));
        var usine = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Usine {tag}" })));
        string lova = $"lova.{tag}", tiana = $"tiana.{tag}", group = $"GRP-USINE-{tag}";
        async Task Assign(int p, string type, string id, string role) =>
            await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{p}/assignments",
                new { principalType = type, principalId = id, principalDisplayName = id, role }));
        await Assign(siege, "User", lova, "Manager");
        await Assign(usine, "User", lova, "User");
        await Assign(siege, "User", tiana, "User");
        await Assign(usine, "Group", group, "Manager");
        return (siege, usine, lova, tiana, group);
    }

    private static object Change(string title, int perimeter, string? status = null) => new
    {
        title, changeType = "Normal", risk = "Low", status, perimeterId = perimeter,
        plannedStart = DateTime.UtcNow.AddDays(3), plannedEnd = DateTime.UtcNow.AddDays(3).AddHours(2),
        implementationPlan = "Plan", backoutPlan = "Retour arrière"
    };

    [Fact]
    public async Task PER_13_reference_data_without_a_perimeter_managed_by_a_manager_of_at_least_one_perimeter()
    {
        var (siege, _, lova, _, group) = await Setup("per13");
        var admin = api.Client();
        await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{siege}/assignments",
            new { principalType = "User", principalId = "rado.per13", principalDisplayName = "Rado", role = "User" }));
        // Empty bodies: an authorised write fails at validation (400), never at authorisation.
        var writes = new (string Method, string Url)[]
        {
            ("POST", "/api/change-freezes"), ("POST", "/api/standard-changes"), ("PUT", "/api/standard-changes/0"),
            ("POST", "/api/standard-changes/0/review"), ("POST", "/api/request-catalog"), ("POST", "/api/discovery/end-of-life"),
            ("POST", "/api/categories"), ("DELETE", "/api/categories/0"),
        };
        async Task<HttpStatusCode[]> Try(HttpClient c) => await Task.WhenAll(writes.Select(async w =>
            (await c.SendAsync(new HttpRequestMessage(new HttpMethod(w.Method), w.Url) { Content = JsonContent.Create(new { }) })).StatusCode));

        // Rado: AD Manager group, but only User of Siège (D4) — the AD role is not enough.
        Assert.All(await Try(api.Client("Manager", "rado.per13")), s => Assert.Equal(HttpStatusCode.Forbidden, s));
        Assert.All(await Try(api.Client("User", "anonyme.per13")), s => Assert.Equal(HttpStatusCode.Forbidden, s));
        // Manager of a perimeter, directly or through their group, whatever their AD role; AD Manager without assignment (PER-10); Admin.
        foreach (var c in new[] { api.Client("User", lova), api.Client("User", "membre.per13", group), api.Client("Manager", "chef.per13"), admin })
            Assert.All(await Try(c), s => Assert.NotEqual(HttpStatusCode.Forbidden, s));
    }

    [Fact]
    public async Task PER_06_manager_decisions_limited_to_the_perimeter()
    {
        var (siege, usine, lova, _, group) = await Setup("per06");
        var admin = api.Client();
        var cs = await Json(await admin.PostAsJsonAsync("/api/changes", Change("Change Siège", siege)));
        var cu = await Json(await admin.PostAsJsonAsync("/api/changes", Change("Change Usine", usine)));
        await ChangeTestData.LinkCiAsync(admin, Id(cs));   // CHG-16
        await ChangeTestData.LinkCiAsync(admin, Id(cu));
        await Json(await admin.PutAsJsonAsync($"/api/changes/{Id(cs)}", Change("Change Siège", siege, "Assessed")));
        await Json(await admin.PutAsJsonAsync($"/api/changes/{Id(cu)}", Change("Change Usine", usine, "Assessed")));

        // Lova: Manager of Siège, User of Usine — her AD role (User) does not count (D4).
        var l = api.Client("User", lova);
        Assert.Equal(HttpStatusCode.Forbidden, (await l.PutAsJsonAsync($"/api/changes/{Id(cu)}", Change("Change Usine", usine, "Authorised"))).StatusCode);
        Assert.Equal("Authorised", (await Json(await l.PutAsJsonAsync($"/api/changes/{Id(cs)}", Change("Change Siège", siege, "Authorised"))))
            .GetProperty("status").GetString());

        // An AD Manager without assignment stays on "Organisation": nothing in Usine.
        var chef = api.Client("Manager", "chef.per06");
        Assert.Equal(HttpStatusCode.NotFound, (await chef.GetAsync($"/api/changes/{Id(cu)}")).StatusCode);

        // The GRP-USINE group is Manager of Usine (SOC-10).
        var membre = api.Client("User", "membre.per06", group);
        Assert.Equal("Authorised", (await Json(await membre.PutAsJsonAsync($"/api/changes/{Id(cu)}", Change("Change Usine", usine, "Authorised"))))
            .GetProperty("status").GetString());
    }

    [Fact]
    public async Task PER_04_PER_05_creation_and_visibility_by_perimeter()
    {
        var (siege, usine, lova, tiana, _) = await Setup("per05");
        var t = api.Client("User", tiana);
        var l = api.Client("User", lova);

        // Tiana has only Siège: it is offered automatically; Usine is closed to her.
        var mine = await Json(await t.PostAsJsonAsync("/api/incidents", new { title = "Imprimante Siège", impact = "Low", urgency = "Low" }));
        Assert.Equal(siege, mine.GetProperty("perimeterId").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await t.PostAsJsonAsync("/api/incidents",
            new { title = "Hors périmètre", impact = "Low", urgency = "Low", perimeterId = usine })).StatusCode);
        // Lova has two perimeters: she chooses.
        Assert.Equal(HttpStatusCode.BadRequest, (await l.PostAsJsonAsync("/api/incidents",
            new { title = "Sans périmètre", impact = "Low", urgency = "Low" })).StatusCode);
        var usineInc = await Json(await l.PostAsJsonAsync("/api/incidents",
            new { title = "Presse Usine", impact = "Low", urgency = "Low", perimeterId = usine }));

        // Visibility: Tiana does not see the incident in Usine.
        var list = await Json(await t.GetAsync("/api/incidents"));
        Assert.Contains(Ref(mine), Refs(list));
        Assert.DoesNotContain(Ref(usineInc), Refs(list));
        Assert.Equal(HttpStatusCode.NotFound, (await t.GetAsync($"/api/incidents/{Id(usineInc)}")).StatusCode);

        // Problems: same rule.
        var pu = await Json(await l.PostAsJsonAsync("/api/problems", new
        {
            title = "Problème Usine", description = "d", impact = "Low", urgency = "Low",
            category = "c", affectedService = "s", perimeterId = usine
        }));
        Assert.DoesNotContain(Ref(pu), Refs(await Json(await t.GetAsync("/api/problems"))));
        Assert.Equal(HttpStatusCode.NotFound, (await t.GetAsync($"/api/problems/{Id(pu)}")).StatusCode);
        // Lova is User of Usine: she does not qualify this problem.
        Assert.Equal(HttpStatusCode.Forbidden, (await l.PutAsJsonAsync($"/api/problems/{Id(pu)}", new
        {
            title = "Problème Usine", description = "d", status = "Under analysis", impact = "Low", urgency = "Low",
            category = "c", affectedService = "s"
        })).StatusCode);

        // Shared reference data (D2): services and published articles of Usine read by everyone.
        var admin = api.Client();
        var svc = await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title = "Supervision Usine per05", status = "In design", criticality = "Medium", serviceHours = "24/7", perimeterId = usine
        }));
        Assert.Equal(HttpStatusCode.OK, (await t.GetAsync($"/api/services/{Id(svc)}")).StatusCode);
        var article = await Json(await admin.PostAsJsonAsync("/api/knowledge", new
        {
            title = "Procédure Usine", articleType = "Procedure", content = "Étapes", perimeterId = usine
        }));
        Assert.Equal(HttpStatusCode.NotFound, (await t.GetAsync($"/api/knowledge/{Id(article)}")).StatusCode);
        await Json(await admin.PutAsJsonAsync($"/api/knowledge/{Id(article)}", new
        {
            title = "Procédure Usine", articleType = "Procedure", content = "Étapes", status = "Published"
        }));
        Assert.Contains(Ref(article), Refs(await Json(await t.GetAsync("/api/knowledge"))));
        // Read, but not editable outside one's perimeter.
        Assert.Equal(HttpStatusCode.Forbidden, (await t.PutAsJsonAsync($"/api/knowledge/{Id(article)}", new
        {
            title = "Procédure Usine retouchée", articleType = "Procedure", content = "Étapes"
        })).StatusCode);
    }

    [Fact]
    public async Task PER_07_changing_perimeter_requires_managing_both()
    {
        var (siege, usine, lova, _, _) = await Setup("per07");
        var l = api.Client("User", lova);
        var inc = await Json(await l.PostAsJsonAsync("/api/incidents",
            new { title = "À déplacer", impact = "Low", urgency = "Low", perimeterId = siege }));
        object Move(int p) => new { title = "À déplacer", impact = "Low", urgency = "Low", perimeterId = p };

        // Manager of Siège but User of Usine: refused.
        Assert.Equal(HttpStatusCode.Forbidden, (await l.PutAsJsonAsync($"/api/incidents/{Id(inc)}", Move(usine))).StatusCode);
        // Admin: allowed, and traced in the log.
        var moved = await Json(await api.Client().PutAsJsonAsync($"/api/incidents/{Id(inc)}", Move(usine)));
        Assert.Equal(usine, moved.GetProperty("perimeterId").GetInt32());
        var journal = await Json(await api.Client().GetAsync($"/api/audit?type=incident&id={Id(inc)}"));
        Assert.Contains(journal.EnumerateArray(), e => e.GetProperty("field").GetString() == "perimeterId"
            && e.GetProperty("oldValue").GetString() == siege.ToString() && e.GetProperty("newValue").GetString() == usine.ToString());
    }

    [Fact]
    public async Task PER_07_INC_16_an_attached_child_does_not_change_perimeter_before_being_detached()
    {
        var (siege, usine, _, tiana, _) = await Setup("per07e");
        var t = api.Client("User", tiana);
        var admin = api.Client();
        object Inc(string title, int p) => new
        {
            title, impact = "Low", urgency = "Low", perimeterId = p, ownerType = "User", ownerId = tiana, ownerDisplayName = tiana
        };
        var parent = await Json(await t.PostAsJsonAsync("/api/incidents", Inc("Coupure réseau Siège", siege)));
        var child = await Json(await t.PostAsJsonAsync("/api/incidents", Inc("Poste injoignable", siege)));
        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(child)}/parent", new { parentReference = Ref(parent) }));

        // Attached to a parent in Siège: the move to Usine is refused, nothing changes.
        var refused = await admin.PutAsJsonAsync($"/api/incidents/{Id(child)}", Inc("Poste injoignable", usine));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains(Ref(parent), await refused.Content.ReadAsStringAsync());
        var kept = await Json(await admin.GetAsync($"/api/incidents/{Id(child)}"));
        Assert.Equal((siege, Id(parent)), (kept.GetProperty("perimeterId").GetInt32(), kept.GetProperty("parentId").GetInt32()));

        // An update without a change of perimeter stays allowed.
        await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(child)}", Inc("Poste injoignable (2e étage)", siege)));

        // Detached, it moves.
        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(child)}/parent", new { parentReference = "" }));
        var moved = await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(child)}", Inc("Poste injoignable", usine)));
        Assert.Equal(usine, moved.GetProperty("perimeterId").GetInt32());
    }

    [Fact]
    public async Task PER_07_INC_16_a_parent_does_not_change_perimeter_as_long_as_it_has_attached_children()
    {
        var (siege, usine, _, tiana, _) = await Setup("per07p");
        var t = api.Client("User", tiana);
        var admin = api.Client();
        object Inc(string title, int p) => new
        {
            title, impact = "Low", urgency = "Low", perimeterId = p, ownerType = "User", ownerId = tiana, ownerDisplayName = tiana
        };
        var parent = await Json(await t.PostAsJsonAsync("/api/incidents", Inc("Coupure réseau Siège", siege)));
        var child = await Json(await t.PostAsJsonAsync("/api/incidents", Inc("Poste injoignable", siege)));
        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(child)}/parent", new { parentReference = Ref(parent) }));

        // A child in Siège: the move of the parent to Usine is refused, nothing changes.
        var refused = await admin.PutAsJsonAsync($"/api/incidents/{Id(parent)}", Inc("Coupure réseau Siège", usine));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("child", await refused.Content.ReadAsStringAsync());
        Assert.Equal(siege, (await Json(await admin.GetAsync($"/api/incidents/{Id(parent)}"))).GetProperty("perimeterId").GetInt32());
        var family = await Json(await admin.GetAsync($"/api/incidents/{Id(parent)}/family"));
        Assert.Equal([Ref(child)], Refs(family.GetProperty("children")));

        // An update without a change of perimeter stays allowed.
        await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(parent)}", Inc("Coupure réseau Siège (bâtiment B)", siege)));

        // Child detached, the parent moves.
        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(child)}/parent", new { parentReference = "" }));
        var moved = await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(parent)}", Inc("Coupure réseau Siège", usine)));
        Assert.Equal(usine, moved.GetProperty("perimeterId").GetInt32());
    }

    [Fact]
    public async Task PER_07_INC_16_a_finished_child_follows_the_moved_parent_an_open_child_holds_it_back()
    {
        var (siege, usine, _, tiana, group) = await Setup("per07f");
        var t = api.Client("User", tiana);
        var admin = api.Client();
        var usineReader = api.Client("User", "membre.per07f", group);
        object Inc(string title, int p, string? status = null, bool security = false) => new
        {
            title, impact = "Low", urgency = "Low", perimeterId = p, status, isSecurity = security,
            ownerType = "User", ownerId = tiana, ownerDisplayName = tiana,
            resolution = status == "Resolved" ? "Poste rebranché" : null, resolutionCode = status == "Resolved" ? "Fix applied" : null
        };
        var parent = await Json(await t.PostAsJsonAsync("/api/incidents", Inc("Coupure réseau Siège", siege)));
        var done = await Json(await t.PostAsJsonAsync("/api/incidents", Inc("Poste injoignable", siege, security: true)));
        var open = await Json(await t.PostAsJsonAsync("/api/incidents", Inc("Imprimante injoignable", siege)));
        foreach (var child in new[] { done, open })
            await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(child)}/parent", new { parentReference = Ref(parent) }));
        // The finished child carries a notification and in-app notifications: they have a copy of the perimeter.
        await Json(await admin.PostAsJsonAsync($"/api/incidents/{Id(done)}/qualification",
            new { nis2Important = true, personalDataBreach = false, personalDataBreachReason = "Aucune donnée" }));
        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(done)}", Inc("Poste injoignable", siege, "In progress", true)));
        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(done)}", Inc("Poste injoignable", siege, "Resolved", true)));
        // Resolved, it can no longer be detached: that is the deadlock the rule lifts.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await t.PutAsJsonAsync($"/api/incidents/{Id(done)}/parent", new { parentReference = "" })).StatusCode);

        // The open child holds the parent back, only it is counted; nothing changes.
        var refused = await admin.PutAsJsonAsync($"/api/incidents/{Id(parent)}", Inc("Coupure réseau Siège", usine));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("1 open child incident(s)", await refused.Content.ReadAsStringAsync());
        Assert.Equal(siege, (await Json(await admin.GetAsync($"/api/incidents/{Id(done)}"))).GetProperty("perimeterId").GetInt32());

        // With the open child detached, the parent moves and takes the finished child along, still attached.
        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(open)}/parent", new { parentReference = "" }));
        var moved = await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(parent)}", Inc("Coupure réseau Siège", usine)));
        Assert.Equal(usine, moved.GetProperty("perimeterId").GetInt32());
        var followed = await Json(await usineReader.GetAsync($"/api/incidents/{Id(done)}"));
        Assert.Equal((usine, Id(parent), "Resolved"),
            (followed.GetProperty("perimeterId").GetInt32(), followed.GetProperty("parentId").GetInt32(), followed.GetProperty("status").GetString()));
        Assert.Equal(HttpStatusCode.NotFound, (await t.GetAsync($"/api/incidents/{Id(done)}")).StatusCode);
        Assert.Equal([Ref(done)], Refs((await Json(await usineReader.GetAsync($"/api/incidents/{Id(parent)}/family"))).GetProperty("children")));
        // The detached child stays in Siège.
        Assert.Equal(siege, (await Json(await t.GetAsync($"/api/incidents/{Id(open)}"))).GetProperty("perimeterId").GetInt32());

        // The child's history shows the move; its notification and in-app notifications have followed it.
        var journal = await Json(await usineReader.GetAsync($"/api/audit?type=incident&id={Id(done)}"));
        Assert.Contains(journal.EnumerateArray(), e => e.GetProperty("field").GetString() == "perimeterId");
        var declaration = Assert.Single((await Json(await usineReader.GetAsync($"/api/regulatory-notifications?incident={Id(done)}"))).EnumerateArray());
        Assert.Equal(usine, declaration.GetProperty("perimeterId").GetInt32());
        await using var db = api.Database();
        var copies = await db.Notifications.Where(n => (n.TargetType == "incident" && n.TargetId == Id(done))
            || (n.TargetType == "notification" && n.TargetId == Id(declaration))).Select(n => n.PerimeterId).ToListAsync();
        Assert.NotEmpty(copies);
        Assert.All(copies, p => Assert.Equal(usine, p));
    }

    [Fact]
    public async Task PER_07_INC_16_a_finished_child_from_a_third_perimeter_holds_the_parent_back()
    {
        var (siege, usine, _, tiana, _) = await Setup("per07g");
        var t = api.Client("User", tiana);
        var admin = api.Client();
        var depot = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = "Dépôt per07g" })));
        object Inc(string title, int p, string? status = null) => new
        {
            title, impact = "Low", urgency = "Low", perimeterId = p, status,
            ownerType = "User", ownerId = tiana, ownerDisplayName = tiana,
            resolution = status == "Resolved" ? "Poste rebranché" : null, resolutionCode = status == "Resolved" ? "Fix applied" : null
        };
        var parent = await Json(await t.PostAsJsonAsync("/api/incidents", Inc("Coupure réseau Siège", siege)));
        var child = await Json(await t.PostAsJsonAsync("/api/incidents", Inc("Poste injoignable", siege)));
        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(child)}/parent", new { parentReference = Ref(parent) }));
        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(child)}", Inc("Poste injoignable", siege, "In progress")));
        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(child)}", Inc("Poste injoignable", siege, "Resolved")));
        // Link inherited from before PER-07: the finished child is in Dépôt, where the one who moves does not necessarily have rights.
        await using (var db = api.Database())
            await db.Incidents.Where(x => x.Id == Id(child)).ExecuteUpdateAsync(u => u.SetProperty(x => x.PerimeterId, depot));

        // Maintainer's decision of 2026-11-18: it holds the parent back (400), as before decision A;
        // nothing moves, neither the parent nor the child.
        var refused = await admin.PutAsJsonAsync($"/api/incidents/{Id(parent)}", Inc("Coupure réseau Siège", usine));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("attached before rule PER-07", await refused.Content.ReadAsStringAsync());
        var kept = await Json(await admin.GetAsync($"/api/incidents/{Id(child)}"));
        Assert.Equal((depot, Id(parent)), (kept.GetProperty("perimeterId").GetInt32(), kept.GetProperty("parentId").GetInt32()));
        Assert.Equal(siege, (await Json(await admin.GetAsync($"/api/incidents/{Id(parent)}"))).GetProperty("perimeterId").GetInt32());
        // Control: towards Dépôt, the child would not stay in another perimeter; the parent moves there.
        await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(parent)}", Inc("Coupure réseau Siège", depot)));
        Assert.Equal(depot, (await Json(await admin.GetAsync($"/api/incidents/{Id(parent)}"))).GetProperty("perimeterId").GetInt32());
    }

    [Fact]
    public async Task PER_07_DRG_01_the_regulatory_notifications_follow_the_moved_incident_and_do_not_go_alone()
    {
        var (siege, usine, _, tiana, group) = await Setup("per07d");
        var admin = api.Client();
        var siegeReader = api.Client("User", tiana);
        var usineReader = api.Client("User", "membre.per07d", group);
        object Inc(int p) => new
        {
            title = "Fuite confidentielle", impact = "High", urgency = "High", isSecurity = true, perimeterId = p,
            ownerType = "User", ownerId = tiana, ownerDisplayName = tiana
        };
        async Task<List<JsonElement>> Declarations(HttpClient c, int incident) =>
            (await Json(await c.GetAsync($"/api/regulatory-notifications?incident={incident}"))).EnumerateArray().ToList();
        var incident = Id(await Json(await admin.PostAsJsonAsync("/api/incidents", Inc(siege))));
        await Json(await admin.PostAsJsonAsync($"/api/incidents/{incident}/qualification",
            new { nis2Important = true, personalDataBreach = false, personalDataBreachReason = "Aucune donnée" }));
        Assert.Single(await Declarations(siegeReader, incident));   // control before the move
        var declaration = (await Declarations(admin, incident)).Single();

        // On its own, the notification does not leave the perimeter of its incident.
        var dto = JsonSerializer.Deserialize<Dictionary<string, object?>>(declaration.GetRawText())!;
        dto["perimeterId"] = usine;
        var alone = await admin.PutAsJsonAsync($"/api/regulatory-notifications/{Id(declaration)}", dto);
        Assert.Equal(HttpStatusCode.BadRequest, alone.StatusCode);
        Assert.Equal(siege, (await Declarations(admin, incident)).Single().GetProperty("perimeterId").GetInt32());

        // The moved incident takes its notification along: the old perimeter no longer reads it, the new one sees it.
        await Json(await admin.PutAsJsonAsync($"/api/incidents/{incident}", Inc(usine)));
        Assert.Empty(await Declarations(siegeReader, incident));
        Assert.Equal(HttpStatusCode.NotFound, (await siegeReader.GetAsync($"/api/regulatory-notifications/{Id(declaration)}")).StatusCode);
        var moved = Assert.Single(await Declarations(usineReader, incident));
        Assert.Equal(usine, moved.GetProperty("perimeterId").GetInt32());
    }

    [Fact]
    public async Task PER_07_INC_16_the_resolution_of_the_parent_does_not_touch_a_child_from_another_perimeter()
    {
        var (siege, usine, _, tiana, _) = await Setup("per07c");
        var t = api.Client("User", tiana);
        object Inc(string title, int p, string? status = null) => new
        {
            title, impact = "Low", urgency = "Low", perimeterId = p, status,
            ownerType = "User", ownerId = tiana, ownerDisplayName = tiana,
            resolution = status == "Resolved" ? "Commutateur remplacé" : null, resolutionCode = status == "Resolved" ? "Fix applied" : null
        };
        var parent = await Json(await t.PostAsJsonAsync("/api/incidents", Inc("Coupure réseau Siège", siege)));
        var child = await Json(await t.PostAsJsonAsync("/api/incidents", Inc("Poste injoignable", siege)));
        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(child)}/parent", new { parentReference = Ref(parent) }));

        // Link inherited from before PER-07 (an attached child no longer changes perimeter): the child is in Usine.
        await using (var db = api.Database())
            await db.Incidents.Where(x => x.Id == Id(child)).ExecuteUpdateAsync(u => u.SetProperty(x => x.PerimeterId, usine));
        Assert.Equal(HttpStatusCode.NotFound, (await t.GetAsync($"/api/incidents/{Id(child)}")).StatusCode);

        await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(parent)}", Inc("Coupure réseau Siège", siege, "In progress")));
        var resolved = await Json(await t.PutAsJsonAsync($"/api/incidents/{Id(parent)}", Inc("Coupure réseau Siège", siege, "Resolved")));
        Assert.Equal("Resolved", resolved.GetProperty("status").GetString());

        // The cascade (INC-16) does not cross the perimeter: the child in Usine stays open, untouched.
        var c = await Json(await api.Client().GetAsync($"/api/incidents/{Id(child)}"));
        Assert.Equal("New", c.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, c.GetProperty("resolution").ValueKind);
    }

    [Fact]
    public async Task PER_05_history_subject_to_the_visibility_of_the_record()
    {
        var (siege, usine, lova, tiana, _) = await Setup("per05h");
        var t = api.Client("User", tiana);
        var l = api.Client("User", lova);
        var inc = await Json(await l.PostAsJsonAsync("/api/incidents",
            new { title = "Presse Usine", impact = "Low", urgency = "Low", perimeterId = usine }));
        Assert.Equal(HttpStatusCode.NotFound, (await t.GetAsync($"/api/incidents/{Id(inc)}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await t.GetAsync($"/api/audit?type=incident&id={Id(inc)}")).StatusCode);
        Assert.NotEmpty((await Json(await l.GetAsync($"/api/audit?type=incident&id={Id(inc)}"))).EnumerateArray());

        // Shared reference data (D2): the history follows the record, readable by everyone.
        var svc = await Json(await api.Client().PostAsJsonAsync("/api/services", new
        {
            title = "Supervision Usine per05h", status = "In design", criticality = "Medium", serviceHours = "24/7", perimeterId = usine
        }));
        Assert.Equal(HttpStatusCode.OK, (await t.GetAsync($"/api/audit?type=service&id={Id(svc)}")).StatusCode);

        // Types other than records (perimeters, settings): Admin only.
        Assert.Equal(HttpStatusCode.NotFound, (await t.GetAsync($"/api/audit?type=perimeter&id={siege}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client("Manager", "chef.per05h").GetAsync($"/api/audit?type=perimeter&id={siege}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await api.Client().GetAsync($"/api/audit?type=perimeter&id={siege}")).StatusCode);
    }

    [Fact]
    public async Task PER_10_an_account_without_assignment_keeps_Organisation()
    {
        await Setup("per10");   // assignments exist for other accounts
        var u = api.Client("User", "sans.affectation.per10");
        var inc = await Json(await u.PostAsJsonAsync("/api/incidents", new { title = "PER-10", impact = "Low", urgency = "Low" }));
        Assert.Equal(1, inc.GetProperty("perimeterId").GetInt32());
    }
}

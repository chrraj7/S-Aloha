using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>Step 6 of batch 1, cross-cutting views per perimeter: links (PER-08), console, reporting, search (PER-09).</summary>
[Collection("api")]
public class PerimeterViewsTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    /// <summary>Siège and Usine; Tiana User of Siège; Lova Manager of Siège and User of Usine.</summary>
    private async Task<(int Siege, int Usine, HttpClient Tiana, HttpClient Lova)> Setup(string tag)
    {
        var admin = api.Client();
        var siege = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Siège {tag}" })));
        var usine = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Usine {tag}" })));
        async Task Assign(int p, string id, string role) =>
            await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{p}/assignments",
                new { principalType = "User", principalId = id, principalDisplayName = id, role }));
        await Assign(siege, $"tiana.{tag}", "User");
        await Assign(siege, $"lova.{tag}", "Manager");
        await Assign(usine, $"lova.{tag}", "User");
        return (siege, usine, api.Client("User", $"tiana.{tag}"), api.Client("User", $"lova.{tag}"));
    }

    private static object Incident(string title, int perimeter, bool major = false, string? owner = null, string? status = null) => new
    {
        title, description = "Panne", impact = "Medium", urgency = "Medium", perimeterId = perimeter, isMajor = major, status,
        resolution = status is null ? null : "Remplacement de la carte", resolutionCode = status is null ? null : "Fix applied",
        ownerType = owner is null ? null : "User", ownerId = owner, ownerDisplayName = owner
    };

    [Fact]
    public async Task PER_08_a_link_does_not_give_access_to_the_other_perimeter()
    {
        var (siege, usine, tiana, _) = await Setup("per08");
        var admin = api.Client();
        var mine = await Json(await tiana.PostAsJsonAsync("/api/incidents", Incident("Incident Siège", siege)));
        var other = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Incident Usine", usine)));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(mine), toReference = Ref(other) }));

        // The link can be seen, not the record in Usine.
        var links = await Json(await tiana.GetAsync($"/api/links?type=incident&id={Id(mine)}"));
        var hidden = links.EnumerateArray().Single();
        Assert.True(hidden.GetProperty("hidden").GetBoolean());
        Assert.Equal(0, Id(hidden));
        Assert.Equal("", Ref(hidden));
        // Tiana does not remove it, does not read the links of Usine, does not link towards Usine.
        Assert.Equal(HttpStatusCode.NotFound, (await tiana.DeleteAsync($"/api/links/{hidden.GetProperty("linkId").GetInt32()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await tiana.GetAsync($"/api/links?type=incident&id={Id(other)}")).StatusCode);
        var second = await Json(await tiana.PostAsJsonAsync("/api/incidents", Incident("Autre incident Siège", siege)));
        Assert.Equal(HttpStatusCode.BadRequest, (await tiana.PostAsJsonAsync("/api/links",
            new { fromType = "incident", fromId = Id(second), toReference = Ref(other) })).StatusCode);
        // Between two visible records, the link stays allowed.
        await Json(await tiana.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(second), toReference = Ref(mine) }));
    }

    [Fact]
    public async Task PER_08_the_summary_of_an_assessment_hides_the_action_from_another_perimeter()
    {
        var (siege, _, tiana, lova) = await Setup("per08n");
        var admin = api.Client();
        var atelier = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = "Atelier per08n" })));
        var id = Id(await Json(await admin.PostAsJsonAsync("/api/assessments", new
        {
            title = "PER-08 synthèse", description = "Périmètre", entityCategory = "Important entity", perimeterId = siege,
            ownerType = "User", ownerId = "lova.per08n", ownerDisplayName = "Lova"
        })));
        var requirements = (await Json(await admin.GetAsync($"/api/assessments/{id}/questionnaire"))).GetProperty("objectives").EnumerateArray()
            .SelectMany(o => o.GetProperty("themes").EnumerateArray())
            .SelectMany(t => t.GetProperty("requirements").EnumerateArray()).Take(2).ToList();
        foreach (var r in requirements)
            await Json(await admin.PutAsJsonAsync($"/api/assessments/{id}/responses/{Id(r)}", new { score = 1, notApplicable = false, justification = "" }));
        var codes = requirements.Select(r => r.GetProperty("code").GetString()!).ToList();
        // Lova, manager of Siège, handles both gaps; the first action then moves to Atelier (PER-07).
        var moved = await Json(await lova.PostAsJsonAsync($"/api/assessments/{id}/improvements", new { code = codes[0] }));
        var kept = await Json(await lova.PostAsJsonAsync($"/api/assessments/{id}/improvements", new { code = codes[1] }));

        async Task<JsonElement> Action(string code) =>
            (await Json(await tiana.GetAsync($"/api/assessments/{id}/score"))).GetProperty("gaps").EnumerateArray()
                .Single(g => g.GetProperty("code").GetString() == code).GetProperty("action");
        async Task<JsonElement> Row(string code) =>
            (await Json(await tiana.GetAsync($"/api/assessments/{id}/export"))).GetProperty("rows").EnumerateArray()
                .Single(r => r.GetProperty("code").GetString() == code);
        // Control: within the reader's perimeter, the action can be read.
        Assert.Equal(Ref(moved), Ref(await Action(codes[0])));
        Assert.Equal(Ref(moved), (await Row(codes[0])).GetProperty("action").GetString());

        var full = await Json(await admin.GetAsync($"/api/improvements/{Id(moved)}"));
        await Json(await admin.PutAsJsonAsync($"/api/improvements/{Id(moved)}", new
        {
            title = full.GetProperty("title").GetString(), description = full.GetProperty("description").GetString(),
            status = full.GetProperty("status").GetString(), step = full.GetProperty("step").GetInt32(),
            priority = full.GetProperty("priority").GetString(), baseline = full.GetProperty("baseline").GetString(),
            target = full.GetProperty("target").GetString(), perimeterId = atelier
        }));
        Assert.Equal(HttpStatusCode.NotFound, (await tiana.GetAsync($"/api/improvements/{Id(moved)}")).StatusCode);

        // The gap stays "handled", without saying anything about the action; the one in Siège can still be read.
        var hidden = await Action(codes[0]);
        Assert.True(hidden.GetProperty("hidden").GetBoolean());
        Assert.Equal(0, Id(hidden));
        Assert.Equal("", Ref(hidden));
        Assert.Equal("", hidden.GetProperty("status").GetString());
        Assert.Equal(Ref(kept), Ref(await Action(codes[1])));
        Assert.False((await Action(codes[1])).GetProperty("hidden").GetBoolean());
        var row = await Row(codes[0]);
        Assert.Equal("Action in another perimeter", row.GetProperty("action").GetString());
        Assert.Equal("", row.GetProperty("actionStatus").GetString());
        Assert.DoesNotContain(Ref(moved), (await tiana.GetStringAsync($"/api/assessments/{id}/score")) + await tiana.GetStringAsync($"/api/assessments/{id}/export"));

        // A single action per requirement (NIS-15): the refusal does not describe the one Lova no longer sees.
        var again = await lova.PostAsJsonAsync($"/api/assessments/{id}/improvements", new { code = codes[0] });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        var refusal = await again.Content.ReadAsStringAsync();
        Assert.DoesNotContain(Ref(moved), refusal);
        Assert.DoesNotContain("\"id\"", refusal);
        // Control: the one she sees is cited, as before.
        var visible = await lova.PostAsJsonAsync($"/api/assessments/{id}/improvements", new { code = codes[1] });
        Assert.Equal(HttpStatusCode.Conflict, visible.StatusCode);
        Assert.Contains(Ref(kept), await visible.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PER_08_NIS_08_evidence_from_another_perimeter_is_hidden_in_the_questionnaire_and_the_export()
    {
        var (siege, usine, tiana, lova) = await Setup("per08p");
        var admin = api.Client();
        object Ci(string title, int perimeter) => new
        {
            title, ciType = "Server", environment = "Production", status = "In service", perimeterId = perimeter,
            ownerType = "User", ownerId = "owner.per08p", ownerDisplayName = "Owner"
        };
        var id = Id(await Json(await admin.PostAsJsonAsync("/api/assessments", new
        {
            title = "PER-08 preuves", description = "Périmètre", entityCategory = "Important entity", perimeterId = siege,
            ownerType = "User", ownerId = "lova.per08p", ownerDisplayName = "Lova"
        })));
        var requirement = (await Json(await admin.GetAsync($"/api/assessments/{id}/questionnaire"))).GetProperty("objectives").EnumerateArray()
            .SelectMany(o => o.GetProperty("themes").EnumerateArray())
            .SelectMany(t => t.GetProperty("requirements").EnumerateArray()).First();
        var rid = Id(requirement);
        var code = requirement.GetProperty("code").GetString()!;
        var usineCi = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci("srv-usine-SECRET-per08p", usine)));
        var siegeCi = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci("srv-siege-per08p", siege)));
        var movedCi = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci("srv-deplace-SECRET-per08p", siege)));
        // Lova sees both perimeters: she designates the CI in Usine; Tiana, those in Siège.
        var fromUsine = await Json(await lova.PostAsJsonAsync($"/api/assessments/{id}/responses/{rid}/evidence", new { reference = Ref(usineCi) }));
        await Json(await tiana.PostAsJsonAsync($"/api/assessments/{id}/responses/{rid}/evidence", new { reference = Ref(siegeCi) }));
        var fromMoved = await Json(await tiana.PostAsJsonAsync($"/api/assessments/{id}/responses/{rid}/evidence", new { reference = Ref(movedCi) }));
        // The third CI then moves to Usine (PER-07).
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(movedCi)}", Ci("srv-deplace-SECRET-per08p", usine)));
        Assert.Equal(HttpStatusCode.NotFound, (await tiana.GetAsync($"/api/configuration-items/{Id(usineCi)}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await tiana.GetAsync($"/api/configuration-items/{Id(movedCi)}")).StatusCode);

        async Task<List<JsonElement>> Evidence(HttpClient c) =>
            (await Json(await c.GetAsync($"/api/assessments/{id}/questionnaire"))).GetProperty("objectives").EnumerateArray()
                .SelectMany(o => o.GetProperty("themes").EnumerateArray())
                .SelectMany(t => t.GetProperty("requirements").EnumerateArray())
                .Single(r => Id(r) == rid).GetProperty("evidence").EnumerateArray().ToList();
        // Neither the reference nor the title of a target Tiana cannot see is served to her.
        var read = await tiana.GetStringAsync($"/api/assessments/{id}/questionnaire") + await tiana.GetStringAsync($"/api/assessments/{id}/export");
        foreach (var secret in new[] { Ref(usineCi), Ref(movedCi), "SECRET" }) Assert.DoesNotContain(secret, read);
        // The three pieces of evidence count for Tiana; only the one in Siège is described.
        var seen = await Evidence(tiana);
        Assert.Equal(3, seen.Count);
        Assert.Equal(Ref(siegeCi), Ref(seen.Single(x => !x.GetProperty("hidden").GetBoolean())));
        foreach (var x in seen.Where(x => x.GetProperty("hidden").GetBoolean()))
        {
            Assert.Equal((0, "", ""), (x.GetProperty("targetId").GetInt32(), Ref(x), x.GetProperty("targetType").GetString()));
            Assert.Equal("Record in another perimeter", x.GetProperty("title").GetString());
        }
        var row = (await Json(await tiana.GetAsync($"/api/assessments/{id}/export"))).GetProperty("rows").EnumerateArray()
            .Single(r => r.GetProperty("code").GetString() == code);
        Assert.Contains(Ref(siegeCi), row.GetProperty("evidence").GetString());
        // Hidden evidence cannot be removed (PER-08); Lova, who sees Usine, reads and removes hers.
        Assert.Equal(HttpStatusCode.NotFound, (await tiana.DeleteAsync($"/api/assessments/{id}/evidence/{Id(fromMoved)}")).StatusCode);
        Assert.Equal(3, (await Evidence(admin)).Count(x => !x.GetProperty("hidden").GetBoolean()));
        Assert.Contains(await Evidence(lova), x => Ref(x) == Ref(usineCi));
        Assert.Equal(HttpStatusCode.NoContent, (await lova.DeleteAsync($"/api/assessments/{id}/evidence/{Id(fromUsine)}")).StatusCode);
        Assert.Equal(2, (await Evidence(tiana)).Count);
    }

    [Fact]
    public async Task PER_08_the_degraded_service_hides_the_CI_from_another_perimeter()
    {
        var (siege, usine, tiana, _) = await Setup("per08d");
        var admin = api.Client();
        object Ci(string title, int perimeter) => new
        {
            title, ciType = "Server", environment = "Production", status = "Out of service", perimeterId = perimeter,
            ownerType = "User", ownerId = "owner.per08d", ownerDisplayName = "Owner"
        };
        var service = await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title = "Paie PER-08", status = "In service", criticality = "High", serviceHours = "24/7", perimeterId = siege,
            ownerType = "User", ownerId = "svcowner.per08d", ownerDisplayName = "Responsable"
        }));
        var mine = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci("srv-siege-per08d", siege)));
        var other = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci("srv-usine-per08d", siege)));
        foreach (var ci in new[] { mine, other })
            await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(ci), toReference = Ref(service) }));

        async Task<List<JsonElement>> Cis() =>
            (await Json(await tiana.GetAsync($"/api/services/{Id(service)}/degradation"))).GetProperty("cis").EnumerateArray().ToList();
        // Control: both CIs are in Siège, Tiana reads both.
        Assert.Equal(new[] { Ref(mine), Ref(other) }.Order(), (await Cis()).Select(Ref).Order());

        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(other)}", Ci("srv-usine-per08d", usine)));
        Assert.Equal(HttpStatusCode.NotFound, (await tiana.GetAsync($"/api/configuration-items/{Id(other)}")).StatusCode);

        // The service stays degraded by two CIs; the one in Usine is not described.
        var degradation = await Json(await tiana.GetAsync($"/api/services/{Id(service)}/degradation"));
        Assert.True(degradation.GetProperty("degraded").GetBoolean());
        var cis = await Cis();
        Assert.Equal(2, cis.Count);
        Assert.Equal(Ref(mine), Ref(cis.Single(c => !c.GetProperty("hidden").GetBoolean())));
        var hidden = cis.Single(c => c.GetProperty("hidden").GetBoolean());
        Assert.Equal(0, Id(hidden));
        Assert.Equal("", Ref(hidden));
        Assert.Equal("CI in another perimeter", hidden.GetProperty("title").GetString());
        Assert.DoesNotContain("srv-usine-per08d", await tiana.GetStringAsync($"/api/services/{Id(service)}/degradation"));
        // The Admin, however, reads both.
        Assert.Equal(2, (await Json(await admin.GetAsync($"/api/services/{Id(service)}/degradation"))).GetProperty("cis").EnumerateArray()
            .Count(c => !c.GetProperty("hidden").GetBoolean()));
    }

    [Fact]
    public async Task PER_09_console_limited_to_the_perimeters_steering_to_the_managed_perimeters()
    {
        var (siege, usine, tiana, lova) = await Setup("per09c");
        var admin = api.Client();
        var majorSiege = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Majeur Siège", siege, major: true)));
        var majorUsine = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Majeur Usine", usine, major: true)));
        // Assigned to Tiana, but in a perimeter that is not hers.
        var outside = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Hors périmètre", usine, owner: "tiana.per09c")));

        var c = await Json(await tiana.GetAsync("/api/console"));
        Assert.DoesNotContain(c.GetProperty("myAssignments").EnumerateArray(), x => Ref(x) == Ref(outside));
        Assert.Equal(JsonValueKind.Null, c.GetProperty("management").ValueKind);   // User everywhere: no steering

        // Lova is Manager of Siège (steering) and User of Usine (no steering).
        var l = await Json(await lova.GetAsync("/api/console"));
        var majors = l.GetProperty("management").GetProperty("majorIncidents").EnumerateArray().Select(Ref).ToList();
        Assert.Contains(Ref(majorSiege), majors);
        Assert.DoesNotContain(Ref(majorUsine), majors);

        // The Admin sees everything, and filters by perimeter.
        var all = (await Json(await admin.GetAsync("/api/console"))).GetProperty("management").GetProperty("majorIncidents").EnumerateArray().Select(Ref).ToList();
        Assert.Contains(Ref(majorUsine), all);
        var onlySiege = (await Json(await admin.GetAsync($"/api/console?perimeter={siege}"))).GetProperty("management")
            .GetProperty("majorIncidents").EnumerateArray().Select(Ref).ToList();
        Assert.Contains(Ref(majorSiege), onlySiege);
        Assert.DoesNotContain(Ref(majorUsine), onlySiege);
    }

    [Fact]
    public async Task PER_09_reporting_limited_to_the_perimeters()
    {
        var (siege, usine, tiana, _) = await Setup("per09r");
        var admin = api.Client();
        await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Reporting Siège", siege, major: true)));
        await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Reporting Usine", usine, major: true)));

        int Majors(JsonElement overview) => overview.GetProperty("kpis").GetProperty("majorIncidentsOpen").GetInt32();
        Assert.Equal(1, Majors(await Json(await tiana.GetAsync("/api/reports/dashboard/overview"))));
        Assert.Equal(1, Majors(await Json(await admin.GetAsync($"/api/reports/dashboard/overview?perimeter={usine}"))));
        // A perimeter that is not one's own gives nothing.
        Assert.Equal(0, Majors(await Json(await tiana.GetAsync($"/api/reports/dashboard/overview?perimeter={usine}"))));
        var summary = await Json(await tiana.GetAsync("/api/reports/summary"));
        Assert.Equal(1, summary.GetProperty("majorIncidentsOpen").GetInt32());
    }

    [Fact]
    public async Task PER_09_search_limited_to_the_perimeters()
    {
        var (_, usine, tiana, lova) = await Setup("per09s");
        var admin = api.Client();
        var inc = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Rotative zx81 bloquée", usine)));
        await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(inc)}", Incident("Rotative zx81 bloquée", usine, status: "Resolved")));

        async Task<bool> Finds(HttpClient c) => (await Json(await c.GetAsync("/api/search?q=rotative%20zx81")))
            .EnumerateArray().Any(h => h.GetProperty("reference").GetString() == Ref(inc));
        // Indexing is asynchronous: we wait until the Admin finds it.
        for (var i = 0; i < 50 && !await Finds(admin); i++) await Task.Delay(200);
        Assert.True(await Finds(admin));
        Assert.True(await Finds(lova));     // User of Usine
        Assert.False(await Finds(tiana));   // Siège only
        Assert.Equal(HttpStatusCode.NotFound, (await tiana.GetAsync($"/api/search/similar?type=incident&id={Id(inc)}")).StatusCode);
    }
    [Fact]
    public async Task RAG_13_the_perimeter_filter_comes_before_the_ranking()
    {
        var (siege, usine, _, _) = await Setup("rag13");
        var admin = api.Client();
        await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{usine}/assignments",
            new { principalType = "User", principalId = "fara.rag13", principalDisplayName = "Fara", role = "User" }));
        var fara = api.Client("User", "fara.rag13");   // Usine only
        async Task<JsonElement> Resolved(string title, int p)
        {
            var e = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident(title, p)));
            return await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(e)}", Incident(title, p, status: "Resolved")));
        }
        // Siège takes the top of the ranking; the incident in Usine comes after.
        var siegeHits = new List<JsonElement>();
        for (var i = 0; i < 4; i++) siegeHits.Add(await Resolved($"Rotative kq77 kq77 kq77 bloquée {i}", siege));
        var usineHit = await Resolved("Rotative kq77", usine);

        async Task<List<string>> Refs(HttpClient c, int limit) => (await Json(await c.GetAsync($"/api/search?q=kq77&limit={limit}")))
            .EnumerateArray().Select(h => h.GetProperty("reference").GetString()!).ToList();
        // Indexing is asynchronous, and an index rebuild requested by another test
        // can empty it then fill it during this one: each read waits for its result.
        async Task<List<string>> Until(HttpClient c, int limit, Func<List<string>, bool> ok)
        {
            var refs = await Refs(c, limit);
            for (var i = 0; i < 50 && !ok(refs); i++) { await Task.Delay(200); refs = await Refs(c, limit); }
            return refs;
        }
        Assert.Equal(5, (await Until(admin, 50, r => r.Count == 5)).Count);
        Assert.DoesNotContain(Ref(usineHit), await Until(admin, 3, r => r.Count == 3));   // control: outside the first three

        // A single result requested: the one in Usine, further than three times the limit.
        Assert.Equal([Ref(usineHit)], await Until(fara, 1, r => r.Count == 1));

        // PER-07: a moved record is found from the new perimeter as soon as it is moved.
        var moved = siegeHits[0];
        await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(moved)}", Incident(moved.GetProperty("title").GetString()!, usine, status: "Resolved")));
        var after = await Until(fara, 10, r => r.Count == 2);
        Assert.Contains(Ref(moved), after);
        Assert.Equal(2, after.Count);
    }
}

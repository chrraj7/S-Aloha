using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Features;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.IncidentManagement;

namespace SAloha.Api.Tests;

/// <summary>
/// Assisted drafting, step 1 (API): requests (RED-02 to RED-04), reading of the sources with the requester's rights
/// (RED-03, RED-05), drafts delivered, reviewed and decided by their requester alone (RED-09), author and origin (RED-10),
/// settings (RED-13), retention (RED-14).
/// </summary>
[Collection("api-fonctionnalites")]
public class AssistedDraftingTests(ApiFixture api) : IAsyncLifetime
{
    private const string Requests = "/api/assisted-drafting/requests";

    public async Task InitializeAsync()
    {
        // Starting the API applies the migrations: run alone, this test arrives before them.
        await api.Client().GetAsync("/health/live");
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
        .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
        .UseSetting("Jwt:Key", ApiFixture.JwtKey).UseSetting("Jwt:Issuer", "S-Aloha")
        .UseSetting("Discovery:IntervalMinutes", "0").UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
        .UseSetting("Features:Token", FakeFeaturesContainer.Token).UseSetting("Features:InternalPort", "8081")
        // RED-08: accounts of the test directory, without LDAP.
        .ConfigureTestServices(s =>
        {
            s.RemoveAll<IAccountDirectory>();
            s.AddSingleton<IAccountDirectory, FakeAccountDirectory>();
        }));

    private static HttpClient As(WebApplicationFactory<Program> factory, string username, string role, params string[] groups)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token(username, role, groups));
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement;
    }

    private static async Task<string> Message(HttpResponseMessage res, HttpStatusCode expected)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == expected, $"HTTP {(int)res.StatusCode} au lieu de {(int)expected} : {body}");
        return body.Length == 0 ? "" : JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;
    private static string Str(JsonElement e, string p) => e.GetProperty(p).GetString()!;

    /// <summary>Request from the container on the internal port: HTTP status and body.</summary>
    private static async Task<(int Status, JsonElement Body)> Internal(WebApplicationFactory<Program> host, string method, string path, object? body = null)
    {
        var context = await host.Server.SendAsync(c =>
        {
            c.Request.Method = method; c.Request.Path = path; c.Connection.LocalPort = 8081;
            c.Request.Headers.Authorization = $"Bearer {FakeFeaturesContainer.Token}";
            if (body is not null)
            {
                c.Request.ContentType = "application/json";
                c.Request.Body = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(body));
            }
        });
        var text = await new StreamReader(context.Response.Body).ReadToEndAsync();
        return (context.Response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement);
    }

    /// <summary>The container delivers the draft of a request (OPT-14, RED-09).</summary>
    private static Task<(int Status, JsonElement Body)> Deposit(WebApplicationFactory<Program> host, int request, string targetType, int target,
        string field, string after, string reasons = "") =>
        Internal(host, "POST", "/internal/proposals", new
        {
            feature = FeatureCatalog.AssistedDrafting, targetType, targetId = target, field, after, reasons,
            cited = Array.Empty<object>(), confidence = (double?)null, requestId = request,
        });

    private static string Article(string title, string content = "1. Redémarrer le service d'impression.\n2. Vider la file.") =>
        JsonSerializer.Serialize(new { type = "Solution", title, summary = "Impression bloquée après la mise à jour.", content, keywords = new[] { "impression", "file" } });

    /// <summary>A perimeter, its manager <c>gest.&lt;tag&gt;</c>, its agent <c>agent.&lt;tag&gt;</c>; assisted drafting enabled.</summary>
    private async Task<int> SiteAsync(string tag)
    {
        var perimeter = Id(await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" })));
        await using var db = api.Database();
        db.PerimeterAssignments.Add(new PerimeterAssignment
        {
            PerimeterId = perimeter, PrincipalType = "User", PrincipalId = $"gest.{tag}", PrincipalDisplayName = "Gestionnaire", Role = "Manager",
        });
        db.PerimeterAssignments.Add(new PerimeterAssignment
        {
            PerimeterId = perimeter, PrincipalType = "User", PrincipalId = $"agent.{tag}", PrincipalDisplayName = "Agent", Role = "User",
        });
        if (!await db.OptionalFeatures.AnyAsync(f => f.Key == FeatureCatalog.AssistedDrafting))
            db.OptionalFeatures.Add(new OptionalFeature { Key = FeatureCatalog.AssistedDrafting, Enabled = true, UpdatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        return perimeter;
    }

    /// <summary>An incident of the perimeter, created by <paramref name="by"/>, moved to Resolved (or left open) in the database.</summary>
    private async Task<JsonElement> IncidentAsync(HttpClient by, int perimeter, string title, string? resolution = "Service d'impression redémarré.",
        bool major = false, string status = "Resolved")
    {
        var incident = await Json(await by.PostAsJsonAsync("/api/incidents", new
        {
            title, description = "Plus aucune impression depuis 8 h.", impact = "Medium", urgency = "Medium", category = "Test", affectedService = "Test",
            isMajor = major, perimeterId = perimeter,
        }));
        await using var db = api.Database();
        var row = await db.Incidents.SingleAsync(i => i.Id == Id(incident));
        (row.Status, row.Resolution, row.ResolutionCode, row.ResolvedAt) = (status, resolution, resolution is null ? null : "Fix applied",
            status == "Resolved" ? DateTime.UtcNow : null);
        await db.SaveChangesAsync();
        return incident;
    }

    private static Task<HttpResponseMessage> Ask(HttpClient client, string task, string type, int id) =>
        client.PostAsJsonAsync(Requests, new { task, targetType = type, targetId = id });

    [Fact]
    public async Task OPT_04_switched_off_the_routes_do_not_exist_and_the_container_is_refused()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var incident = await IncidentAsync(api.Client(), perimeter, $"Impression {tag}");
        await using (var db = api.Database())
            await db.OptionalFeatures.Where(f => f.Key == FeatureCatalog.AssistedDrafting).ExecuteDeleteAsync();
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");
        Assert.Equal(HttpStatusCode.NotFound, (await Ask(agent, "article", "incident", Id(incident))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await agent.PostAsJsonAsync("/api/assisted-drafting/proposals/1/article", new { })).StatusCode);
        Assert.Equal(403, (await Internal(factory, "GET", "/internal/assisted-drafting/requests/1")).Status);
    }

    [Fact]
    public async Task RED_02_RED_04_article_request_only_one_open_followed_by_its_requester_alone_and_announced_on_the_feed()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        await SiteAsync($"{tag}b");   // the agent of another perimeter
        var admin = api.Client();
        var incident = await IncidentAsync(admin, perimeter, $"Impression {tag}");
        var open = await IncidentAsync(admin, perimeter, $"Impression lente {tag}", status: "In progress");
        var bare = await IncidentAsync(admin, perimeter, $"Impression muette {tag}", resolution: null);
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");
        var colleague = As(factory, $"gest.{tag}", "User");
        var stranger = As(factory, $"agent.{tag}b", "User");

        // RED-01: a Resolved or Closed incident whose resolution is filled in; RED-03: who sees it.
        Assert.Contains("resolved or closed", await Message(await Ask(agent, "article", "incident", Id(open)), HttpStatusCode.BadRequest));
        Assert.Contains("resolution", await Message(await Ask(agent, "article", "incident", Id(bare)), HttpStatusCode.BadRequest));
        Assert.Equal(HttpStatusCode.NotFound, (await Ask(stranger, "article", "incident", Id(incident))).StatusCode);
        Assert.Contains("Unknown task", await Message(await Ask(agent, "relance", "incident", Id(incident)), HttpStatusCode.BadRequest));
        Assert.Contains("targets", await Message(await Ask(agent, "article", "problem", Id(incident)), HttpStatusCode.BadRequest));

        var res = await Ask(agent, "article", "incident", Id(incident));
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);
        var request = await Json(res);
        Assert.Equal(("Requested", "article", "incident", Id(incident)), (Str(request, "status"), Str(request, "task"), Str(request, "targetType"),
            request.GetProperty("targetId").GetInt32()));

        // RED-04: only one open request per task and per record, whatever the requester.
        Assert.Contains("already being prepared", await Message(await Ask(colleague, "article", "incident", Id(incident)), HttpStatusCode.Conflict));
        // The request exists only for its requester.
        Assert.Equal("Requested", Str(await Json(await agent.GetAsync($"{Requests}/{Id(request)}")), "status"));
        Assert.Equal(HttpStatusCode.NotFound, (await colleague.GetAsync($"{Requests}/{Id(request)}")).StatusCode);
        Assert.Single((await Json(await agent.GetAsync($"{Requests}?targetType=incident&targetId={Id(incident)}"))).EnumerateArray());
        Assert.Empty((await Json(await colleague.GetAsync($"{Requests}?targetType=incident&targetId={Id(incident)}"))).EnumerateArray());

        // OPT-12: the feed announces the request, within the record's perimeter.
        await using (var db = api.Database())
            Assert.True(await db.FeatureEvents.AnyAsync(e => e.Type == FeatureEventSources.DraftRequested && e.EntityId == Id(request)
                && e.EntityType == "drafting-request" && e.PerimeterId == perimeter));
    }

    [Fact]
    public async Task RED_04_RED_13_limit_per_hour_delay_exceeded_and_task_withdrawn_by_the_Admin()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var admin = api.Client();
        var first = await IncidentAsync(admin, perimeter, $"Impression A {tag}");
        var second = await IncidentAsync(admin, perimeter, $"Impression B {tag}");
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");

        // RED-13: bounds checked, each changed setting traced.
        Assert.Contains("time limit", await Message(await admin.PutAsJsonAsync("/api/admin/features/assisted-drafting/settings",
            new { tasks = new[] { "article", "review" }, timeoutMinutes = 1 }), HttpStatusCode.BadRequest));
        var saved = await Json(await admin.PutAsJsonAsync("/api/admin/features/assisted-drafting/settings",
            new { tasks = new[] { "review", "article", "review" }, requestsPerHour = 1 }));
        Assert.Equal(["article", "review"], saved.GetProperty("tasks").EnumerateArray().Select(t => t.GetString()));
        await using (var db = api.Database())
            Assert.True(await db.AuditEntries.AnyAsync(a => a.Field == "Assisted drafting — Requests per user per hour" && a.NewValue == "1"));

        // RED-04: without a report in time, the request goes to Failed, with its reason.
        var request = await Json(await Ask(agent, "article", "incident", Id(first)));
        await using (var db = api.Database())
            await db.AssistedDraftingRequests.Where(r => r.Id == Id(request))
                .ExecuteUpdateAsync(u => u.SetProperty(r => r.UpdatedAt, DateTime.UtcNow.AddMinutes(-11)));
        var failed = await Json(await agent.GetAsync($"{Requests}/{Id(request)}"));
        Assert.Equal("Failed", Str(failed, "status"));
        Assert.Contains("10 minutes", Str(failed, "reason"));

        // RED-04: 1 request per hour (setting): the second one waits.
        Assert.Contains("per hour", await Message(await Ask(agent, "article", "incident", Id(second)), HttpStatusCode.TooManyRequests));

        // RED-13: a withdrawn task can no longer be requested.
        await Json(await admin.PutAsJsonAsync("/api/admin/features/assisted-drafting/settings", new { tasks = new[] { "review" } }));
        Assert.Contains("not proposed", await Message(await Ask(As(factory, $"gest.{tag}", "User"), "article", "incident", Id(second)),
            HttpStatusCode.BadRequest));
        Assert.Equal(["review"], (await Json(await agent.GetAsync("/api/assisted-drafting/settings"))).GetProperty("tasks")
            .EnumerateArray().Select(t => t.GetString()));
        await using (var db = api.Database())
            await db.OptionalFeatures.Where(f => f.Key == FeatureCatalog.AssistedDrafting)
                .ExecuteUpdateAsync(u => u.SetProperty(f => f.SettingsJson, (string?)null));
    }

    [Fact]
    public async Task RED_03_RED_05_the_sources_are_read_with_the_requester_s_rights_work_notes_included()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var other = await SiteAsync($"{tag}b");
        var admin = api.Client();
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");
        var manager = As(factory, $"gest.{tag}", "User");
        // The agent reported the incident: on the requester's side, they do not read the work notes (SOC-24).
        var incident = await IncidentAsync(agent, perimeter, $"Impression {tag}");
        await Json(await admin.PostAsJsonAsync("/api/comments", new { type = "incident", id = Id(incident), body = "Merci, ça remarche." }));
        await Json(await admin.PostAsJsonAsync("/api/comments", new { type = "incident", id = Id(incident), visibility = "Note", body = "Pilote réinstallé sur le serveur." }));

        var mine = await Json(await Ask(agent, "article", "incident", Id(incident)));
        var (status, comments) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(mine)}/records/incident/{Id(incident)}/comments");
        Assert.Equal(200, status);
        Assert.Equal(["Merci, ça remarche."], comments.GetProperty("comments").EnumerateArray().Select(c => Str(c, "body")));
        var (_, read) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(mine)}");
        Assert.Equal(("article", Id(incident), 20), (Str(read, "task"), read.GetProperty("targetId").GetInt32(),
            read.GetProperty("limits").GetProperty("comments").GetInt32()));
        Assert.False(string.IsNullOrEmpty(Str(read, "timeZone")));
        Assert.Equal($"Site {tag}", Str(read, "perimeterName"));   // RED-08: named in the warnings
        // The timeline: the record's audit log, from the oldest to the most recent.
        var (_, history) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(mine)}/records/incident/{Id(incident)}/history");
        Assert.Equal("Creation", Str(history.EnumerateArray().First(), "action"));

        // Failure reported: the request is finished, its sources can no longer be read.
        Assert.Contains("reason", Str((await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(mine)}", new { status = "Failed" })).Body, "message"));
        Assert.Equal(200, (await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(mine)}", new { status = "In progress" })).Status);
        Assert.Equal(200, (await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(mine)}",
            new { status = "Failed", reason = "Modèle injoignable.", discardedSchema = 1 })).Status);
        Assert.Equal(409, (await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(mine)}/records/incident/{Id(incident)}/comments")).Status);
        var shown = await Json(await agent.GetAsync($"{Requests}/{Id(mine)}"));
        Assert.Equal(("Failed", "Modèle injoignable."), (Str(shown, "status"), Str(shown, "reason")));

        // The perimeter's manager handles the incident: they also read the work notes.
        var theirs = await Json(await Ask(manager, "article", "incident", Id(incident)));
        var (_, all) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(theirs)}/records/incident/{Id(incident)}/comments");
        Assert.Equal(2, all.GetProperty("comments").GetArrayLength());
        // Outside their perimeters, a record does not exist for them.
        var elsewhere = await IncidentAsync(admin, other, $"Ailleurs {tag}");
        Assert.Equal(404, (await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(theirs)}/records/incident/{Id(elsewhere)}")).Status);
    }

    [Fact]
    public async Task RED_03_review_by_whoever_can_edit_the_problem_without_the_child_from_another_perimeter()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var siege = await SiteAsync(tag);
        var usine = await SiteAsync($"{tag}u");
        var admin = api.Client();
        var major = await IncidentAsync(admin, siege, $"Messagerie coupée {tag}", major: true);
        var child = await IncidentAsync(admin, usine, $"Messagerie coupée à l'usine {tag}");
        await using (var db = api.Database())
            await db.Incidents.Where(i => i.Id == Id(child)).ExecuteUpdateAsync(u => u.SetProperty(i => i.ParentId, Id(major)));
        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = $"Coupures de messagerie {tag}", description = "", impact = "High", urgency = "High", category = "Test", affectedService = "Test",
            perimeterId = siege,
        }));
        var lonely = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = $"Lenteurs {tag}", description = "d", impact = "Low", urgency = "Low", category = "Test", affectedService = "Test", perimeterId = siege,
        }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(major), toReference = Ref(problem) }));
        using var factory = Factory();

        // RED-03: the review, for whoever can edit the problem (manager, PER-06).
        Assert.Equal(HttpStatusCode.Forbidden, (await Ask(As(factory, $"agent.{tag}", "User"), "review", "problem", Id(problem))).StatusCode);
        var manager = As(factory, $"gest.{tag}", "User");
        Assert.Contains("major incident", await Message(await Ask(manager, "review", "problem", Id(lonely)), HttpStatusCode.BadRequest));
        var request = await Json(await Ask(manager, "review", "problem", Id(problem)));

        // The problem cites the major incident; the major incident does not cite its Usine child, which the requester cannot see.
        var (_, read) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/records/problem/{Id(problem)}");
        Assert.Equal([Ref(major)], read.GetProperty("links").EnumerateArray().Select(l => Str(l, "reference")));
        var (_, inc) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/records/incident/{Id(major)}");
        Assert.Empty(inc.GetProperty("childIds").EnumerateArray());
        Assert.True(inc.GetProperty("incident").GetProperty("isMajor").GetBoolean());
        Assert.Equal(404, (await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/records/incident/{Id(child)}/history")).Status);

        // The Admin sees all perimeters: their request reads the child (only one open request: the manager's closed first).
        await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(request)}", new { status = "Failed", reason = "Essai." });
        // Client of this factory: the one of the shared bench keeps for 30 s the "switched off" state of a previous test (OPT-04).
        var all = await Json(await Ask(As(factory, "hery.rakoto", "Admin"), "review", "problem", Id(problem)));
        var (_, wide) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(all)}/records/incident/{Id(major)}");
        Assert.Equal([Id(child)], wide.GetProperty("childIds").EnumerateArray().Select(c => c.GetInt32()));
    }

    [Fact]
    public async Task RED_05_INC_16_the_attachment_traced_in_the_child_s_log_dates_the_review_timeline()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var siege = await SiteAsync(tag);
        var admin = api.Client();
        var major = await IncidentAsync(admin, siege, $"Messagerie coupée {tag}", major: true);
        var relay = await IncidentAsync(admin, siege, $"Relais en panne {tag}", resolution: null, status: "In progress");
        var child = await IncidentAsync(admin, siege, $"Plus de courriel {tag}", resolution: null, status: "In progress");
        async Task Parent(string? reference) =>
            await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(child)}/parent", new { parentReference = reference }));
        static string? Opt(JsonElement e, string p) => e.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        // INC-16 through its route: attached, attached again to the same parent (nothing changes), to another one, detached, attached to the major one.
        await Parent(Ref(major));
        await Parent(Ref(major));
        await Parent(Ref(relay));
        await Parent(null);
        await Parent(Ref(major));
        var lines = (await Json(await admin.GetAsync($"/api/audit?type=incident&id={Id(child)}"))).EnumerateArray()
            .Where(l => Opt(l, "field") == Incident.ParentField).Reverse().ToList();
        Assert.Equal([(null, Ref(major)), (Ref(major), Ref(relay)), (Ref(relay), null), (null, Ref(major))],
            lines.Select(l => (Opt(l, "oldValue"), Opt(l, "newValue"))));
        Assert.All(lines, l => Assert.Equal(("Modification", "Manual"), (Str(l, "action"), Str(l, "origin"))));

        // RED-05: the review of a problem linked to the major one reads the child and, in its history, the line that attaches it.
        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = $"Coupures de messagerie {tag}", description = "", impact = "High", urgency = "High", category = "Test", affectedService = "Test",
            perimeterId = siege,
        }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(major), toReference = Ref(problem) }));
        using var factory = Factory();
        var request = await Json(await Ask(As(factory, $"gest.{tag}", "User"), "review", "problem", Id(problem)));
        var (_, inc) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/records/incident/{Id(major)}");
        Assert.Equal([Id(child)], inc.GetProperty("childIds").EnumerateArray().Select(c => c.GetInt32()));
        var (status, history) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/records/incident/{Id(child)}/history");
        Assert.Equal(200, status);
        Assert.Equal(Ref(major), Opt(history.EnumerateArray().Last(h => Opt(h, "field") == Incident.ParentField), "newValue"));
    }

    [Fact]
    public async Task RED_08_the_firstname_lastname_names_of_the_sources_checked_in_the_directory()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var incident = await IncidentAsync(api.Client(), perimeter, $"Compte verrouillé {tag}");
        using var factory = Factory();
        var request = await Json(await Ask(As(factory, $"gest.{tag}", "User"), "article", "incident", Id(incident)));
        var path = $"/internal/assisted-drafting/requests/{Id(request)}/accounts";

        // Only the directory accounts come back, in the spelling received; another form is ignored, a duplicate too.
        var (status, found) = await Internal(factory, "POST", path, new { names = new[] { "Lova.Rabe", "srv01.lan", "a b", "lova.rabe", "x@y.fr", "config.json" } });
        Assert.Equal(200, status);
        Assert.Equal(["Lova.Rabe"], found.GetProperty("accounts").EnumerateArray().Select(a => a.GetString()));
        Assert.Empty((await Internal(factory, "POST", path, new { names = Array.Empty<string>() })).Body.GetProperty("accounts").EnumerateArray());
        // 50 names at most; directory unreachable: 503, which the container can read.
        Assert.Equal(400, (await Internal(factory, "POST", path, new { names = Enumerable.Range(0, 51).Select(i => $"nom.n{i}") })).Status);
        Assert.Equal(503, (await Internal(factory, "POST", path, new { names = new[] { "annuaire.hs" } })).Status);
        // A finished request can no longer be read, nor its accounts; an unknown request does not exist.
        await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(request)}", new { status = "Failed", reason = "Essai." });
        Assert.Equal(409, (await Internal(factory, "POST", path, new { names = new[] { "lova.rabe" } })).Status);
        Assert.Equal(404, (await Internal(factory, "POST", "/internal/assisted-drafting/requests/999999/accounts", new { names = new[] { "lova.rabe" } })).Status);
    }

    [Fact]
    public async Task RED_09_RED_10_article_draft_seen_and_accepted_by_its_requester_alone_article_created_linked_and_traced()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var admin = api.Client();
        var incident = await IncidentAsync(admin, perimeter, $"Impression {tag}");
        using var factory = Factory();
        var manager = As(factory, $"gest.{tag}", "User");
        var agent = As(factory, $"agent.{tag}", "User");
        var request = await Json(await Ask(manager, "article", "incident", Id(incident)));

        // The delivery answers its request: same task, same record, compliant JSON (RED-06).
        Assert.Equal(400, (await Deposit(factory, Id(request), "incident", Id(incident), "article", "{\"type\":\"Note\"}")).Status);
        Assert.Equal(400, (await Internal(factory, "POST", "/internal/proposals", new
        {
            feature = FeatureCatalog.AssistedDrafting, targetType = "incident", targetId = Id(incident), field = "article", after = Article("x"),
        })).Status);
        var (status, created) = await Deposit(factory, Id(request), "incident", Id(incident), "article", Article($"Impression bloquée {tag}"),
            "Ce brouillon s'appuie sur des notes de travail ; publié, l'article sera lu par toute l'organisation.");
        Assert.Equal(201, status);
        var proposal = Id(created);
        var done = await Json(await manager.GetAsync($"{Requests}/{Id(request)}"));
        Assert.Equal(("Done", proposal), (Str(done, "status"), done.GetProperty("proposalId").GetInt32()));
        // Request completed: a second delivery is refused.
        Assert.Equal(409, (await Deposit(factory, Id(request), "incident", Id(incident), "article", Article("Other"))).Status);

        // RED-09: only the requester sees their draft, and decides on it.
        var drafts = await Json(await manager.GetAsync($"/api/incidents/{Id(incident)}/proposals"));
        var draft = Assert.Single(drafts.EnumerateArray());
        Assert.Equal(("article", false, false), (Str(draft, "field"), draft.GetProperty("stale").GetBoolean(), draft.GetProperty("changed").GetBoolean()));
        Assert.Empty((await Json(await agent.GetAsync($"/api/incidents/{Id(incident)}/proposals"))).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await agent.PostAsync($"/api/incidents/{Id(incident)}/proposals/{proposal}/reject", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await agent.PostAsJsonAsync($"/api/assisted-drafting/proposals/{proposal}/article",
            JsonDocument.Parse(Article("x")).RootElement)).StatusCode);
        // An article draft is not accepted through the incident update.
        var put = new HttpRequestMessage(HttpMethod.Put, $"/api/incidents/{Id(incident)}")
        {
            Content = JsonContent.Create(new { title = $"Impression {tag}", impact = "Medium", urgency = "Medium", isMajor = false }),
        };
        put.Headers.Add("X-S-Aloha-Proposal", proposal.ToString());
        Assert.Contains("its own route", await Message(await manager.SendAsync(put), HttpStatusCode.BadRequest));

        // RED-09: the record changes (closure); the draft is not recomputed, it says so, and stays acceptable.
        await using (var db = api.Database())
            await db.Incidents.Where(i => i.Id == Id(incident)).ExecuteUpdateAsync(u => u.SetProperty(i => i.Status, "Closed")
                .SetProperty(i => i.UpdatedAt, DateTime.UtcNow.AddMinutes(1)));
        Assert.True((await Json(await manager.GetAsync($"/api/incidents/{Id(incident)}/proposals"))).EnumerateArray().Single().GetProperty("changed").GetBoolean());

        var res = await manager.PostAsJsonAsync($"/api/assisted-drafting/proposals/{proposal}/article", JsonDocument.Parse(Article($"Impression bloquée {tag}")).RootElement);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var article = await Json(res);
        Assert.Equal(("Draft", $"gest.{tag}", perimeter), (Str(article, "status"), Str(article, "createdBy"), article.GetProperty("perimeterId").GetInt32()));
        await using (var db = api.Database())
        {
            var p = await db.Proposals.AsNoTracking().SingleAsync(x => x.Id == proposal);
            Assert.Equal(("Accepted", $"gest.{tag}"), (p.Status, p.RequestedBy));
            Assert.True(await db.ItemLinks.AnyAsync(l => l.FromType == "incident" && l.FromId == Id(incident) && l.ToType == "article" && l.ToId == Id(article)));
        }
        // RED-10: the article's log carries the "Assisted drafting" origin.
        var audit = (await Json(await admin.GetAsync($"/api/audit?type=article&id={Id(article)}"))).EnumerateArray().ToList();
        Assert.Contains(audit, a => Str(a, "action") == "Creation" && Str(a, "origin") == "Assisted drafting");
        // RED-10, KB-16: as the only writer, the manager does not publish the article they accepted.
        var publish = await manager.PutAsJsonAsync($"/api/knowledge/{Id(article)}", new
        {
            title = Str(article, "title"), description = Str(article, "description"), status = "Published", articleType = "Solution",
            content = Str(article, "content"), keywords = "impression, file",
        });
        Assert.Contains("Four eyes", await Message(publish, HttpStatusCode.BadRequest));
        // Decided: it is no longer offered.
        Assert.Empty((await Json(await manager.GetAsync($"/api/incidents/{Id(incident)}/proposals"))).EnumerateArray());
    }

    [Fact]
    public async Task RED_09_article_draft_edited_at_review_counted_as_corrected()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var incident = await IncidentAsync(api.Client(), perimeter, $"Impression {tag}");
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");
        var request = await Json(await Ask(agent, "article", "incident", Id(incident)));
        var (_, created) = await Deposit(factory, Id(request), "incident", Id(incident), "article", Article($"Impression bloquée {tag}"));
        var edited = JsonDocument.Parse(Article($"Impression bloquée {tag}", "1. Redémarrer le spouleur.")).RootElement;
        Assert.Equal(HttpStatusCode.Created, (await agent.PostAsJsonAsync($"/api/assisted-drafting/proposals/{Id(created)}/article", edited)).StatusCode);
        await using var db = api.Database();
        var p = await db.Proposals.AsNoTracking().SingleAsync(x => x.Id == Id(created));
        Assert.Equal("Corrected", p.Status);
        Assert.Contains("spouleur", p.FinalValue);
    }

    [Fact]
    public async Task RED_09_review_accepted_through_the_problem_update_under_its_subheading_or_discarded()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var admin = api.Client();
        var major = await IncidentAsync(admin, perimeter, $"Messagerie coupée {tag}", major: true);
        object Problem(string description) => new
        {
            title = $"Coupures de messagerie {tag}", description, impact = "High", urgency = "High", category = "Test", affectedService = "Test",
            perimeterId = perimeter,
        };
        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", Problem("Constat initial.")));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(major), toReference = Ref(problem) }));
        using var factory = Factory();
        var manager = As(factory, $"gest.{tag}", "User");
        const string review = "### Symptômes et impact\n\nMessagerie indisponible.\n\n### Chronologie\n\n- 07/12/2026 08:12 : création.";

        var first = await Json(await Ask(manager, "review", "problem", Id(problem)));
        var (_, created) = await Deposit(factory, Id(first), "problem", Id(problem), "description", review);
        var draft = Assert.Single((await Json(await manager.GetAsync($"/api/problems/{Id(problem)}/proposals"))).EnumerateArray());
        Assert.Equal(("description", "Constat initial."), (Str(draft, "field"), Str(draft, "before")));

        // "Fill in the description": the existing description, then the review under its subheading.
        var put = new HttpRequestMessage(HttpMethod.Put, $"/api/problems/{Id(problem)}")
        {
            Content = JsonContent.Create(Problem(ReviewDraft.Combine("Constat initial.", review))),
        };
        put.Headers.Add("X-S-Aloha-Proposal", Id(created).ToString());
        var updated = await Json(await manager.SendAsync(put));
        Assert.Contains("## Major incident review", Str(updated, "description"));
        await using (var db = api.Database())
        {
            Assert.Equal("Accepted", (await db.Proposals.AsNoTracking().SingleAsync(p => p.Id == Id(created))).Status);
            Assert.True(await db.AuditEntries.AnyAsync(a => a.EntityType == "problem" && a.EntityId == Id(problem) && a.Field == "description"
                && a.Origin == "Assisted drafting" && a.Author == $"gest.{tag}"));
        }

        // "Redo": the review is discarded, then requested again.
        var second = await Json(await Ask(manager, "review", "problem", Id(problem)));
        var (_, again) = await Deposit(factory, Id(second), "problem", Id(problem), "description", review);
        Assert.Equal(HttpStatusCode.NoContent, (await manager.PostAsync($"/api/problems/{Id(problem)}/proposals/{Id(again)}/reject", null)).StatusCode);
        await using (var db = api.Database())
            Assert.Equal("Rejected", (await db.Proposals.AsNoTracking().SingleAsync(p => p.Id == Id(again))).Status);
        Assert.Equal(HttpStatusCode.Accepted, (await Ask(manager, "review", "problem", Id(problem))).StatusCode);
    }

    [Fact]
    public async Task RED_14_a_request_is_kept_90_days_and_goes_with_its_record()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var admin = api.Client();
        var old = await IncidentAsync(admin, perimeter, $"Ancienne {tag}");
        var gone = await IncidentAsync(admin, perimeter, $"Supprimée {tag}");
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");
        var aged = await Json(await Ask(agent, "article", "incident", Id(old)));
        await Json(await Ask(agent, "article", "incident", Id(gone)));
        await using var db = api.Database();
        await db.AssistedDraftingRequests.Where(r => r.Id == Id(aged)).ExecuteUpdateAsync(u => u.SetProperty(r => r.RequestedAt, DateTime.UtcNow.AddDays(-91)));
        Assert.True(await FeatureEventsRetention.PurgeDraftingRequestsAsync(db, DateTime.UtcNow) >= 1);
        Assert.False(await db.AssistedDraftingRequests.AnyAsync(r => r.Id == Id(aged)));

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/incidents/{Id(gone)}")).StatusCode);
        Assert.False(await db.AssistedDraftingRequests.AnyAsync(r => r.TargetType == "incident" && r.TargetId == Id(gone)));
    }

    [Fact]
    public async Task RED_11_measurement_per_task_share_edited_discarded_duration_published_articles_and_managers_reporting()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var admin = api.Client();
        var incident = await IncidentAsync(admin, perimeter, $"Impression {tag}");
        var major = await IncidentAsync(admin, perimeter, $"Messagerie {tag}", major: true);
        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = $"Coupures {tag}", description = "", impact = "High", urgency = "High", category = "Test", affectedService = "Test", perimeterId = perimeter,
        }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(major), toReference = Ref(problem) }));
        using var factory = Factory();
        var manager = As(factory, $"gest.{tag}", "User");
        var root = As(factory, "hery.rakoto", "Admin");

        // An article: a draft discarded for an absent fact, then delivered, accepted with an edited title and content.
        var article = await Json(await Ask(manager, "article", "incident", Id(incident)));
        var (_, draft) = await Deposit(factory, Id(article), "incident", Id(incident), "article", Article($"Impression bloquée {tag}"));
        Assert.Equal(200, (await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(article)}",
            new { status = "Done", discardedSchema = 0, discardedFacts = 1 })).Status);
        var created = await Json(await manager.PostAsJsonAsync($"/api/assisted-drafting/proposals/{Id(draft)}/article",
            JsonDocument.Parse(Article($"Imprimante bloquée {tag}", "1. Redémarrer le spouleur d'impression.")).RootElement));
        // Published by the Admin (four eyes, KB-16): published within 30 days.
        Assert.True((await root.PutAsJsonAsync($"/api/knowledge/{Id(created)}", new
        {
            title = Str(created, "title"), description = Str(created, "description"), status = "Published", articleType = "Solution",
            content = Str(created, "content"), keywords = "impression, file",
        })).IsSuccessStatusCode);
        // A review: discarded.
        var review = await Json(await Ask(manager, "review", "problem", Id(problem)));
        var (_, reviewDraft) = await Deposit(factory, Id(review), "problem", Id(problem), "description", "### Symptômes et impact\n\nCoupure.");
        Assert.Equal(HttpStatusCode.NoContent, (await manager.PostAsync($"/api/problems/{Id(problem)}/proposals/{Id(reviewDraft)}/reject", null)).StatusCode);

        var metrics = await Json(await root.GetAsync("/api/admin/assisted-drafting/metrics"));
        var month = metrics.GetProperty("windows").EnumerateArray().Single(w => w.GetProperty("days").GetInt32() == 30).GetProperty("tasks");
        var a = month.EnumerateArray().Single(t => Str(t, "task") == "article");
        Assert.True(a.GetProperty("decided").GetInt32() >= 1);
        Assert.True(a.GetProperty("corrected").GetInt32() >= 1);
        Assert.InRange(a.GetProperty("modifiedShare").GetInt32(), 1, 99);
        Assert.True(a.GetProperty("published").GetInt32() >= 1);
        Assert.True(a.GetProperty("discardedFacts").GetInt32() >= 1);
        Assert.True(a.GetProperty("done").GetInt32() >= 1);
        var r = month.EnumerateArray().Single(t => Str(t, "task") == "review");
        Assert.True(r.GetProperty("rejected").GetInt32() >= 1);
        Assert.Equal(JsonValueKind.Null, r.GetProperty("published").ValueKind);
        // The measurement belongs to the Admin; the managers read the decisions in the reporting, for their perimeters (REP-70).
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync("/api/admin/assisted-drafting/metrics")).StatusCode);
        var report = await Json(await manager.GetAsync($"/api/reports/dashboard/assisted?perimeter={perimeter}"));
        var tasks = report.GetProperty("drafting").GetProperty("tasks").EnumerateArray().ToList();
        Assert.Equal((1, 1), (tasks.Single(t => Str(t, "task") == "article").GetProperty("corrected").GetInt32(),
            tasks.Single(t => Str(t, "task") == "review").GetProperty("rejected").GetInt32()));
        // The usual duration of a request, for the "In preparation…" screen.
        var settings = await Json(await manager.GetAsync("/api/assisted-drafting/settings"));
        Assert.Equal(JsonValueKind.Number, settings.GetProperty("usualSeconds").GetProperty("article").ValueKind);
    }
}

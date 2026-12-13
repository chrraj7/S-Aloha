using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Features;
using SAloha.Api.Modules.IncidentManagement;

namespace SAloha.Api.Tests;

/// <summary>Triage measurement (TRI-10), suggestions applied while typing (TRI-09, OPT-08), retention of the outages (TRI-14).</summary>
[Collection("api-fonctionnalites")]
public class TriageMetricsTests(ApiFixture api) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        // Starting the API applies the migrations: run alone, this test arrives before them.
        await api.Client().GetAsync("/health/live");
        await SwitchAsync(FeatureCatalog.AssistedTriage);
        // The measurement covers all the triage proposals: each test starts from a zero count.
        await using var db = api.Database();
        await db.Proposals.Where(p => p.Feature == FeatureCatalog.AssistedTriage).ExecuteDeleteAsync();
    }

    public Task DisposeAsync() => SwitchAsync();

    private async Task SwitchAsync(params string[] enabled)
    {
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
        foreach (var key in enabled) db.OptionalFeatures.Add(new OptionalFeature { Key = key, Enabled = true, UpdatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
    }

    private WebApplicationFactory<Program> Factory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
            .UseSetting("Jwt:Key", ApiFixture.JwtKey)
            .UseSetting("Jwt:Issuer", "S-Aloha")
            .UseSetting("Discovery:IntervalMinutes", "0")
            .UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789"));

    private static HttpClient Admin(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token("hery.rakoto", "Admin"));
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static HttpRequestMessage Create(string title, string impact, string? suggestions)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/incidents")
        {
            Content = JsonContent.Create(new { title, description = "d", impact, urgency = "Medium", isMajor = false }),
        };
        if (suggestions is not null) req.Headers.Add(ProposalDecisions.SuggestionsHeader, Uri.EscapeDataString(suggestions));
        return req;
    }

    private const string Applied = """[{"feature":"assisted-ticket-triage","field":"impact","value":"High"}]""";

    [Fact]
    public async Task TRI_09_a_suggestion_applied_while_typing_counts_as_accepted_and_is_traced_with_its_origin()
    {
        using var factory = Factory();
        var admin = Admin(factory);
        var created = await Json(await admin.SendAsync(Create("Messagerie coupée (TRI-09)", "High", Applied)));
        var id = created.GetProperty("id").GetInt32();
        await using (var db = api.Database())
        {
            var p = await db.Proposals.AsNoTracking().SingleAsync(x => x.TargetType == "incident" && x.TargetId == id);
            Assert.Equal((Proposal.Accepted, "impact", "High", "High"), (p.Status, p.Field, p.After, p.FinalValue));
            var line = await db.AuditEntries.AsNoTracking().SingleAsync(a => a.EntityType == "incident" && a.EntityId == id && a.Field == "impact");
            Assert.Equal((AuditEntry.AssistedTriage, "High"), (line.Origin, line.NewValue));
        }

        // The value changed before saving, an unreadable header: nothing is counted, the creation goes through.
        var changed = await Json(await admin.SendAsync(Create("Messagerie lente (TRI-09)", "Low", Applied)));
        var broken = await Json(await admin.SendAsync(Create("Messagerie muette (TRI-09)", "High", "{pas du JSON")));
        await using (var db = api.Database())
        {
            var ids = new[] { changed.GetProperty("id").GetInt32(), broken.GetProperty("id").GetInt32() };
            Assert.False(await db.Proposals.AnyAsync(x => x.TargetType == "incident" && ids.Contains(x.TargetId)));
        }

        // Triage switched off: the header is ignored.
        await SwitchAsync();
        using var off = Factory();
        var ignored = await Json(await Admin(off).SendAsync(Create("Messagerie hors tri (TRI-09)", "High", Applied)));
        await using (var db = api.Database())
            Assert.False(await db.Proposals.AnyAsync(x => x.TargetType == "incident" && x.TargetId == ignored.GetProperty("id").GetInt32()));
    }

    [Fact]
    public async Task TRI_10_the_measurement_counts_per_field_the_accepted_corrected_rejected_and_left_over_30_and_90_days()
    {
        using var factory = Factory();
        var admin = Admin(factory);
        async Task<int> Incident(string title, string? status = null)
        {
            var id = (await Json(await admin.SendAsync(Create(title, "Medium", null)))).GetProperty("id").GetInt32();
            if (status is not null)
                await using (var db = api.Database())
                    await db.Incidents.Where(i => i.Id == id).ExecuteUpdateAsync(i => i.SetProperty(x => x.Status, status));
            return id;
        }
        var fresh = await Incident("Nouveau (TRI-10)");
        var taken = await Incident("En cours (TRI-10)", "In progress");
        var now = DateTime.UtcNow;
        Proposal P(string field, string status, int target, int daysAgo) => new()
        {
            Feature = FeatureCatalog.AssistedTriage, TargetType = "incident", TargetId = target, PerimeterId = 1, Field = field,
            After = "x", Reasons = "r", CitedJson = "[]", Status = status, CreatedAt = now.AddDays(-daysAgo),
            DecidedAt = status == Proposal.Open ? null : now.AddDays(-daysAgo),
        };
        await using (var db = api.Database())
        {
            db.Proposals.AddRange(
                P("category", Proposal.Accepted, taken, 2), P("category", Proposal.Accepted, taken, 3), P("category", Proposal.Corrected, taken, 4),
                P("category", Proposal.Rejected, taken, 5),
                P("category", Proposal.Open, taken, 1),    // left: the incident has left "New"
                P("category", Proposal.Expired, taken, 6), // left: expired
                P("category", Proposal.Open, fresh, 1),    // pending: the incident is still New
                P("category", Proposal.Accepted, taken, 60),  // only over 90 days
                P("category", Proposal.Accepted, taken, 120), // outside both windows
                P("owner", Proposal.Corrected, taken, 2));
            await db.SaveChangesAsync();
        }

        var windows = (await Json(await admin.GetAsync("/api/admin/triage/metrics"))).GetProperty("windows").EnumerateArray().ToList();
        JsonElement Field(int window, string field) => windows[window].GetProperty("fields").EnumerateArray().Single(f => f.GetProperty("field").GetString() == field);
        var month = Field(0, "category");
        Assert.Equal(30, windows[0].GetProperty("days").GetInt32());
        Assert.Equal((6, 2, 1, 1, 2, 1), (month.GetProperty("decided").GetInt32(), month.GetProperty("accepted").GetInt32(),
            month.GetProperty("corrected").GetInt32(), month.GetProperty("rejected").GetInt32(), month.GetProperty("left").GetInt32(),
            month.GetProperty("pending").GetInt32()));
        Assert.Equal((33, 17, 17, 33), (month.GetProperty("acceptedShare").GetInt32(), month.GetProperty("correctedShare").GetInt32(),
            month.GetProperty("rejectedShare").GetInt32(), month.GetProperty("leftShare").GetInt32()));
        Assert.Equal(3, Field(1, "category").GetProperty("accepted").GetInt32());   // 90 days: one more
        Assert.Equal(100, Field(0, "owner").GetProperty("correctedShare").GetInt32());
        Assert.Equal(0, Field(0, "impact").GetProperty("decided").GetInt32());

        // Admin only; triage switched off, the route does not exist (OPT-04).
        var manager = factory.CreateClient();
        manager.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token("lova.rabe", "Manager"));
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync("/api/admin/triage/metrics")).StatusCode);
        await SwitchAsync();
        using var off = Factory();
        Assert.Equal(HttpStatusCode.NotFound, (await Admin(off).GetAsync("/api/admin/triage/metrics")).StatusCode);
    }

    [Fact]
    public async Task TRI_14_a_closed_probable_outage_is_purged_after_13_months()
    {
        using var factory = Factory();
        var admin = Admin(factory);
        var a = (await Json(await admin.SendAsync(Create("Panne ancienne (TRI-14)", "Medium", null)))).GetProperty("id").GetInt32();
        var now = DateTime.UtcNow;
        int old, recent, open;
        await using (var db = api.Database())
        {
            var perimeter = await db.Incidents.Where(i => i.Id == a).Select(i => i.PerimeterId).SingleAsync();
            ProbableOutage O(DateTime? closed) => new() { PerimeterId = perimeter, Basis = "service", ClosedAt = closed, Members = [new() { IncidentId = a }] };
            var rows = new[] { O(now.AddMonths(-14)), O(now.AddMonths(-2)), O(null) };
            db.ProbableOutages.AddRange(rows);
            await db.SaveChangesAsync();
            (old, recent, open) = (rows[0].Id, rows[1].Id, rows[2].Id);
            await ProposalsRetention.RunAsync(db, now);
        }
        await using (var db = api.Database())
        {
            var left = await db.ProbableOutages.AsNoTracking().Select(o => o.Id).ToListAsync();
            Assert.DoesNotContain(old, left);
            Assert.Contains(recent, left);
            Assert.Contains(open, left);
            Assert.False(await db.Set<ProbableOutageMember>().AnyAsync(m => m.OutageId == old));
        }
    }
}

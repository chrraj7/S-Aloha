using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Features;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Tests;

/// <summary>REP-70, TRI-15, CMA-13: the quality of the assisted features in the managers' reporting.</summary>
[Collection("api-fonctionnalites")]
public class AssistedReportTests(ApiFixture api) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        // Starting the API applies the migrations: run alone, this test arrives before them.
        await api.Client().GetAsync("/health/live");
        await SwitchAsync(FeatureCatalog.AssistedTriage, FeatureCatalog.AssistedCmdb);
        await using var db = api.Database();
        await db.Proposals.Where(p => p.Feature == FeatureCatalog.AssistedTriage || p.Feature == FeatureCatalog.AssistedCmdb).ExecuteDeleteAsync();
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

    private static HttpClient As(WebApplicationFactory<Program> factory, string user, string role)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token(user, role));
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    [Fact]
    public async Task REP_70_the_measurement_of_the_assisted_features_covers_the_managed_perimeters_and_the_period()
    {
        using var factory = Factory();
        var admin = As(factory, "admin.rep70", "Admin");
        var a = (await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = "Site rep70-a" }))).GetProperty("id").GetInt32();
        var b = (await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = "Site rep70-b" }))).GetProperty("id").GetInt32();
        await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{a}/assignments",
            new { principalType = "User", principalId = "chef.rep70", principalDisplayName = "Chef", role = "Manager" }));
        var now = DateTime.UtcNow;
        Proposal P(string feature, string target, string field, string status, int perimeter, int daysAgo = 2) => new()
        {
            Feature = feature, TargetType = target, TargetId = 900000 + daysAgo, PerimeterId = perimeter, Field = field, After = "x",
            Reasons = "r", CitedJson = "[]", Status = status, CreatedAt = now.AddDays(-daysAgo), DecidedAt = now.AddDays(-daysAgo),
        };
        await using (var db = api.Database())
        {
            db.Proposals.AddRange(
                P(FeatureCatalog.AssistedTriage, "incident", "category", Proposal.Accepted, a),
                P(FeatureCatalog.AssistedTriage, "incident", "category", Proposal.Corrected, a),
                P(FeatureCatalog.AssistedTriage, "incident", "category", Proposal.Accepted, a, daysAgo: 45),  // outside the 30 days
                P(FeatureCatalog.AssistedTriage, "incident", "category", Proposal.Rejected, b),               // another perimeter
                P(FeatureCatalog.AssistedCmdb, "ci", "title", Proposal.Accepted, a),
                P(FeatureCatalog.AssistedCmdb, "ci", "title", Proposal.Rejected, b));
            await db.SaveChangesAsync();
        }
        static JsonElement Of(JsonElement report, string part, string key, string value) =>
            report.GetProperty(part).GetProperty(key == "field" ? "fields" : "tasks").EnumerateArray().Single(x => x.GetProperty(key).GetString() == value);

        // A's manager: only their proposals, over the last 30 days by default.
        var chef = As(factory, "chef.rep70", "User");
        var mine = await Json(await chef.GetAsync("/api/reports/dashboard/assisted"));
        var category = Of(mine, "triage", "field", "category");
        Assert.Equal((2, 1, 1, 50), (category.GetProperty("decided").GetInt32(), category.GetProperty("accepted").GetInt32(),
            category.GetProperty("corrected").GetInt32(), category.GetProperty("acceptedShare").GetInt32()));
        var rename = Of(mine, "cmdb", "task", AssistedCmdbTasks.Rename);
        Assert.Equal((1, 100), (rename.GetProperty("decided").GetInt32(), rename.GetProperty("acceptedShare").GetInt32()));
        // The model's answers and the durations stay with the Admin.
        Assert.False(rename.TryGetProperty("averageCallMs", out _));
        // The chosen period: 60 days, one more.
        var from = now.AddDays(-60).ToString("yyyy-MM-dd");
        Assert.Equal(3, Of(await Json(await chef.GetAsync($"/api/reports/dashboard/assisted?from={from}")), "triage", "field", "category")
            .GetProperty("decided").GetInt32());

        // The Admin: all perimeters, or the one they choose.
        Assert.Equal(3, Of(await Json(await admin.GetAsync("/api/reports/dashboard/assisted")), "triage", "field", "category").GetProperty("decided").GetInt32());
        Assert.Equal(1, Of(await Json(await admin.GetAsync($"/api/reports/dashboard/assisted?perimeter={b}")), "triage", "field", "category").GetProperty("decided").GetInt32());

        // Someone who manages nothing, or asks for a perimeter they do not manage: 403.
        Assert.Equal(HttpStatusCode.Forbidden, (await As(factory, "agent.rep70", "User").GetAsync("/api/reports/dashboard/assisted")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await chef.GetAsync($"/api/reports/dashboard/assisted?perimeter={b}")).StatusCode);

        // A switched-off feature does not get its part.
        await SwitchAsync(FeatureCatalog.AssistedCmdb);
        using var triageOff = Factory();
        var report = await Json(await As(triageOff, "chef.rep70", "User").GetAsync("/api/reports/dashboard/assisted"));
        Assert.Equal(JsonValueKind.Null, report.GetProperty("triage").ValueKind);
        Assert.Equal(JsonValueKind.Object, report.GetProperty("cmdb").ValueKind);
    }
}

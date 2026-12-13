using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Last rules of batch 2: SOC-15, CSI-22, NIS-23, CFG-18.</summary>
[Collection("api-pratiques")]
public class Lot2LastRulesTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string? Str(JsonElement e, string p) => e.GetProperty(p).GetString();

    private static object Improvement(string title, string? status = null, string? abandon = null) => new
    {
        title, description = "d", status, step = 1, priority = "Medium", benefit = "b", baseline = "x", target = "y", abandonReason = abandon
    };

    [Fact]
    public async Task SOC_15_a_finished_record_is_edited_by_a_manager_a_User_reopens_it()
    {
        var user = api.Client("User", "agent.soc15");
        var manager = api.Client("Manager", "chef.soc15");
        var i = await Json(await user.PostAsJsonAsync("/api/improvements", Improvement("Réduire les ressaisies")));
        var url = $"/api/improvements/{Id(i)}";
        await Json(await manager.PutAsJsonAsync(url, Improvement("Réduire les ressaisies", "Abandoned", "Hors budget")));
        // Finished: a User does not edit it…
        var refused = await user.PutAsJsonAsync(url, Improvement("Réduire les ressaisies (précisé)", "Abandoned", "Hors budget"));
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Contains("only a manager", await refused.Content.ReadAsStringAsync());
        // … a manager does;
        await Json(await manager.PutAsJsonAsync(url, Improvement("Réduire les ressaisies (précisé)", "Abandoned", "Hors budget")));
        // … and a User takes it up again through the allowed transition (Abandoned → Proposed).
        Assert.Equal("Proposed", Str(await Json(await user.PutAsJsonAsync(url, Improvement("Réduire les ressaisies", "Proposed"))), "status"));
    }

    [Fact]
    public async Task CSI_22_an_improvement_proposed_for_more_than_30_days_calls_for_a_review()
    {
        var m = api.Client("Manager", "chef.csi22");
        var old = await Json(await m.PostAsJsonAsync("/api/improvements", Improvement("Proposition ancienne CSI-22")));
        var fresh = await Json(await m.PostAsJsonAsync("/api/improvements", Improvement("Proposition récente CSI-22")));
        await using (var db = api.Database())
        {
            var e = await db.Improvements.SingleAsync(x => x.Id == Id(old));
            e.CreatedAt = DateTime.UtcNow.AddDays(-40);
            await db.SaveChangesAsync();
        }
        var decisions = (await Json(await m.GetAsync("/api/console"))).GetProperty("management").GetProperty("decisions").EnumerateArray().ToList();
        Assert.Equal("Proposed 40 days ago: register review", Str(decisions.Single(d => Str(d, "type") == "improvement" && Id(d) == Id(old)), "status"));
        Assert.Equal("Proposed", Str(decisions.Single(d => Str(d, "type") == "improvement" && Id(d) == Id(fresh)), "status"));
    }

    [Fact]
    public async Task NIS_23_requirements_without_text_flagged_to_the_Admin()
    {
        await using (var db = api.Database())
            Assert.True(await db.SecurityRequirements.AnyAsync(r => r.Text == null || r.Text == ""));   // structure alone, without import
        var admin = (await Json(await api.Client("Admin", "admin.nis23").GetAsync("/api/console"))).GetProperty("management");
        Assert.True(admin.GetProperty("referentialWithoutText").GetInt32() > 0);
        var manager = (await Json(await api.Client("Manager", "chef.nis23").GetAsync("/api/console"))).GetProperty("management");
        Assert.Equal(0, manager.GetProperty("referentialWithoutText").GetInt32());
    }

    [Fact]
    public async Task CFG_18_an_out_of_service_CI_flags_its_degraded_service()
    {
        var m = api.Client("Manager", "chef.cfg18");
        object Ci(string title, string status) => new
        {
            title, ciType = "Server", environment = "Production", status, ownerType = "User", ownerId = "owner.cfg18", ownerDisplayName = "Owner"
        };
        var ci = await Json(await m.PostAsJsonAsync("/api/configuration-items", Ci("srv-cfg18", "In service")));
        var svc = await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = "Paie CFG-18", status = "In service", criticality = "High", serviceHours = "24/7",
            ownerType = "User", ownerId = "svcowner.cfg18", ownerDisplayName = "Responsable"
        }));
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(ci), toReference = Str(svc, "reference") }));
        Assert.False((await Json(await m.GetAsync($"/api/services/{Id(svc)}/degradation"))).GetProperty("degraded").GetBoolean());

        await Json(await m.PutAsJsonAsync($"/api/configuration-items/{Id(ci)}", Ci("srv-cfg18", "Out of service")));
        var degradation = await Json(await api.Client("User", "agent.cfg18").GetAsync($"/api/services/{Id(svc)}/degradation"));
        Assert.True(degradation.GetProperty("degraded").GetBoolean());
        Assert.Equal(Str(ci, "reference"), Str(Assert.Single(degradation.GetProperty("cis").EnumerateArray()), "reference"));
    }
}

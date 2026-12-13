using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.ComplianceAssessment;

namespace SAloha.Api.Tests;

/// <summary>
/// Map and resilience, step 4 (F19): computed resilience evidence for NIS 2 (CAR-19) and indicators of the
/// configuration reporting (CAR-20), within the assessment's perimeter or the managed perimeters.
/// </summary>
[Collection("api-cmdb")]
public class ResilienceEvidenceTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    private static JsonElement Requirement(JsonElement questionnaire, string code) =>
        questionnaire.GetProperty("objectives").EnumerateArray()
            .SelectMany(o => o.GetProperty("themes").EnumerateArray())
            .SelectMany(t => t.GetProperty("requirements").EnumerateArray())
            .Single(r => r.GetProperty("code").GetString() == code);

    private static object Server(string title, int perimeter) => new
    {
        title, ciType = "Server", environment = "Production", status = "In service", perimeterId = perimeter,
        ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
    };

    /// <summary>At headquarters: a VM that hosts an application server, itself linked to a High service, with target RTO and RPO.</summary>
    private async Task<(HttpClient Admin, int Siege, JsonElement Vm, JsonElement App, JsonElement Svc)> Setup(string tag)
    {
        var admin = api.Client("Admin", $"admin.{tag}");
        var siege = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Siège {tag}" })));
        await using (var db = api.Database())
        {
            db.PerimeterAssignments.AddRange(
                new PerimeterAssignment { PerimeterId = siege, PrincipalType = "User", PrincipalId = $"user.{tag}", PrincipalDisplayName = "Auditeur", Role = "User" },
                new PerimeterAssignment { PerimeterId = siege, PrincipalType = "User", PrincipalId = $"chef.{tag}", PrincipalDisplayName = "Chef", Role = "Manager" });
            await db.SaveChangesAsync();
        }
        var vm = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Server($"vm-{tag}", siege)));
        var app = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Server($"srv-app-{tag}", siege)));
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(vm)}/relations", new { type = "Hosts", targetReference = Ref(app) }));
        var svc = await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title = $"Sinistres {tag}", status = "In service", criticality = "High", serviceHours = "24/7", perimeterId = siege,
            ownerType = "User", ownerId = $"chef.{tag}", ownerDisplayName = "Chef", rtoHours = 4, rpoHours = 1,
        }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(svc) }));
        return (admin, siege, vm, app, svc);
    }

    [Fact]
    public async Task CAR_19_state_of_resilience_frozen_within_the_assessment_s_perimeter()
    {
        const string tag = "car19";
        var (admin, siege, vm, app, svc) = await Setup(tag);
        // The VM: duration 1 h and a successful test last week; the application server: 2 h, last test failed.
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(vm)}/reconstruction", new { rebuildHours = 1 }));
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(app)}/reconstruction", new { rebuildHours = 2 }));
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(vm)}/restoration-tests", new { testedOn = DateTime.UtcNow.Date.AddDays(-7), result = "Successful" }));
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(app)}/restoration-tests", new { testedOn = DateTime.UtcNow.Date.AddDays(-2), result = "Failed" }));

        var manager = api.Client("Manager", $"chef.{tag}");
        var assessment = await Json(await manager.PostAsJsonAsync("/api/assessments", new
        {
            title = "CAR-19", description = "Siège", status = (string?)null, entityCategory = Assessment.Important,
            ownerType = "User", ownerId = $"chef.{tag}", ownerDisplayName = "Chef", perimeterId = siege,
        }));
        var id = Id(assessment);
        var user = api.Client("User", $"user.{tag}");
        var questionnaire = await Json(await user.GetAsync($"/api/assessments/{id}/questionnaire"));
        var reprise = Requirement(questionnaire, "13.1-EI/EE");
        var cartographie = Requirement(questionnaire, "5.A.1-EI/EE");
        var identification = Requirement(questionnaire, "10.A.1-EI/EE");
        Assert.True(reprise.GetProperty("resilienceEvidence").GetBoolean());
        Assert.True(cartographie.GetProperty("resilienceEvidence").GetBoolean());
        Assert.False(identification.GetProperty("resilienceEvidence").GetBoolean());

        var date = DateTime.UtcNow.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var evidence = await Json(await user.PostAsync($"/api/assessments/{id}/responses/{Id(reprise)}/resilience-evidence", null));
        Assert.Equal("resilience", evidence.GetProperty("targetType").GetString());
        Assert.Equal($"Resilience of {date}", evidence.GetProperty("reference").GetString());
        var content = evidence.GetProperty("content").GetString()!;
        Assert.Contains($"perimeter “Siège {tag}”", content);
        // 3 h estimated (the VM 1 h, then the server 2 h): the target RTO of 4 h is held.
        Assert.Contains("Services in service: 1, of which 1 mapped (at least one CI), 1 with target RTO and RPO, 1 whose estimated rebuild duration meets the target RTO", content);
        Assert.Contains("Critical components: 2, of which 0 with a complete rebuild sheet", content);   // no procedure
        Assert.Contains("Restoration tests of mapped CIs (2): 1 successful within the last 12 months, 1 whose last one failed, 0 never tested", content);

        // Only one per answer, next to the discovery one; the export cites it by its dated title.
        await Json(await user.PostAsync($"/api/assessments/{id}/responses/{Id(cartographie)}/discovery-evidence", null));
        await Json(await user.PostAsync($"/api/assessments/{id}/responses/{Id(cartographie)}/resilience-evidence", null));
        var again = await Json(await user.PostAsync($"/api/assessments/{id}/responses/{Id(cartographie)}/resilience-evidence", null));
        var joined = Requirement(await Json(await user.GetAsync($"/api/assessments/{id}/questionnaire")), "5.A.1-EI/EE").GetProperty("evidence");
        Assert.Equal(new[] { "discovery", "resilience" }, joined.EnumerateArray().Select(e => e.GetProperty("targetType").GetString()).Order());
        var row = (await Json(await user.GetAsync($"/api/assessments/{id}/export"))).GetProperty("rows").EnumerateArray()
            .Single(r => r.GetProperty("code").GetString() == "13.1-EI/EE");
        Assert.Equal($"({evidence.GetProperty("title").GetString()})", row.GetProperty("evidence").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await user.PostAsync($"/api/assessments/{id}/responses/{Id(identification)}/resilience-evidence", null)).StatusCode);
        Assert.NotEqual(0, Id(again));
    }

    [Fact]
    public async Task CAR_20_resilience_indicators_in_the_configuration_reporting()
    {
        const string tag = "car20";
        var (admin, siege, vm, app, svc) = await Setup(tag);
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(vm)}/restoration-tests", new { testedOn = DateTime.UtcNow.Date.AddDays(-1), result = "Successful" }));
        var tab = await Json(await api.Client("Manager", $"chef.{tag}").GetAsync($"/api/reports/dashboard/configuration?perimeter={siege}"));
        var r = tab.GetProperty("resilience");
        Assert.Equal(1, r.GetProperty("services").GetInt32());
        Assert.Equal(100, r.GetProperty("mapped").GetDouble());
        Assert.Equal(100, r.GetProperty("withTargets").GetDouble());
        Assert.Equal(2, r.GetProperty("critical").GetInt32());
        Assert.Equal(0, r.GetProperty("criticalComplete").GetDouble());
        Assert.Equal(50, r.GetProperty("testsUpToDate").GetDouble());
        // A User manages nothing: no resilience indicators.
        var user = await Json(await api.Client("User", $"user.{tag}").GetAsync($"/api/reports/dashboard/configuration?perimeter={siege}"));
        Assert.Equal(JsonValueKind.Null, user.GetProperty("resilience").ValueKind);
    }
}

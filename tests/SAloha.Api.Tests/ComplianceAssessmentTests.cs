using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SAloha.Api.Modules.ComplianceAssessment;

namespace SAloha.Api.Tests;

/// <summary>NIS 2 compliance — NIS-xx rules of docs/reference/practices/nis2-compliance.md.</summary>
[Collection("api-pratiques")]
public class ComplianceAssessmentTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static object NewAssessment(string title, string category) => new
    {
        title, description = "Périmètre : SI de production", entityCategory = category
    };

    private static IEnumerable<JsonElement> Requirements(JsonElement questionnaire) =>
        questionnaire.GetProperty("objectives").EnumerateArray()
            .SelectMany(o => o.GetProperty("themes").EnumerateArray())
            .SelectMany(t => t.GetProperty("requirements").EnumerateArray());

    [Fact]
    public void Score_and_maturity_follow_the_rules()
    {
        // NIS-10: Σ / (3 × scored), unscored excluded; null without an answer.
        Assert.Null(Scoring.Percent([null, null]));
        Assert.Equal(50.0, Scoring.Percent([3, 0, null]));
        Assert.Equal(66.7, Scoring.Percent([2, 2, 2]));
        // NIS-12: thresholds 25 / 50 / 75 / 90.
        Assert.Equal(1, Scoring.MaturityOf(24.9).Level);
        Assert.Equal(2, Scoring.MaturityOf(25).Level);
        Assert.Equal(3, Scoring.MaturityOf(50).Level);
        Assert.Equal(4, Scoring.MaturityOf(75).Level);
        Assert.Equal(5, Scoring.MaturityOf(90).Level);
        Assert.Equal(2, Scoring.Gap(1));
    }

    [Fact]
    public async Task The_referential_structure_is_loaded_without_text()
    {
        var r = await Json(await api.Client("User", "tiana.ravelo").GetAsync("/api/compliance/referential"));
        Assert.Equal(152, r.GetProperty("requirements").GetInt32());
        Assert.Equal(20, r.GetProperty("objectives").GetArrayLength());
        // Corrections of v2.5 on the targets.
        var all = r.GetProperty("objectives").EnumerateArray().SelectMany(o => o.GetProperty("requirements").EnumerateArray()).ToList();
        Assert.Contains(all, x => x.GetProperty("code").GetString() == "13.5-EI/EE");
        Assert.Contains(all, x => x.GetProperty("code").GetString() == "14.5-EE");
        // No ISO title, only numbers (ADR-0012).
        Assert.All(all, x => Assert.DoesNotMatch(@"[A-Za-zÀ-ÿ]{4,}", x.GetProperty("isoControls").GetString()!.Replace("27002:2022", "")));
    }

    [Fact]
    public async Task Text_import_reserved_for_the_admin_and_report()
    {
        const string csv = "﻿\"Référence\";\"Contenu\";\"Objectif\"\n"
            + "\"1.1-EI/EE\";\"L'entité liste ses activités.\nSur deux lignes ; avec \"\"guillemets\"\".\";\"x\"\n"
            + "\"99.9-EE\";\"Inconnue\";\"x\"\n";
        var denied = await api.Client("Manager", "lova.rabe").PostAsJsonAsync("/api/compliance/referential/import", new { csv });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        var report = await Json(await api.Client().PostAsJsonAsync("/api/compliance/referential/import", new { csv }));
        Assert.Equal(1, report.GetProperty("updated").GetInt32());
        Assert.Equal("99.9-EE", report.GetProperty("unknown")[0].GetString());

        var r = await Json(await api.Client().GetAsync("/api/compliance/referential"));
        var text = r.GetProperty("objectives")[0].GetProperty("requirements")[0].GetProperty("text").GetString();
        Assert.Equal("L'entité liste ses activités.\nSur deux lignes ; avec \"guillemets\".", text);

        var bad = await api.Client().PostAsJsonAsync("/api/compliance/referential/import", new { csv = "a;b\n1;2" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task End_to_end_assessment()
    {
        var manager = api.Client("Manager", "lova.rabe");
        var user = api.Client("User", "tiana.ravelo");

        // NIS-02: creation reserved for managers.
        var forbidden = await user.PostAsJsonAsync("/api/assessments", NewAssessment("NIS2 user", Assessment.Important));
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        var created = await Json(await manager.PostAsJsonAsync("/api/assessments", NewAssessment("NIS2 EI", Assessment.Important)));
        var id = created.GetProperty("id").GetInt32();
        Assert.StartsWith("EVA-", created.GetProperty("reference").GetString());
        Assert.Equal("Draft", created.GetProperty("status").GetString());

        // NIS-01: an important entity does not see the requirements reserved for essential ones.
        var q = Requirements(await Json(await user.GetAsync($"/api/assessments/{id}/questionnaire"))).ToList();
        Assert.DoesNotContain(q, r => r.GetProperty("code").GetString()!.EndsWith("-EE") && !r.GetProperty("code").GetString()!.EndsWith("EI/EE"));
        var referential = await Json(await user.GetAsync("/api/compliance/referential"));
        var forImportant = referential.GetProperty("objectives").EnumerateArray()
            .SelectMany(o => o.GetProperty("requirements").EnumerateArray()).Count(r => r.GetProperty("forImportant").GetBoolean());
        var applicable = q.Count;
        Assert.Equal(forImportant, applicable);
        Assert.True(applicable < 152);

        // NIS-03/04: any role answers; the first answer moves the assessment to "In progress".
        var first = q[0].GetProperty("id").GetInt32();
        var answered = await Json(await user.PutAsJsonAsync($"/api/assessments/{id}/responses/{first}", new { score = 1, notApplicable = false, justification = "Inventaire partiel" }));
        Assert.Equal("In progress", answered.GetProperty("assessmentStatus").GetString());
        var outOfRange = await user.PutAsJsonAsync($"/api/assessments/{id}/responses/{first}", new { score = 4, notApplicable = false });
        Assert.Equal(HttpStatusCode.BadRequest, outOfRange.StatusCode);

        // NIS-05: validation refused as long as answers are missing.
        object Update(string status) => new { title = "NIS2 EI", description = "Périmètre : SI de production", status, entityCategory = Assessment.Important };
        var early = await manager.PutAsJsonAsync($"/api/assessments/{id}", Update("Validated"));
        Assert.Equal(HttpStatusCode.BadRequest, early.StatusCode);

        // Answer everything: 3 everywhere except the first one (1) and one not applicable without justification.
        var na = q[1].GetProperty("id").GetInt32();
        foreach (var r in q.Skip(1))
        {
            var rid = r.GetProperty("id").GetInt32();
            var body = rid == na ? (object)new { score = (int?)null, notApplicable = true, justification = "" } : new { score = 3, notApplicable = false, justification = "" };
            await Json(await user.PutAsJsonAsync($"/api/assessments/{id}/responses/{rid}", body));
        }
        var unjustified = await manager.PutAsJsonAsync($"/api/assessments/{id}", Update("Validated"));
        Assert.Contains("not applicable", await unjustified.Content.ReadAsStringAsync());
        await Json(await user.PutAsJsonAsync($"/api/assessments/{id}/responses/{na}", new { score = (int?)null, notApplicable = true, justification = "Pas d'accès distant" }));

        // NIS-10/12: a single gap of 2 points over (applicable − 1) scored.
        var score = await Json(await user.GetAsync($"/api/assessments/{id}/score"));
        var rated = applicable - 1;
        Assert.Equal(Math.Round((3.0 * rated - 2) * 100 / (3 * rated), 1), score.GetProperty("percent").GetDouble());
        Assert.Equal(5, score.GetProperty("maturity").GetProperty("level").GetInt32());
        // One block per security objective, not one per requirement.
        var objectiveIds = score.GetProperty("objectives").EnumerateArray().Select(o => o.GetProperty("id").GetInt32()).ToList();
        Assert.Equal(objectiveIds.Distinct().Count(), objectiveIds.Count);
        Assert.True(objectiveIds.Count <= 20);
        var gap = score.GetProperty("gaps")[0];
        Assert.Equal(2, gap.GetProperty("gap").GetInt32());

        // NIS-15: the gap becomes a linked improvement action, only once.
        var code = gap.GetProperty("code").GetString();
        // Manager decision (NIS-15, rights table): a User is refused.
        Assert.Equal(HttpStatusCode.Forbidden, (await user.PostAsJsonAsync($"/api/assessments/{id}/improvements", new { code })).StatusCode);
        var improvement = await Json(await manager.PostAsJsonAsync($"/api/assessments/{id}/improvements", new { code }));
        Assert.StartsWith("AMI-", improvement.GetProperty("reference").GetString());
        var again = await manager.PostAsJsonAsync($"/api/assessments/{id}/improvements", new { code });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        var links = await Json(await user.GetAsync($"/api/links?type=assessment&id={id}"));
        Assert.Contains(links.EnumerateArray(), l => l.GetProperty("reference").GetString() == improvement.GetProperty("reference").GetString());

        // NIS-06/07: validated, the assessment is frozen; a manager reopens it.
        var validated = await Json(await manager.PutAsJsonAsync($"/api/assessments/{id}", Update("Validated")));
        Assert.Equal("Validated", validated.GetProperty("status").GetString());
        var frozen = await user.PutAsJsonAsync($"/api/assessments/{id}/responses/{first}", new { score = 2, notApplicable = false });
        Assert.Equal(HttpStatusCode.BadRequest, frozen.StatusCode);
        var renamed = await manager.PutAsJsonAsync($"/api/assessments/{id}",
            new { title = "Renommée", description = "Périmètre : SI de production", status = "Validated", entityCategory = Assessment.Important });
        Assert.Equal(HttpStatusCode.BadRequest, renamed.StatusCode);
        var reopened = await Json(await manager.PutAsJsonAsync($"/api/assessments/{id}", Update("In progress")));
        Assert.Equal(JsonValueKind.Null, reopened.GetProperty("validatedAt").ValueKind);
    }
}

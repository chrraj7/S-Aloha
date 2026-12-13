using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Modules.ComplianceAssessment;

namespace SAloha.Api.Tests;

/// <summary>NIS-18: assessed referential version, validated assessment frozen against a new built-in version.</summary>
[Collection("api-pratiques")]
public class ReferentialVersionTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static List<JsonElement> Requirements(JsonElement q) =>
        q.GetProperty("objectives").EnumerateArray().SelectMany(o => o.GetProperty("themes").EnumerateArray())
            .SelectMany(t => t.GetProperty("requirements").EnumerateArray()).ToList();

    [Fact]
    public async Task NIS_18_a_validated_assessment_does_not_change_with_a_new_version()
    {
        var m = api.Client("Manager", "lova.nis18");
        object Dto(string? status) => new { title = "NIS-18", description = "SI", status, entityCategory = Assessment.Important };
        var a = await Json(await m.PostAsJsonAsync("/api/assessments", Dto(null)));
        var id = a.GetProperty("id").GetInt32();
        Assert.Equal(ReferentialStore.Version, a.GetProperty("referentialVersion").GetString());

        // Score everything 3, then validate.
        var q = Requirements(await Json(await m.GetAsync($"/api/assessments/{id}/questionnaire")));
        foreach (var r in q)
            await Json(await m.PutAsJsonAsync($"/api/assessments/{id}/responses/{r.GetProperty("id").GetInt32()}",
                new { score = 3, notApplicable = false, justification = "" }));
        await Json(await m.PutAsJsonAsync($"/api/assessments/{id}", Dto("Validated")));
        var before = await Json(await m.GetAsync($"/api/assessments/{id}/score"));
        Assert.Equal(100.0, before.GetProperty("percent").GetDouble());

        // "New built-in version": a requirement reserved for essential entities
        // becomes applicable to important ones, and an assessed requirement changes objective.
        int added, moved, movedObjective;
        await using (var db = api.Database())
        {
            var extra = await db.SecurityRequirements.FirstAsync(r => !r.ForImportant && r.ForEssential);
            extra.ForImportant = true; added = extra.Id;
            var evaluated = await db.SecurityRequirements.FirstAsync(r => r.Id == q[0].GetProperty("id").GetInt32());
            movedObjective = evaluated.ObjectiveId;
            evaluated.ObjectiveId = evaluated.ObjectiveId == 1 ? 2 : 1; moved = evaluated.Id;
            await db.SaveChangesAsync();
        }
        try
        {
            // The validated assessment stays as assessed: same score, same questionnaire.
            var after = await Json(await m.GetAsync($"/api/assessments/{id}/score"));
            Assert.Equal(100.0, after.GetProperty("percent").GetDouble());
            Assert.Equal(before.GetProperty("applicable").GetInt32(), after.GetProperty("applicable").GetInt32());
            var frozen = await Json(await m.GetAsync($"/api/assessments/{id}/questionnaire"));
            Assert.True(frozen.GetProperty("frozen").GetBoolean());
            Assert.DoesNotContain(Requirements(frozen), r => r.GetProperty("id").GetInt32() == added);
            var movedObj = frozen.GetProperty("objectives").EnumerateArray()
                .Single(o => o.GetProperty("themes").EnumerateArray().SelectMany(t => t.GetProperty("requirements").EnumerateArray())
                    .Any(r => r.GetProperty("id").GetInt32() == moved));
            Assert.Equal(movedObjective, movedObj.GetProperty("id").GetInt32());

            // Reopened, it realigns: the added requirement is to be assessed.
            await Json(await m.PutAsJsonAsync($"/api/assessments/{id}", Dto("In progress")));
            var reopened = await Json(await m.GetAsync($"/api/assessments/{id}/score"));
            Assert.Equal(before.GetProperty("applicable").GetInt32() + 1, reopened.GetProperty("applicable").GetInt32());
            Assert.False((await Json(await m.GetAsync($"/api/assessments/{id}/questionnaire"))).GetProperty("frozen").GetBoolean());
        }
        finally
        {
            // Give the referential back its structure for the other tests.
            await using var db = api.Database();
            (await db.SecurityRequirements.FirstAsync(r => r.Id == added)).ForImportant = false;
            (await db.SecurityRequirements.FirstAsync(r => r.Id == moved)).ObjectiveId = movedObjective;
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task NIS_18_an_assessment_validated_before_the_rule_is_frozen_at_start_up()
    {
        var m = api.Client("Manager", "lova.nis18b");
        var a = await Json(await m.PostAsJsonAsync("/api/assessments",
            new { title = "NIS-18 ancienne", description = "SI", status = (string?)null, entityCategory = Assessment.Important }));
        var id = a.GetProperty("id").GetInt32();
        await using var db = api.Database();
        // Like an assessment validated before NIS-18: validated, nothing frozen.
        var e = await db.Assessments.FirstAsync(x => x.Id == id);
        e.Status = "Validated"; e.FrozenRequirementsJson = null;
        await db.SaveChangesAsync();

        AssessmentReferential.FreezeValidated(db);
        var frozen = await db.Assessments.AsNoTracking().FirstAsync(x => x.Id == id);
        Assert.NotNull(frozen.FrozenRequirementsJson);
    }

    [Fact]
    public async Task NIS_18_an_assessment_under_the_French_label_names_the_built_in_version_after_the_migration()
    {
        var m = api.Client("Manager", "lova.nis18c");
        var id = (await Json(await m.PostAsJsonAsync("/api/assessments",
            new { title = "NIS-18 French label", description = "SI", status = (string?)null, entityCategory = Assessment.Important })))
            .GetProperty("id").GetInt32();
        await using (var db = api.Database())
        {
            // As an assessment created by the French edition, before the EnglishReferentialVersion migration.
            await db.Assessments.Where(x => x.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.ReferentialVersion, ReferentialStore.FrenchVersion));
            foreach (var op in new SAloha.Api.Core.Data.Migrations.EnglishReferentialVersion().UpOperations
                .OfType<Microsoft.EntityFrameworkCore.Migrations.Operations.SqlOperation>())
                await db.Database.ExecuteSqlRawAsync(op.Sql);
        }
        Assert.Equal(ReferentialStore.Version, (await Json(await m.GetAsync($"/api/assessments/{id}"))).GetProperty("referentialVersion").GetString());
    }
}

using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.ComplianceAssessment;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Tests;

/// <summary>
/// NIS-25 : l'état de la découverte joint en preuve à une exigence de recensement, de cartographie
/// ou de maintien en condition, calculé dans le périmètre de l'évaluation et figé à sa date.
/// </summary>
[Collection("api-cmdb")]
public class DiscoveryEvidenceTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    private static object Server(string title, int perimeter, DateTime endOfSupport) => new
    {
        title, ciType = "Server", environment = "Production", status = "In service", perimeterId = perimeter, endOfSupport,
        ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
    };

    private static JsonElement Requirement(JsonElement questionnaire, string code) =>
        questionnaire.GetProperty("objectives").EnumerateArray()
            .SelectMany(o => o.GetProperty("themes").EnumerateArray())
            .SelectMany(t => t.GetProperty("requirements").EnumerateArray())
            .Single(r => r.GetProperty("code").GetString() == code);

    private async Task Unknown(int perimeter, string hostname)
    {
        await using var db = api.Database();
        db.DiscoveredAssets.Add(new DiscoveredAsset { PerimeterId = perimeter, Hostname = hostname, Status = DiscoveredAsset.ToReconcile });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task NIS_25_etat_de_la_decouverte_fige_dans_le_perimetre_de_l_evaluation()
    {
        const string tag = "nis25";
        var admin = api.Client("Admin", $"admin.{tag}");
        var siege = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Siège {tag}" })));
        var autre = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Autre {tag}" })));
        await using (var db = api.Database())
        {
            db.PerimeterAssignments.AddRange(
                new PerimeterAssignment { PerimeterId = siege, PrincipalType = "User", PrincipalId = $"user.{tag}", PrincipalDisplayName = "Auditeur", Role = "User" },
                new PerimeterAssignment { PerimeterId = siege, PrincipalType = "User", PrincipalId = $"chef.{tag}", PrincipalDisplayName = "Chef", Role = "Manager" });
            await db.SaveChangesAsync();
        }
        var today = DateTime.UtcNow.Date;

        // Au siège : deux actifs inconnus, un actif connu de l'annuaire, une fin de support dépassée et une proche.
        await Json(await admin.PostAsJsonAsync("/api/configuration-items", Server($"srv-vieux-{tag}", siege, today.AddDays(-10))));
        await Json(await admin.PostAsJsonAsync("/api/configuration-items", Server($"srv-bientot-{tag}", siege, today.AddMonths(2))));
        await Unknown(siege, $"pc1-{tag}");
        await Unknown(siege, $"pc2-{tag}");
        await using (var db = api.Database())
        {
            db.DiscoveredAssets.Add(new DiscoveredAsset { PerimeterId = siege, Hostname = $"pc-ad-{tag}", InDirectory = true, Status = DiscoveredAsset.ToReconcile });
            await db.SaveChangesAsync();
        }
        // Ailleurs : rien de cela ne compte.
        await Json(await admin.PostAsJsonAsync("/api/configuration-items", Server($"srv-ailleurs-{tag}", autre, today.AddDays(-10))));
        await Unknown(autre, $"pc-ailleurs-{tag}");

        var manager = api.Client("Manager", $"chef.{tag}");
        var assessment = await Json(await manager.PostAsJsonAsync("/api/assessments", new
        {
            title = "NIS-25", description = "Siège", status = (string?)null, entityCategory = Assessment.Important,
            ownerType = "User", ownerId = $"chef.{tag}", ownerDisplayName = "Chef", perimeterId = siege,
        }));
        var id = Id(assessment);
        var user = api.Client("User", $"user.{tag}");
        var questionnaire = await Json(await user.GetAsync($"/api/assessments/{id}/questionnaire"));
        var maintien = Requirement(questionnaire, "5.B.2-EI/EE");
        var identification = Requirement(questionnaire, "10.A.1-EI/EE");
        Assert.True(maintien.GetProperty("discoveryEvidence").GetBoolean());
        Assert.False(identification.GetProperty("discoveryEvidence").GetBoolean());
        var url = $"/api/assessments/{id}/responses/{Id(maintien)}/discovery-evidence";

        // Un User du périmètre la joint : datée du jour, chiffres du seul siège.
        var date = today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var evidence = await Json(await user.PostAsync(url, null));
        Assert.Equal("discovery", evidence.GetProperty("targetType").GetString());
        Assert.Equal($"Discovery of {date}", evidence.GetProperty("reference").GetString());
        Assert.Equal($"State of discovery of {date}: 2 unknown asset(s), 2 with end of support passed or near",
            evidence.GetProperty("title").GetString());
        var content = evidence.GetProperty("content").GetString()!;
        Assert.Contains($"perimeter “Siège {tag}”", content);
        Assert.Contains("CIs (not retired): 2 — Server 2", content);
        Assert.Contains("Staging area: 0 reconciled, 3 to reconcile, 0 in conflict, 0 ignored", content);
        Assert.Contains("Unknown assets (no account in the directory, no reconciled CI): 2", content);
        Assert.Contains("Ends of support of hardware assets: 1 passed, 1 near (less than 6 months), 0 not specified, out of 2", content);
        Assert.Contains("Last successful scan: none", content);
        Assert.Contains("Inventory agents: 0 active, 0 silent for more than 30 days", content);

        // Figée : un nouvel actif inconnu ne la change pas.
        await Unknown(siege, $"pc3-{tag}");
        var joined = Requirement(await Json(await user.GetAsync($"/api/assessments/{id}/questionnaire")), "5.B.2-EI/EE")
            .GetProperty("evidence").EnumerateArray().Single();
        Assert.Equal(content, joined.GetProperty("content").GetString());

        // Jointe de nouveau, elle remplace la première (une seule par réponse).
        var again = await Json(await user.PostAsync(url, null));
        Assert.Equal(Id(evidence), Id(again));
        Assert.Contains("Unknown assets (no account in the directory, no reconciled CI): 3", again.GetProperty("content").GetString());
        var list = Requirement(await Json(await user.GetAsync($"/api/assessments/{id}/questionnaire")), "5.B.2-EI/EE").GetProperty("evidence");
        Assert.Equal(1, list.GetArrayLength());

        // L'export la cite par son titre daté (NIS-17).
        var row = (await Json(await user.GetAsync($"/api/assessments/{id}/export"))).GetProperty("rows").EnumerateArray()
            .Single(r => r.GetProperty("code").GetString() == "5.B.2-EI/EE");
        Assert.Equal($"({again.GetProperty("title").GetString()})", row.GetProperty("evidence").GetString());

        // Hors des thématiques visées : 400 ; évaluation validée : 400 ; inconnue : 404.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await user.PostAsync($"/api/assessments/{id}/responses/{Id(identification)}/discovery-evidence", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await user.PostAsync($"/api/assessments/999999/responses/{Id(maintien)}/discovery-evidence", null)).StatusCode);
        await using (var db = api.Database())
        {
            // Validée (NIS-05 exige toutes les réponses : le statut est posé directement).
            (await db.Assessments.FindAsync(id))!.Status = "Validated";
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await user.PostAsync(url, null)).StatusCode);

        // Un User d'un autre périmètre ne voit pas l'évaluation.
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client("User", $"ailleurs.{tag}").PostAsync(url, null)).StatusCode);
    }
}

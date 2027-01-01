using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ComplianceAssessment;
using Tafarina.Api.Modules.ServiceConfigurationManagement;
using Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;
using Microsoft.EntityFrameworkCore;

namespace Tafarina.Api.Tests;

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
        title, ciType = "Serveur", environment = "Production", status = "En service", perimeterId = perimeter, endOfSupport,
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
    public async Task NIS_25_une_identite_en_attente_d_accord_n_est_pas_comptee_parmi_les_agents()
    {
        AgentEnrollGuard.Reset();
        var tag = $"nis25b-{Guid.NewGuid():N}"[..16];
        var admin = api.Client("Admin", $"admin.{tag}");
        var p = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" })));
        await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{p}/assignments",
            new { principalType = "User", principalId = $"chef.{tag}", principalDisplayName = "Chef", role = "Manager" }));
        var manager = api.Client("User", $"chef.{tag}");
        await Json(await admin.PostAsJsonAsync("/api/configuration-items", Server($"srv-{tag}", p, DateTime.UtcNow.Date.AddYears(3))));
        var token = (await Json(await manager.PostAsJsonAsync("/api/discovery/agent-tokens", new { name = "Postes", perimeterId = p })))
            .GetProperty("token").GetString()!;
        async Task<int> Enroll(string hostname) => (await Json(await api.AnonymousClient().PostAsJsonAsync("/api/agent/enroll",
            new { token, hostname, operatingSystem = "Windows 11 Pro", agentVersion = "1.1.0" }))).GetProperty("agentId").GetInt32();

        // Un poste actif ; deux identités sous le nom du CI, en attente d'accord (CFG-59), dont une depuis plus de 30 jours.
        await Enroll($"pc-{tag}");
        await Enroll($"srv-{tag}");
        var old = await Enroll($"srv-{tag}");
        await using var db = api.Database();
        var agent = await db.DiscoveryAgents.FirstAsync(a => a.Id == old);
        Assert.NotNull(agent.PendingSince);
        (agent.EnrolledAt, agent.PendingSince) = (agent.EnrolledAt.AddDays(-31), agent.PendingSince!.Value.AddDays(-31));
        await db.SaveChangesAsync();

        // En attente, une identité n'est ni un agent actif ni un agent silencieux du parc.
        var snapshot = await DiscoveryEvidence.ComputeAsync(db, p, DateTime.UtcNow, TimeZoneInfo.Utc);
        Assert.Contains("Agents d'inventaire : 1 actif(s), 0 silencieux depuis plus de 30 jours", snapshot.Content);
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
        Assert.Equal($"Découverte du {date}", evidence.GetProperty("reference").GetString());
        Assert.Equal($"État de la découverte du {date} : 2 actif(s) inconnu(s), 2 en fin de support dépassée ou proche",
            evidence.GetProperty("title").GetString());
        var content = evidence.GetProperty("content").GetString()!;
        Assert.Contains($"périmètre « Siège {tag} »", content);
        Assert.Contains("CI (hors retirés) : 2 — Serveur 2", content);
        Assert.Contains("Sas de staging : 0 rapproché(s), 3 à rapprocher, 0 en conflit, 0 ignoré(s)", content);
        Assert.Contains("Actifs inconnus (ni compte dans l'annuaire, ni CI rapproché) : 2", content);
        Assert.Contains("Fins de support des actifs matériels : 1 dépassée(s), 1 proche(s) (moins de 6 mois), 0 non renseignée(s), sur 2", content);
        Assert.Contains("Dernier scan réussi : aucun", content);
        Assert.Contains("Agents d'inventaire : 0 actif(s), 0 silencieux depuis plus de 30 jours", content);

        // Figée : un nouvel actif inconnu ne la change pas.
        await Unknown(siege, $"pc3-{tag}");
        var joined = Requirement(await Json(await user.GetAsync($"/api/assessments/{id}/questionnaire")), "5.B.2-EI/EE")
            .GetProperty("evidence").EnumerateArray().Single();
        Assert.Equal(content, joined.GetProperty("content").GetString());

        // Jointe de nouveau, elle remplace la première (une seule par réponse).
        var again = await Json(await user.PostAsync(url, null));
        Assert.Equal(Id(evidence), Id(again));
        Assert.Contains("Actifs inconnus (ni compte dans l'annuaire, ni CI rapproché) : 3", again.GetProperty("content").GetString());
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
            (await db.Assessments.FindAsync(id))!.Status = "Validée";
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await user.PostAsync(url, null)).StatusCode);

        // Un User d'un autre périmètre ne voit pas l'évaluation.
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client("User", $"ailleurs.{tag}").PostAsync(url, null)).StatusCode);
    }
}

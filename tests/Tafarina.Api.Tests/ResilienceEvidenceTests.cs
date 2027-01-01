using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ComplianceAssessment;

namespace Tafarina.Api.Tests;

/// <summary>
/// Cartographie et résilience, étape 4 (F19) : preuve calculée de la résilience pour NIS 2 (CAR-19) et indicateurs du
/// reporting de la configuration (CAR-20), dans le périmètre de l'évaluation ou les périmètres gérés.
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
        title, ciType = "Serveur", environment = "Production", status = "En service", perimeterId = perimeter,
        ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
    };

    /// <summary>Au siège : une VM qui héberge un serveur d'application, lui-même relié à un service Élevée, au RTO et RPO cibles.</summary>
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
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(vm)}/relations", new { type = "Héberge", targetReference = Ref(app) }));
        var svc = await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title = $"Sinistres {tag}", status = "En service", criticality = "Élevée", serviceHours = "24/7", perimeterId = siege,
            ownerType = "User", ownerId = $"chef.{tag}", ownerDisplayName = "Chef", rtoHours = 4, rpoHours = 1,
        }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(svc) }));
        return (admin, siege, vm, app, svc);
    }

    [Fact]
    public async Task CAR_19_etat_de_la_resilience_fige_dans_le_perimetre_de_l_evaluation()
    {
        const string tag = "car19";
        var (admin, siege, vm, app, svc) = await Setup(tag);
        // La VM : durée 1 h et un test réussi la semaine dernière ; le serveur d'application : 2 h, dernier test échoué.
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(vm)}/reconstruction", new { rebuildHours = 1 }));
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(app)}/reconstruction", new { rebuildHours = 2 }));
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(vm)}/restoration-tests", new { testedOn = DateTime.UtcNow.Date.AddDays(-7), result = "Réussi" }));
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(app)}/restoration-tests", new { testedOn = DateTime.UtcNow.Date.AddDays(-2), result = "Échoué" }));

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
        Assert.Equal($"Résilience du {date}", evidence.GetProperty("reference").GetString());
        var content = evidence.GetProperty("content").GetString()!;
        Assert.Contains($"périmètre « Siège {tag} »", content);
        // 3 h estimées (la VM 1 h, puis le serveur 2 h) : le RTO cible de 4 h est tenu.
        Assert.Contains("Services en service : 1, dont 1 cartographié (au moins un CI), 1 avec RTO et RPO cibles, 1 dont la durée estimée de reconstruction tient le RTO cible", content);
        Assert.Contains("Composants critiques : 2, dont 0 à fiche de reconstruction complète", content);   // aucune procédure
        Assert.Contains("Tests de restauration des CI cartographiés (2) : 1 réussi depuis moins de 12 mois, 1 dont le dernier a échoué, 0 jamais testé", content);
        // SCM-24 : l'état de la capacité de reconstruction du même périmètre.
        Assert.Contains("Indice de capacité de reconstruction : ", content);
        Assert.Contains("services par niveau : 0 Non cartographié : 0, ", content);
        Assert.Contains("Reprises réalisées depuis 12 mois : 0", content);
        Assert.Contains("Crises réalisées depuis 12 mois : 0", content);
        Assert.Contains("Services éprouvés depuis 12 mois : 0, dont 0 dont le temps de reprise mesuré tient le RTO cible ; preuves à confirmer : 0", content);
        Assert.Contains("Constats d'exercice sans suite : 0 ; suites en retard : 0", content);
        Assert.Contains("Taux de préparation : ", content);
        Assert.EndsWith("dossier de reconstruction hors ligne : jamais produit", content);
        // Le titre et le texte figés accordent leurs nombres, comme les pages : ni « (s) » ni « jour(s) ».
        Assert.DoesNotContain("(s)", content);
        Assert.Equal($"État de la résilience du {date} : 1/1 service cartographié, 2 composants critiques à fiche incomplète",
            evidence.GetProperty("title").GetString());

        // Une seule par réponse, à côté de celle de la découverte ; l'export la cite par son titre daté.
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
    public async Task CAR_19_l_etat_de_la_resilience_lit_la_CMDB_une_fois_pour_tous_les_services()
    {
        // #1014 : la carte, le plan et les écarts de chaque service relisaient la CMDB, trois lectures par service.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, siege, vm, app, _) = await Setup(tag);
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(vm)}/reconstruction", new { rebuildHours = 1 }));
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(app)}/reconstruction", new { rebuildHours = 2 }));
        var manager = api.Client("Manager", $"chef.{tag}");
        var id = Id(await Json(await manager.PostAsJsonAsync("/api/assessments", new
        {
            title = "CAR-19", description = "Siège", status = (string?)null, entityCategory = Assessment.Important,
            ownerType = "User", ownerId = $"chef.{tag}", ownerDisplayName = "Chef", perimeterId = siege,
        })));
        var user = api.Client("User", $"user.{tag}");
        var reprise = Id(Requirement(await Json(await user.GetAsync($"/api/assessments/{id}/questionnaire")), "13.1-EI/EE"));
        var url = $"/api/assessments/{id}/responses/{reprise}/resilience-evidence";
        using var sql = new ResilienceTests.SqlCounter(api);
        await Json(await user.PostAsync(url, null));
        var before = sql.Take();

        // Vingt services de plus au siège, appuyés sur la même application : RTO tenu, sans écart (RTO et RPO cibles sans
        // application ni données sur la carte, durée estimée de 3 h pour 4 h).
        for (var i = 0; i < 20; i++)
        {
            var other = await Json(await admin.PostAsJsonAsync("/api/services", new
            {
                title = $"Sinistres {tag} {i:00}", status = "En service", criticality = "Élevée", serviceHours = "24/7", perimeterId = siege,
                ownerType = "User", ownerId = $"chef.{tag}", ownerDisplayName = "Chef", rtoHours = 4, rpoHours = 1,
            }));
            await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(other) }));
        }
        sql.Take();
        var content = (await Json(await user.PostAsync(url, null))).GetProperty("content").GetString()!;
        var after = sql.Take();

        Assert.True(after - before < 20, $"{before} commandes SQL avant, {after} avec vingt services de plus : la CMDB est relue par service.");
        Assert.Contains("Services en service : 21, dont 21 cartographiés (au moins un CI), 21 avec RTO et RPO cibles, 21 dont la durée estimée de reconstruction tient le RTO cible", content);
        Assert.Contains("Services aux écarts de continuité : 0", content);
    }

    [Fact]
    public async Task CAR_20_indicateurs_de_la_resilience_dans_le_reporting_de_la_configuration()
    {
        const string tag = "car20";
        var (admin, siege, vm, app, svc) = await Setup(tag);
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(vm)}/restoration-tests", new { testedOn = DateTime.UtcNow.Date.AddDays(-1), result = "Réussi" }));
        var tab = await Json(await api.Client("Manager", $"chef.{tag}").GetAsync($"/api/reports/dashboard/configuration?perimeter={siege}"));
        var r = tab.GetProperty("resilience");
        Assert.Equal(1, r.GetProperty("services").GetInt32());
        Assert.Equal(100, r.GetProperty("mapped").GetDouble());
        Assert.Equal(100, r.GetProperty("withTargets").GetDouble());
        Assert.Equal(2, r.GetProperty("critical").GetInt32());
        Assert.Equal(0, r.GetProperty("criticalComplete").GetDouble());
        Assert.Equal(50, r.GetProperty("testsUpToDate").GetDouble());
        // Un User ne gère rien : pas d'indicateurs de résilience.
        var user = await Json(await api.Client("User", $"user.{tag}").GetAsync($"/api/reports/dashboard/configuration?perimeter={siege}"));
        Assert.Equal(JsonValueKind.Null, user.GetProperty("resilience").ValueKind);
    }

    [Theory]
    [InlineData(0, "aujourd'hui")]
    [InlineData(1, "hier")]
    [InlineData(2, "il y a 2 jours")]
    public void SCM_24_l_age_du_dossier_hors_ligne_se_dit_comme_dans_les_pages(int days, string expected) =>
        Assert.Equal(expected, Tafarina.Api.Modules.ComplianceAssessment.ResilienceEvidence.Ago(days));
}

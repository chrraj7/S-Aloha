using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceContinuityManagement;

namespace Tafarina.Api.Tests;

/// <summary>Gestion de la continuité des services, étape 5c (F20) : couverture à 12 mois (SCM-21), échéances (SCM-22), règles pures.</summary>
public class ContinuityFollowUpsRulesTests
{
    [Fact]
    public void SCM_21_couverture_d_un_service_selon_la_criticite_exigeant_une_epreuve()
    {
        var table = new DateTime(2026, 6, 1);
        // Une Reprise à un format mesuré couvre toujours ; aucune Reprise ne couvre jamais.
        Assert.Null(ContinuityFollowUps.Uncovered("Élevée", "Toutes", table, null));
        Assert.Contains("aucune Reprise", ContinuityFollowUps.Uncovered("Faible", "Aucune", null, null));
        // Sur table seulement : couvert, sauf si la criticité du service exige une épreuve.
        Assert.Contains("01/06/2026", ContinuityFollowUps.Uncovered("Élevée", "Élevée", null, table));
        Assert.Null(ContinuityFollowUps.Uncovered("Moyenne", "Élevée", null, table));
        Assert.NotNull(ContinuityFollowUps.Uncovered("Moyenne", "Moyenne et Élevée", null, table));
        Assert.Null(ContinuityFollowUps.Uncovered("Faible", "Moyenne et Élevée", null, table));
        Assert.NotNull(ContinuityFollowUps.Uncovered("Faible", "Toutes", null, table));
        Assert.Null(ContinuityFollowUps.Uncovered("Élevée", "Aucune", null, table));
    }

    [Fact]
    public void Une_ligne_par_objet_ses_motifs_reunis()
    {
        var rows = ContinuityFollowUps.Merged([
            new ContinuityFollowUp("service", 1, "SVC-1", "Paie", "À exercer", 1), new ContinuityFollowUp("exercise", 1, "EXE-1", "Bascule", "En retard", 1),
            new ContinuityFollowUp("service", 1, "SVC-1", "Paie", "Preuve à confirmer", 1)]);
        Assert.Equal(2, rows.Count);
        Assert.Equal("À exercer ; Preuve à confirmer", rows[0].Status);
    }
}

/// <summary>Étape 5c (F20) : ce que la continuité apporte à la console (SCM-21, SCM-22).</summary>
[Collection("api-pratiques")]
public class ContinuityFollowUpsTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string? StatusOf(JsonElement list, string type, int id) => list.EnumerateArray()
        .Where(x => x.GetProperty("type").GetString() == type && x.GetProperty("id").GetInt32() == id).Select(x => x.GetProperty("status").GetString()).SingleOrDefault();

    [Fact]
    public async Task SCM_21_SCM_22_la_console_dit_ce_qui_est_a_exercer_a_preparer_et_en_retard()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var admin = api.Client("Admin", $"admin.{tag}");
        var site = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" })));
        var (managerName, ownerName) = ($"gest.{tag}", $"resp.{tag}");
        await using (var db = api.Database())
        {
            db.PerimeterAssignments.Add(new PerimeterAssignment { PerimeterId = site, PrincipalType = "User", PrincipalId = managerName, PrincipalDisplayName = managerName, Role = "Manager" });
            await db.SaveChangesAsync();
        }
        var service = Id(await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title = $"Paie {tag}", status = "En service", criticality = "Élevée", serviceHours = "24/7", perimeterId = site,
            ownerType = "User", ownerId = ownerName, ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
        })));
        var manager = api.Client("User", managerName);
        var owner = api.Client("User", ownerName);
        async Task<JsonElement> FollowUps() => (await Json(await manager.GetAsync("/api/console"))).GetProperty("management").GetProperty("continuityFollowUps");
        async Task<JsonElement> Mine(HttpClient who) => (await Json(await who.GetAsync("/api/console"))).GetProperty("myContinuity");

        // SCM-21 : sans Reprise depuis 12 mois, le service est à exercer — pour son gestionnaire et pour son responsable ;
        // le périmètre, sans exercice de crise, mène au programme annuel.
        var rows = await FollowUps();
        Assert.Contains("aucune Reprise", StatusOf(rows, "service", service));
        Assert.Equal("Crise à exercer", StatusOf(rows, "continuity-programme", site));
        Assert.Contains("aucune Reprise", StatusOf(await Mine(owner), "service", service));

        // SCM-22 : un exercice prévu dans 3 jours est à préparer, pour son organisateur.
        var exercise = Id(await Json(await manager.PostAsJsonAsync("/api/continuity-exercises", new
        {
            title = $"Reprise {tag}", type = "Reprise", format = "Sur table", scenarioKind = "Perte d'un site", plannedOn = DateTime.UtcNow.Date.AddDays(3),
            perimeterId = site, serviceIds = new[] { service }, ownerType = "User", ownerId = managerName, ownerDisplayName = managerName,
        })));
        Assert.StartsWith("À préparer", StatusOf(await Mine(manager), "exercise", exercise));
        Assert.Null(StatusOf(await FollowUps(), "exercise", exercise));

        // Sa date passée, il est en retard : relance du gestionnaire, travail de l'organisateur.
        await using (var db = api.Database())
            await db.ContinuityExercises.Where(e => e.Id == exercise).ExecuteUpdateAsync(u => u.SetProperty(e => e.PlannedOn, DateTime.UtcNow.Date.AddDays(-2)));
        Assert.StartsWith("En retard", StatusOf(await FollowUps(), "exercise", exercise));
        Assert.StartsWith("En retard", StatusOf(await Mine(manager), "exercise", exercise));

        // Réalisé Sur table depuis 40 jours sans clôture : retour d'expérience en retard (30 jours par défaut) ; le service,
        // de criticité Élevée, attend une épreuve (réglage par défaut).
        await using (var db = api.Database())
            await db.ContinuityExercises.Where(e => e.Id == exercise).ExecuteUpdateAsync(u => u
                .SetProperty(e => e.Status, "Réalisé").SetProperty(e => e.PerformedOn, DateTime.UtcNow.Date.AddDays(-40)));
        rows = await FollowUps();
        Assert.StartsWith("Retour d'expérience en retard", StatusOf(rows, "exercise", exercise));
        Assert.Contains("une épreuve est attendue", StatusOf(rows, "service", service));

        // Réalisé en Simulation : le service est couvert.
        await using (var db = api.Database())
            await db.ContinuityExercises.Where(e => e.Id == exercise).ExecuteUpdateAsync(u => u.SetProperty(e => e.Format, "Simulation"));
        Assert.Null(StatusOf(await FollowUps(), "service", service));
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceContinuityManagement;

namespace Tafarina.Api.Tests;

/// <summary>
/// Gestion de la continuité des services, étapes 1a à 1f (F20) : niveau de préparation d'un service (SCM-34, niveaux 0 à 4) et
/// indice de capacité de reconstruction (SCM-35), calculés sur la cartographie en place, sans rien saisir ; objectif d'un
/// périmètre, fixé par son gestionnaire (SCM-35) ; tableau par service, filtré et exporté (SCM-31) ; gain d'indice et
/// simulation (SCM-36).
/// </summary>
[Collection("api-cmdb")]
public class ReconstructionCapacityTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private const int CmdbMapMaxNodes = Tafarina.Api.Modules.ServiceConfigurationManagement.CmdbMap.MaxNodes;

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    /// <summary>Un site neuf, son gestionnaire, et l'Admin qui y crée CI et services : l'indice ne compte que ce site.</summary>
    private async Task<(HttpClient Admin, int Site, string Manager)> SiteAsync(string tag)
    {
        var admin = api.Client("Admin", $"admin.{tag}");
        var site = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" })));
        var manager = $"gest.{tag}";
        await using var db = api.Database();
        db.PerimeterAssignments.Add(new PerimeterAssignment
        {
            PerimeterId = site, PrincipalType = "User", PrincipalId = manager, PrincipalDisplayName = "Gestionnaire", Role = "Manager",
        });
        await db.SaveChangesAsync();
        return (admin, site, manager);
    }

    private static async Task<JsonElement> Ci(HttpClient admin, string title, int site) =>
        await Json(await admin.PostAsJsonAsync("/api/configuration-items", new
        {
            title, ciType = "Serveur", environment = "Production", status = "En service", perimeterId = site,
            ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
        }));

    private static async Task<JsonElement> Service(HttpClient admin, string title, string criticality, int site, int? rto, int? rpo, JsonElement ci)
    {
        var svc = await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title, status = "En service", criticality, serviceHours = "24/7", perimeterId = site,
            ownerType = "User", ownerId = "svc.owner", ownerDisplayName = "Responsable", rtoHours = rto, rpoHours = rpo,
        }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(ci), toReference = Ref(svc) }));
        return svc;
    }

    private static JsonElement Row(JsonElement capacity, JsonElement svc) =>
        capacity.GetProperty("services").EnumerateArray().Single(s => s.GetProperty("id").GetInt32() == Id(svc));

    private static int Level(JsonElement capacity, JsonElement svc) => Row(capacity, svc).GetProperty("level").GetInt32();

    [Fact]
    public async Task SCM_34_SCM_35_niveaux_de_preparation_et_indice_du_perimetre()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var url = $"/api/continuity/capacity?perimeter={site}";
        var article = await Json(await admin.PostAsJsonAsync("/api/knowledge", new
        {
            title = $"Reconstruire {tag}", description = "Procédure", articleType = "Solution", content = "1. Restaurer", keywords = "pra",
            perimeterId = site,
        }));

        // A, Élevée : un serveur sur sa carte, RTO 4 h et RPO 1 h, mais sans durée de reconstruction → niveau 2, qui nomme le CI.
        var srvA = await Ci(admin, $"srv-a-{tag}", site);
        var a = await Service(admin, $"A {tag}", "Élevée", site, 4, 1, srvA);
        // B, Moyenne : cartographié et cadré, durée et procédure, dans le RTO → niveau 3.
        var srvB = await Ci(admin, $"srv-b-{tag}", site);
        var b = await Service(admin, $"B {tag}", "Moyenne", site, 8, 2, srvB);
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(srvB)}/reconstruction", new { rebuildHours = 2, procedureArticleId = Id(article) }));
        // C, Faible : cartographié, sans RTO ni RPO cibles → niveau 1.
        var srvC = await Ci(admin, $"srv-c-{tag}", site);
        var c = await Service(admin, $"C {tag}", "Faible", site, null, null, srvC);

        var first = await Json(await manager.GetAsync(url));
        Assert.Equal(2, Level(first, a));
        Assert.Contains(Row(first, a).GetProperty("missing").EnumerateArray(), m => m.GetString()!.Contains($"{Ref(srvA)} srv-a-{tag}"));
        Assert.Equal(3, Level(first, b));
        Assert.Equal(1, Level(first, c));

        // La durée et la procédure saisies, dans le RTO : A passe au niveau 3 ; son serveur testé depuis moins de 12 mois, au niveau 4.
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(srvA)}/reconstruction", new { rebuildHours = 3, procedureArticleId = Id(article) }));
        Assert.Equal(3, Level(await Json(await manager.GetAsync(url)), a));
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(srvA)}/restoration-tests",
            new { testedOn = DateTime.UtcNow.Date.AddDays(-5), result = "Réussi" }));
        var capacity = await Json(await manager.GetAsync(url));
        Assert.Equal(4, Level(capacity, a));

        // Indice : 100 × (3 × 4 + 2 × 3 + 1 × 1) / (5 × 6) = 63,3 → 63 ; niveau moyen pondéré 19 / 6 = 3,2 ; Élevée seule : 80.
        Assert.Equal(3, capacity.GetProperty("services").GetArrayLength());
        Assert.Equal(63, capacity.GetProperty("index").GetInt32());
        Assert.Equal(3.2m, capacity.GetProperty("weightedLevel").GetDecimal());
        Assert.Equal(80, capacity.GetProperty("highIndex").GetInt32());
        var byLevel = capacity.GetProperty("byLevel").EnumerateArray().ToDictionary(l => l.GetProperty("level").GetInt32(), l => l.GetProperty("count").GetInt32());
        Assert.Equal(new[] { 0, 1, 0, 1, 1, 0 }, Enumerable.Range(0, 6).Select(l => byLevel[l]));

        // Un dépassement du RTO ramène au niveau 2 : la durée estimée de A (5 h) dépasse son RTO cible (4 h).
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(srvA)}/reconstruction", new { rebuildHours = 5, procedureArticleId = Id(article) }));
        Assert.Equal(2, Level(await Json(await manager.GetAsync(url)), a));
    }

    [Fact]
    public async Task SCM_35_sans_service_l_indice_est_sans_objet_et_le_poste_est_reserve_aux_gestionnaires()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (_, site, managerName) = await SiteAsync(tag);
        var empty = await Json(await api.Client("User", managerName).GetAsync($"/api/continuity/capacity?perimeter={site}"));
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("index").ValueKind);
        Assert.Equal(0, empty.GetProperty("services").GetArrayLength());

        // Un simple utilisateur n'a pas de poste de pilotage ; un gestionnaire ne lit pas un périmètre qu'il ne gère pas.
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", $"agent.{tag}").GetAsync("/api/continuity/capacity")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", managerName).GetAsync($"/api/continuity/capacity?perimeter={Perimeter.DefaultId}")).StatusCode);
    }

    [Fact]
    public async Task SCM_34_service_sans_CI_au_niveau_0_et_CI_d_un_autre_perimetre_compte_comme_les_autres()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName) = await SiteAsync(tag);
        var other = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Autre {tag}" })));
        var bare = await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title = $"Nu {tag}", status = "En service", criticality = "Moyenne", serviceHours = "24/7", perimeterId = site,
            ownerType = "User", ownerId = "svc.owner", ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
        }));
        // Le service du site repose sur un serveur d'un autre périmètre, sans durée : niveau 2, et le CI reste anonyme.
        var foreign = await Ci(admin, $"srv-autre-{tag}", other);
        var leaning = await Service(admin, $"Appui {tag}", "Faible", site, 4, 1, foreign);

        var capacity = await Json(await api.Client("User", managerName).GetAsync($"/api/continuity/capacity?perimeter={site}"));
        Assert.Equal(0, Level(capacity, bare));
        Assert.Equal(2, Level(capacity, leaning));
        var missing = Row(capacity, leaning).GetProperty("missing").EnumerateArray().Select(m => m.GetString()!).ToList();
        Assert.Contains(missing, m => m.Contains("CI d'un autre périmètre"));
        Assert.DoesNotContain(missing, m => m.Contains($"srv-autre-{tag}"));
    }

    [Fact]
    public async Task SCM_34_carte_tronquee_a_la_borne_exacte_plafonne_le_niveau_comme_la_carte_le_dit()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var url = $"/api/continuity/capacity?perimeter={site}";
        var article = await Json(await admin.PostAsJsonAsync("/api/knowledge", new
        {
            title = $"Reconstruire {tag}", description = "Procédure", articleType = "Solution", content = "1. Restaurer", keywords = "pra",
            perimeterId = site,
        }));

        // Un CI complet (durée, procédure) relié au service : sans troncature, rien ne manque au service pour le niveau 3.
        async Task AddCi(int n, JsonElement svc)
        {
            var ci = await Ci(admin, $"srv-{n}-{tag}", site);
            await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(ci)}/reconstruction", new { rebuildHours = 1, procedureArticleId = Id(article) }));
            await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(ci), toReference = Ref(svc) }));
        }

        // Juste sous la borne : 499 CI et le service font 500 nœuds, la carte est entière et le niveau n'est pas plafonné.
        var first = await Ci(admin, $"srv-0-{tag}", site);
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(first)}/reconstruction", new { rebuildHours = 1, procedureArticleId = Id(article) }));
        var svc = await Service(admin, $"Borne {tag}", "Élevée", site, 100, 1, first);
        for (var n = 1; n < CmdbMapMaxNodes - 1; n++) await AddCi(n, svc);
        var below = await Json(await admin.GetAsync($"/api/services/{Id(svc)}/map"));
        Assert.False(below.GetProperty("truncated").GetBoolean());
        Assert.Equal(3, Level(await Json(await manager.GetAsync(url)), svc));

        // À la borne exacte : 500 CI et le service font 501 nœuds. La carte se dit tronquée, le niveau est plafonné à 2 et le dit.
        await AddCi(CmdbMapMaxNodes - 1, svc);
        var at = await Json(await admin.GetAsync($"/api/services/{Id(svc)}/map"));
        Assert.True(at.GetProperty("truncated").GetBoolean());
        Assert.Equal(1, at.GetProperty("omitted").GetInt32());
        var capacity = await Json(await manager.GetAsync(url));
        Assert.Equal(2, Level(capacity, svc));
        Assert.Contains(Row(capacity, svc).GetProperty("missing").EnumerateArray(), m => m.GetString()!.Contains("Carte tronquée"));
    }

    [Fact]
    public async Task SCM_35_objectif_du_perimetre_fixe_par_son_gestionnaire_avec_son_ecart()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var url = $"/api/continuity/capacity?perimeter={site}";
        var targetUrl = $"/api/continuity/capacity/target?perimeter={site}";
        // Un service Élevée, cartographié, sans RTO ni RPO cibles : niveau 1, indice 100 × 3 / 15 = 20.
        var srv = await Ci(admin, $"srv-{tag}", site);
        await Service(admin, $"Paie {tag}", "Élevée", site, null, null, srv);
        var before = await Json(await manager.GetAsync(url));
        Assert.Equal(20, before.GetProperty("index").GetInt32());
        Assert.Equal(JsonValueKind.Null, before.GetProperty("target").ValueKind);

        // Le gestionnaire vise 60 dans 90 jours : l'écart est de −40, l'objectif n'est ni atteint ni en retard.
        var due = DateTime.UtcNow.Date.AddDays(90);
        var set = await Json(await manager.PutAsJsonAsync(targetUrl, new { index = 60, dueOn = due }));
        Assert.Equal(60, set.GetProperty("index").GetInt32());
        Assert.Equal(-40, set.GetProperty("gap").GetInt32());
        var read = (await Json(await manager.GetAsync(url))).GetProperty("target");
        Assert.Equal(60, read.GetProperty("index").GetInt32());
        Assert.Equal(due, read.GetProperty("dueOn").GetDateTime().Date);
        Assert.Equal(-40, read.GetProperty("gap").GetInt32());
        Assert.False(read.GetProperty("reached").GetBoolean());
        Assert.False(read.GetProperty("overdue").GetBoolean());
        Assert.False(string.IsNullOrEmpty(read.GetProperty("updatedBy").GetString()));

        // Un nouvel objectif remplace le précédent : visé à 15, il est atteint, avec 5 points d'avance ; une seule ligne en base.
        var lower = await Json(await admin.PutAsJsonAsync(targetUrl, new { index = 15, dueOn = due }));
        Assert.Equal(5, lower.GetProperty("gap").GetInt32());
        Assert.True(lower.GetProperty("reached").GetBoolean());
        await using (var db = api.Database())
            Assert.Equal(1, db.ReconstructionCapacityTargets.Count(t => t.PerimeterId == site));

        // L'objectif est celui d'un périmètre : la vue d'ensemble de l'Admin n'en porte pas.
        Assert.Equal(JsonValueKind.Null, (await Json(await admin.GetAsync("/api/continuity/capacity"))).GetProperty("target").ValueKind);

        // Retiré, il ne s'affiche plus ; le retirer deux fois ne casse rien.
        Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync(targetUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync(targetUrl)).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await Json(await manager.GetAsync(url))).GetProperty("target").ValueKind);
    }

    [Fact]
    public async Task SCM_35_objectif_refuse_hors_bornes_ou_hors_de_ses_perimetres_et_dit_en_retard_l_echeance_passee()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var targetUrl = $"/api/continuity/capacity/target?perimeter={site}";
        var due = DateTime.UtcNow.Date.AddDays(30);

        // Un indice de 1 à 100, une échéance, aujourd'hui au plus tôt, et un périmètre nommé.
        foreach (var body in new object[]
                 {
                     new { index = 0, dueOn = due }, new { index = 101, dueOn = due }, new { dueOn = due }, new { index = 50 },
                     new { index = 50, dueOn = DateTime.UtcNow.Date.AddDays(-2) },
                 })
            Assert.Equal(HttpStatusCode.BadRequest, (await manager.PutAsJsonAsync(targetUrl, body)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PutAsJsonAsync("/api/continuity/capacity/target", new { index = 50, dueOn = due })).StatusCode);

        // Réservé aux gestionnaires du périmètre : ni un simple utilisateur, ni le gestionnaire d'un autre ; périmètre inconnu : 404.
        var valid = new { index = 50, dueOn = due };
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", $"agent.{tag}").PutAsJsonAsync(targetUrl, valid)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await manager.PutAsJsonAsync($"/api/continuity/capacity/target?perimeter={Perimeter.DefaultId}", valid)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await manager.DeleteAsync($"/api/continuity/capacity/target?perimeter={Perimeter.DefaultId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/continuity/capacity/target?perimeter=2147483000", valid)).StatusCode);
        await using (var db = api.Database())
            Assert.False(db.ReconstructionCapacityTargets.Any(t => t.PerimeterId == site));

        // Aux bornes exactes : 1 et 100 sont admis, comme une échéance au jour même de l'organisation ; la veille est refusée.
        DateTime today;
        await using (var db = api.Database())
            today = OrganisationClock.TodayIn(await OrganisationClock.ZoneAsync(db), DateTime.UtcNow);
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.PutAsJsonAsync(targetUrl, new { index = 50, dueOn = today.AddDays(-1) })).StatusCode);
        Assert.Equal(1, (await Json(await manager.PutAsJsonAsync(targetUrl, new { index = 1, dueOn = today }))).GetProperty("index").GetInt32());
        var top = await Json(await manager.PutAsJsonAsync(targetUrl, new { index = 100, dueOn = today }));
        Assert.Equal(100, top.GetProperty("index").GetInt32());
        Assert.False(top.GetProperty("overdue").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync(targetUrl)).StatusCode);

        // Une échéance passée sans que l'indice y soit : l'objectif est dit en retard. Sans service, l'écart est sans objet.
        await using (var db = api.Database())
        {
            db.ReconstructionCapacityTargets.Add(new Tafarina.Api.Modules.ServiceContinuityManagement.ReconstructionCapacityTarget
            {
                PerimeterId = site, Index = 50, DueOn = DateTime.UtcNow.Date.AddDays(-10), UpdatedBy = managerName,
            });
            await db.SaveChangesAsync();
        }
        var late = (await Json(await manager.GetAsync($"/api/continuity/capacity?perimeter={site}"))).GetProperty("target");
        Assert.True(late.GetProperty("overdue").GetBoolean());
        Assert.False(late.GetProperty("reached").GetBoolean());
        Assert.Equal(JsonValueKind.Null, late.GetProperty("gap").ValueKind);
        Assert.Equal(managerName, late.GetProperty("updatedBy").GetString());
    }

    [Fact]
    public async Task SCM_31_tableau_par_service_filtre_par_criticite_et_niveau_et_export_CSV()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var url = $"/api/continuity/capacity/services?perimeter={site}";
        // A, Élevée, cartographié sans RTO ni RPO : niveau 1 ; B, Faible, au titre piégé, RTO et RPO fixés, serveur sans durée : niveau 2.
        var srvA = await Ci(admin, $"srv-a-{tag}", site);
        var a = await Service(admin, $"Paie {tag}", "Élevée", site, null, null, srvA);
        var srvB = await Ci(admin, $"srv-b-{tag}", site);
        var b = await Service(admin, $"=1+41;archives {tag}", "Faible", site, 8, 2, srvB);

        // Sans filtre : les deux, l'Élevée d'abord, chacune avec ce qui lui manque.
        var table = await Json(await manager.GetAsync(url));
        Assert.Equal(2, table.GetProperty("total").GetInt32());
        Assert.Equal(new[] { Id(a), Id(b) }, table.GetProperty("services").EnumerateArray().Select(Id));
        Assert.Contains(Row(table, b).GetProperty("missing").EnumerateArray(), m => m.GetString()!.Contains($"srv-b-{tag}"));

        // Filtres par criticité et par niveau, cumulables ; le total reste celui du champ.
        var high = await Json(await manager.GetAsync(url + "&criticality=Élevée"));
        Assert.Equal(new[] { Id(a) }, high.GetProperty("services").EnumerateArray().Select(Id));
        Assert.Equal(2, high.GetProperty("total").GetInt32());
        Assert.Equal(new[] { Id(b) }, (await Json(await manager.GetAsync(url + "&level=2"))).GetProperty("services").EnumerateArray().Select(Id));
        Assert.Equal(0, (await Json(await manager.GetAsync(url + "&criticality=Élevée&level=2"))).GetProperty("services").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.GetAsync(url + "&criticality=Vitale")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.GetAsync(url + "&level=6")).StatusCode);

        // Réservé aux gestionnaires, sur leurs périmètres.
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", $"agent.{tag}").GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await manager.GetAsync($"/api/continuity/capacity/services?perimeter={Perimeter.DefaultId}")).StatusCode);

        // Export CSV du tableau filtré, ouvert par Excel : en-tête, une ligne par service, un titre piégé reste du texte dans sa cellule.
        var csv = await manager.GetAsync(url + "&level=2&format=csv");
        Assert.Equal("text/csv", csv.Content.Headers.ContentType!.MediaType);
        var text = System.Text.Encoding.UTF8.GetString(await csv.Content.ReadAsByteArrayAsync()).TrimStart('\uFEFF');
        var lines = text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.StartsWith("Référence;Service;Criticité;Niveau;Nom du niveau;RTO cible (heures);RPO cible (heures);Durée estimée (heures);", lines[0]);
        Assert.StartsWith($"{Ref(b)};\"'=1+41;archives {tag}\";Faible;2;Cadré;8;2;;", lines[1]);
        Assert.Contains($"srv-b-{tag}", lines[1]);
    }

    [Fact]
    public async Task SCM_32_releve_hebdomadaire_fige_et_evolution_recalculee_depuis_les_releves()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var historyUrl = $"/api/continuity/capacity/history?perimeter={site}";
        // Un service Élevée, cartographié, sans RTO ni RPO cibles : niveau 1, indice 20.
        var svc = await Service(admin, $"Paie {tag}", "Élevée", site, null, null, await Ci(admin, $"srv-{tag}", site));
        Assert.Equal(0, (await Json(await manager.GetAsync(historyUrl))).GetProperty("weeks").GetArrayLength());

        // Relevé d'il y a vingt semaines, sans attendre un lundi : la semaine porte la date de son lundi.
        var today = DateTime.UtcNow.Date;
        var old = today.AddDays(-140);
        await using (var db = api.Database())
        {
            Assert.True(await CapacitySnapshots.TakeAsync(db, old, DateTime.UtcNow) >= 1);
            var line = db.ReconstructionCapacitySnapshots.Single(s => s.ServiceId == Id(svc));
            Assert.Equal(CapacitySnapshots.WeekOf(old), line.WeekOf);
            Assert.Equal(DayOfWeek.Monday, line.WeekOf.DayOfWeek);
            Assert.Equal((1, "Élevée", CapacitySnapshots.FormulaVersion), (line.Level, line.Criticality, line.FormulaVersion));
            Assert.Contains(site, line.Perimeters);
        }

        // RTO et RPO cibles fixés : le service passe au niveau 2. La semaine déjà relevée ne se relève pas et ne change pas.
        await Json(await admin.PutAsJsonAsync($"/api/services/{Id(svc)}", new
        {
            title = $"Paie {tag}", status = "En service", criticality = "Élevée", serviceHours = "24/7", perimeterId = site,
            ownerType = "User", ownerId = "svc.owner", ownerDisplayName = "Responsable", rtoHours = 8, rpoHours = 2,
        }));
        await using (var db = api.Database())
        {
            Assert.Equal(0, await CapacitySnapshots.TakeAsync(db, CapacitySnapshots.WeekOf(old).AddDays(3), DateTime.UtcNow));
            Assert.Equal(1, db.ReconstructionCapacitySnapshots.Single(s => s.ServiceId == Id(svc)).Level);
            Assert.True(await CapacitySnapshots.TakeAsync(db, today.AddDays(-7), DateTime.UtcNow) >= 1);
        }
        await Json(await manager.PutAsJsonAsync($"/api/continuity/capacity/target?perimeter={site}", new { index = 60, dueOn = today.AddDays(90) }));

        // L'évolution : deux semaines, indice 20 puis 40, recalculé depuis les relevés ; +20 face au relevé d'il y a plus de trois mois.
        var history = await Json(await manager.GetAsync(historyUrl));
        var weeks = history.GetProperty("weeks").EnumerateArray().ToList();
        Assert.Equal(new int?[] { 20, 40 }, weeks.Select(w => (int?)w.GetProperty("index").GetInt32()));
        Assert.Equal(new[] { 0, 0, 1, 0, 0, 0 }, weeks[1].GetProperty("byLevel").EnumerateArray().Select(n => n.GetInt32()));
        Assert.Equal(CapacitySnapshots.WeekOf(old), weeks[0].GetProperty("weekOf").GetDateTime().Date);
        Assert.Equal(20, history.GetProperty("comparison").GetProperty("gap").GetInt32());
        Assert.Equal(20, history.GetProperty("comparison").GetProperty("index").GetInt32());
        Assert.Equal(60, history.GetProperty("target").GetProperty("index").GetInt32());
        var story = history.GetProperty("services").EnumerateArray().Single();
        Assert.Equal(Id(svc), Id(story));
        Assert.Equal(new[] { 1, 2 }, story.GetProperty("levels").EnumerateArray().Select(n => n.GetInt32()));

        // Sur un mois, seul le dernier relevé : rien à comparer. Période hors bornes : 400 ; hors de ses périmètres : 403.
        var month = await Json(await manager.GetAsync(historyUrl + "&months=1"));
        Assert.Equal(1, month.GetProperty("weeks").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, month.GetProperty("comparison").ValueKind);
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.GetAsync(historyUrl + "&months=0")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", $"agent.{tag}").GetAsync(historyUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await manager.GetAsync($"/api/continuity/capacity/history?perimeter={Perimeter.DefaultId}")).StatusCode);
    }

    [Fact]
    public async Task SCM_30_l_indice_d_un_perimetre_a_cote_du_declare_est_celui_qu_on_lit_en_le_choisissant()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, _) = await SiteAsync(tag);
        var other = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Hébergeur {tag}" })));
        // Un service du site, porté par un CI de l'autre périmètre : il compte dans l'indice des deux (CAR-19).
        await Service(admin, $"Porté {tag}", "Élevée", site, null, null, await Ci(admin, $"srv-p-{tag}", other));

        var declared = (await Json(await admin.GetAsync("/api/continuity/capacity"))).GetProperty("declared").EnumerateArray()
            .ToDictionary(d => d.GetProperty("perimeterId").GetInt32(), d => d.GetProperty("index"));
        foreach (var perimeter in new[] { site, other })
        {
            var index = (await Json(await admin.GetAsync($"/api/continuity/capacity?perimeter={perimeter}"))).GetProperty("index").GetInt32();
            Assert.Equal(20, index);
            Assert.Equal(index, declared[perimeter].GetInt32());
        }
    }

    [Fact]
    public async Task SCM_36_priorites_avec_leur_gain_et_simulation_sans_rien_enregistrer()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var url = $"/api/continuity/capacity?perimeter={site}";
        var simulationUrl = $"/api/continuity/capacity/simulation?perimeter={site}";
        // A, Élevée, niveau 1 ; B, Moyenne, niveau 2 (serveur sans durée) ; C, Faible, sans CI, niveau 0 : indice 100 × (3 + 4) / 30 = 23.
        var a = await Service(admin, $"A {tag}", "Élevée", site, null, null, await Ci(admin, $"srv-a-{tag}", site));
        var b = await Service(admin, $"B {tag}", "Moyenne", site, 8, 2, await Ci(admin, $"srv-b-{tag}", site));
        var c = await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title = $"C {tag}", status = "En service", criticality = "Faible", serviceHours = "24/7", perimeterId = site,
            ownerType = "User", ownerId = "svc.owner", ownerDisplayName = "Responsable",
        }));
        await Json(await manager.PutAsJsonAsync($"/api/continuity/capacity/target?perimeter={site}", new { index = 60, dueOn = DateTime.UtcNow.Date.AddDays(90) }));

        // Les priorités : par criticité, chacune avec le gain d'indice de son prochain niveau (10, 6,7 et 3,3).
        var capacity = await Json(await manager.GetAsync(url));
        Assert.Equal(23, capacity.GetProperty("index").GetInt32());
        Assert.Equal(new[] { Id(a), Id(b), Id(c) }, capacity.GetProperty("services").EnumerateArray().Select(Id));
        Assert.Equal(new[] { 10m, 6.7m, 3.3m }, capacity.GetProperty("services").EnumerateArray().Select(s => s.GetProperty("nextLevelGain").GetDecimal()));

        // B porté au niveau 4 et C au niveau 1 : 100 × (3 + 8 + 1) / 30 = 40, soit 17 points de mieux, à 20 points de l'objectif.
        var simulation = await Json(await manager.PostAsJsonAsync(simulationUrl, new
        {
            levels = new[] { new { serviceId = Id(b), level = 4 }, new { serviceId = Id(c), level = 1 } },
        }));
        Assert.Equal(23, simulation.GetProperty("index").GetInt32());
        Assert.Equal(40, simulation.GetProperty("simulatedIndex").GetInt32());
        Assert.Equal(17, simulation.GetProperty("gain").GetInt32());
        // Aucun service de criticité Élevée simulé : leur indice ne bouge pas.
        Assert.Equal(20, simulation.GetProperty("simulatedHighIndex").GetInt32());
        Assert.Equal(-37, simulation.GetProperty("target").GetProperty("gap").GetInt32());
        Assert.Equal(-20, simulation.GetProperty("target").GetProperty("simulatedGap").GetInt32());
        Assert.Equal(new[] { 2, 0 }, simulation.GetProperty("services").EnumerateArray().Select(s => s.GetProperty("level").GetInt32()));

        // Rien n'est enregistré : la lecture suivante rend les mêmes niveaux et le même indice.
        var after = await Json(await manager.GetAsync(url));
        Assert.Equal(23, after.GetProperty("index").GetInt32());
        Assert.Equal(2, Level(after, b));

        // Refus : aucune ligne, niveau hors de 0 à 5, service en double, service hors du champ ; simple utilisateur.
        var other = await Service(admin, $"Ailleurs {tag}", "Faible", Perimeter.DefaultId, null, null, await Ci(admin, $"srv-x-{tag}", Perimeter.DefaultId));
        foreach (var body in new object[]
                 {
                     new { levels = Array.Empty<object>() }, new { levels = new[] { new { serviceId = Id(b), level = 6 } } },
                     new { levels = new[] { new { serviceId = Id(b), level = 3 }, new { serviceId = Id(b), level = 4 } } },
                     new { levels = new[] { new { serviceId = Id(other), level = 3 } } },
                 })
            Assert.Equal(HttpStatusCode.BadRequest, (await manager.PostAsJsonAsync(simulationUrl, body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", $"agent.{tag}").PostAsJsonAsync(simulationUrl,
            new { levels = new[] { new { serviceId = Id(b), level = 4 } } })).StatusCode);
    }
}

/// <summary>SCM-36 : les calculs du gain et de la simulation, sans base ni API, sur l'exemple de la référence.</summary>
public class ReconstructionCapacityCalculationTests
{
    [Fact]
    public void SCM_36_gain_du_prochain_niveau_et_indice_simule_sur_l_exemple_de_la_reference()
    {
        // A, Élevée, niveau 5 ; B, Moyenne, niveau 3 ; C, Faible, niveau 1 : indice 73 (SCM-35).
        static ServiceReadiness Svc(int id, string criticality, int level) => new(id, $"SVC-{id}", $"Service {id}", criticality, 1, 4, 1, null,
            level, ReconstructionCapacity.LevelNames[level], []);
        var rows = ReconstructionCapacity.WithGains([Svc(1, "Élevée", 5), Svc(2, "Moyenne", 3), Svc(3, "Faible", 1)]);
        Assert.Equal(73, ReconstructionCapacity.Index(rows));

        // Gain du prochain niveau : 100 × poids / (5 × 6), soit 6,7 pour B et 3,3 pour C ; A, au niveau 5, n'a pas de suivant.
        Assert.Equal(new decimal?[] { null, 6.7m, 3.3m }, rows.Select(r => r.NextLevelGain));

        // B simulé au niveau 4 : 100 × (15 + 8 + 1) / 30 = 80 ; les services d'origine ne changent pas.
        var simulated = ReconstructionCapacity.Simulate(rows, new Dictionary<int, int> { [2] = 4 });
        Assert.Equal(80, ReconstructionCapacity.Index(simulated));
        Assert.Equal("Testé", simulated[1].LevelName);
        Assert.Equal(3, rows[1].Level);
    }

    [Fact]
    public void SCM_32_la_semaine_d_un_jour_porte_la_date_de_son_lundi()
    {
        static DateTime Day(int d) => new(2026, 12, d, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal(Day(21), CapacitySnapshots.WeekOf(Day(21)));   // un lundi
        Assert.Equal(Day(21), CapacitySnapshots.WeekOf(Day(23)));   // le mercredi de la même semaine
        Assert.Equal(Day(21), CapacitySnapshots.WeekOf(Day(27)));   // son dimanche
        Assert.Equal(Day(28), CapacitySnapshots.WeekOf(Day(28)));   // le lundi suivant
    }
}

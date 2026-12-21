using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Tests;

/// <summary>
/// Gestion de la continuité des services, étapes 2a et 2b (F20) : registre et fiche des exercices de reprise et de crise,
/// services visés, participants, préparation et annulation (SCM-01 à SCM-04, SCM-09) ; plan d'exécution (SCM-12).
/// </summary>
[Collection("api-pratiques")]
public class ContinuityExercisesTests(ApiFixture api)
{
    private const string Url = "/api/continuity-exercises";

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Status(JsonElement e) => e.GetProperty("status").GetString()!;

    private static async Task<string> Refusal(HttpResponseMessage res, HttpStatusCode expected = HttpStatusCode.BadRequest)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == expected, $"HTTP {(int)res.StatusCode} au lieu de {(int)expected} : {body}");
        return body.Length == 0 ? "" : JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    /// <summary>Un site neuf, son gestionnaire, un second gestionnaire et un simple membre ; l'Admin y crée les services.</summary>
    private async Task<(HttpClient Admin, int Site, string Manager, string Second, string Member)> SiteAsync(string tag)
    {
        var admin = api.Client("Admin", $"admin.{tag}");
        var site = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" })));
        var (manager, second, member) = ($"gest.{tag}", $"chef.{tag}", $"membre.{tag}");
        await using var db = api.Database();
        foreach (var (who, role) in new[] { (manager, "Manager"), (second, "Manager"), (member, "User") })
            db.PerimeterAssignments.Add(new PerimeterAssignment
            {
                PerimeterId = site, PrincipalType = "User", PrincipalId = who, PrincipalDisplayName = who, Role = role,
            });
        await db.SaveChangesAsync();
        return (admin, site, manager, second, member);
    }

    private static async Task<JsonElement> Service(HttpClient admin, string title, int site, string status = "En service") =>
        await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title, status, criticality = "Élevée", serviceHours = "24/7", perimeterId = site,
            ownerType = "User", ownerId = "svc.owner", ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
        }));

    private static object Exercise(string title, int site, object? serviceIds = null, string type = "Reprise", string format = "Sur table",
        string? status = null, string? scenario = null, string? objectives = null, object? participants = null, string? cancellationReason = null,
        string? ownerId = null, DateTime? plannedOn = null) => new
        {
            title, type, format, scenarioKind = "Perte d'un site", plannedOn = plannedOn ?? DateTime.UtcNow.Date.AddDays(30), perimeterId = site,
            serviceIds, status, scenario, objectives, participants, cancellationReason,
            ownerType = ownerId is null ? null : "User", ownerId, ownerDisplayName = ownerId,
        };

    [Fact]
    public async Task SCM_01_SCM_03_registre_des_exercices_services_vises_et_visibilite_par_perimetre()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var svc = await Service(admin, $"Messagerie {tag}", site);
        var draft = await Service(admin, $"Projet {tag}", site, "En conception");

        // Une Reprise vise au moins un service, En service ; une activation réelle ne se planifie pas ; la date prévue est exigée.
        Assert.Contains("au moins un service", await Refusal(await manager.PostAsJsonAsync(Url, Exercise($"Reprise {tag}", site))));
        Assert.Contains("n'est pas En service", await Refusal(await manager.PostAsJsonAsync(Url, Exercise($"Reprise {tag}", site, new[] { Id(draft) }))));
        Assert.Contains("n'existe pas", await Refusal(await manager.PostAsJsonAsync(Url, Exercise($"Reprise {tag}", site, new[] { 2147483000 }))));
        Assert.Contains("incident majeur",
            await Refusal(await manager.PostAsJsonAsync(Url, Exercise($"Reprise {tag}", site, new[] { Id(svc) }, format: "Activation réelle"))));
        Assert.Contains("date prévue", await Refusal(await manager.PostAsJsonAsync(Url, new
        {
            title = $"Reprise {tag}", type = "Reprise", format = "Sur table", scenarioKind = "Autre", perimeterId = site, serviceIds = new[] { Id(svc) },
        })));

        // Créé par le gestionnaire : Planifié, référence EXE, lui pour organisateur, le service visé nommé.
        var created = await manager.PostAsJsonAsync(Url, Exercise($"Reprise {tag}", site, new[] { Id(svc), Id(svc) }, plannedOn: new DateTime(2031, 3, 10)));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var reprise = await Json(created);
        Assert.StartsWith("EXE-", reprise.GetProperty("reference").GetString());
        Assert.Equal("Planifié", Status(reprise));
        Assert.Equal(managerName, reprise.GetProperty("ownerId").GetString());
        Assert.Equal("User", reprise.GetProperty("ownerType").GetString());
        var aimed = reprise.GetProperty("services").EnumerateArray().Single();
        Assert.Equal((Id(svc), $"Messagerie {tag}", 4), (Id(aimed), aimed.GetProperty("title").GetString(), aimed.GetProperty("rtoHours").GetInt32()));
        // Une Crise peut ne viser aucun service.
        var crise = await Json(await manager.PostAsJsonAsync(Url, Exercise($"Crise {tag}", site, type: "Crise", plannedOn: new DateTime(2032, 6, 1))));
        Assert.Equal(0, crise.GetProperty("services").GetArrayLength());

        // Un simple membre du périmètre lit le registre et la fiche, sans créer ni modifier.
        var member = api.Client("User", memberName);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.PostAsJsonAsync(Url, Exercise($"Refusé {tag}", site, new[] { Id(svc) }))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await member.PutAsJsonAsync($"{Url}/{Id(reprise)}", Exercise($"Reprise {tag}", site, new[] { Id(svc) }))).StatusCode);
        var read = await Json(await member.GetAsync($"{Url}/{Id(reprise)}"));
        Assert.Equal(Id(svc), Id(read.GetProperty("services").EnumerateArray().Single()));

        // Filtres du registre : type, année de la date prévue, service visé, nature du scénario, format.
        async Task<List<int>> Ids(string query) =>
            (await Json(await member.GetAsync($"{Url}?perimeter={site}{query}"))).EnumerateArray().Select(Id).Order().ToList();
        Assert.Equal(new[] { Id(reprise), Id(crise) }.Order(), await Ids(""));
        Assert.Equal([Id(crise)], await Ids("&type=Crise"));
        Assert.Equal([Id(reprise)], await Ids("&year=2031"));
        Assert.Equal([Id(reprise)], await Ids($"&service={Id(svc)}"));
        Assert.Equal(2, (await Ids("&scenario=Perte d'un site&format=Sur table")).Count);
        Assert.Empty(await Ids("&format=Simulation"));

        // Hors du périmètre, l'exercice n'existe pas.
        var stranger = api.Client("User", $"ailleurs.{tag}");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Url}/{Id(reprise)}")).StatusCode);
        Assert.DoesNotContain(Id(reprise), (await Json(await stranger.GetAsync(Url))).EnumerateArray().Select(Id));
    }

    [Fact]
    public async Task SCM_02_SCM_04_preparation_participants_et_organisateur()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, secondName, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var svc = await Service(admin, $"Paie {tag}", site);
        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Reprise {tag}", site, new[] { Id(svc) }))));
        Task<HttpResponseMessage> Put(object body) => manager.PutAsJsonAsync($"{Url}/{id}", body);

        // Préparer exige le scénario, les objectifs et au moins un participant.
        Assert.Contains("scénario et les objectifs", await Refusal(await Put(Exercise($"Reprise {tag}", site, status: "Préparé"))));
        Assert.Contains("au moins un participant",
            await Refusal(await Put(Exercise($"Reprise {tag}", site, status: "Préparé", scenario: "Le site est perdu.", objectives: "Tenir le RTO."))));
        var people = new object[]
        {
            new { principalType = "User", principalId = memberName, principalDisplayName = "Membre" },
            new { principalType = "User", principalId = memberName.ToUpperInvariant() },   // le même, écrit autrement
            new { principalType = "Group", principalId = $"Astreinte {tag}" },
        };
        Assert.Contains("utilisateur ou un groupe", await Refusal(await Put(Exercise($"Reprise {tag}", site, participants: new[] { new { principalType = "User", principalId = " " } }))));
        var prepared = await Json(await Put(Exercise($"Reprise {tag}", site, status: "Préparé", scenario: "Le site est perdu.", objectives: "Tenir le RTO.", participants: people)));
        Assert.Equal("Préparé", Status(prepared));
        Assert.Equal("Le site est perdu.", prepared.GetProperty("scenario").GetString());
        Assert.Equal(new[] { $"Group:Astreinte {tag}", $"User:{memberName}" },
            prepared.GetProperty("participants").EnumerateArray().Select(p => $"{p.GetProperty("principalType").GetString()}:{p.GetProperty("principalId").GetString()}").Order());

        // Sans listes ni organisateur envoyés, rien ne bouge : services, participants et organisateur restent.
        var kept = await Json(await Put(Exercise($"Reprise {tag} bis", site, scenario: "Le site est perdu.", objectives: "Tenir le RTO.")));
        Assert.Equal((1, 2, managerName, "Préparé"), (kept.GetProperty("services").GetArrayLength(), kept.GetProperty("participants").GetArrayLength(),
            kept.GetProperty("ownerId").GetString(), Status(kept)));
        // Préparé, il garde son scénario ; une Reprise garde un service ; les autres étapes ont leurs propres actions.
        Assert.Contains("scénario et les objectifs", await Refusal(await Put(Exercise($"Reprise {tag}", site, objectives: "Tenir le RTO."))));
        Assert.Contains("au moins un service", await Refusal(await Put(Exercise($"Reprise {tag}", site, Array.Empty<int>(), scenario: "S", objectives: "O"))));
        foreach (var status in new[] { "En cours", "Réalisé" })
            Assert.Contains("ne se pose pas en modifiant la fiche",
                await Refusal(await Put(Exercise($"Reprise {tag}", site, status: status, scenario: "S", objectives: "O"))));
        // Clos ne suit pas Préparé : la transition elle-même est refusée.
        await Refusal(await Put(Exercise($"Reprise {tag}", site, status: "Clos", scenario: "S", objectives: "O")));

        // L'organisateur est gestionnaire du périmètre : un simple membre ne l'est pas, le second gestionnaire si.
        Assert.Contains("doit être gestionnaire", await Refusal(await Put(Exercise($"Reprise {tag}", site, scenario: "S", objectives: "O", ownerId: memberName))));
        var handed = await Json(await Put(Exercise($"Reprise {tag}", site, scenario: "S", objectives: "O", ownerId: secondName)));
        Assert.Equal(secondName, handed.GetProperty("ownerId").GetString());
        // La fiche relue porte tout : services, participants, organisateur.
        var read = await Json(await api.Client("User", secondName).GetAsync($"{Url}/{id}"));
        Assert.Equal((1, 2, secondName), (read.GetProperty("services").GetArrayLength(), read.GetProperty("participants").GetArrayLength(),
            read.GetProperty("ownerId").GetString()));
    }

    [Fact]
    public async Task SCM_09_annulation_avec_motif_puis_exercice_fige_et_suppression_par_l_Admin()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, _) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Crise {tag}", site, type: "Crise"))));

        Assert.Contains("motif", await Refusal(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Crise {tag}", site, type: "Crise", status: "Annulé"))));
        var cancelled = await Json(await manager.PutAsJsonAsync($"{Url}/{id}",
            Exercise($"Crise {tag}", site, type: "Crise", status: "Annulé", cancellationReason: "Salle indisponible.")));
        Assert.Equal(("Annulé", "Salle indisponible."), (Status(cancelled), cancelled.GetProperty("cancellationReason").GetString()));
        // Il reste au registre, et ne se modifie plus : un exercice à refaire est un nouvel exercice.
        Assert.Contains(id, (await Json(await manager.GetAsync($"{Url}?perimeter={site}&status=Annulé"))).EnumerateArray().Select(Id));
        Assert.Contains("ne se modifie plus", await Refusal(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Crise {tag} bis", site, type: "Crise"))));

        // Supprimer revient à l'Admin ; participants et services visés partent avec l'exercice.
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.DeleteAsync($"{Url}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{Url}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await manager.GetAsync($"{Url}/{id}")).StatusCode);
    }

    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    private static async Task<JsonElement> Ci(HttpClient admin, string title, int site) =>
        await Json(await admin.PostAsJsonAsync("/api/configuration-items", new
        {
            title, ciType = "Serveur", environment = "Production", status = "En service", perimeterId = site,
            ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Propriétaire",
        }));

    private static async Task Hosts(HttpClient admin, JsonElement below, JsonElement above) =>
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(below)}/relations", new { type = "Héberge", targetReference = Ref(above) }));

    private static async Task Supports(HttpClient admin, JsonElement ci, JsonElement service) =>
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(ci), toReference = Ref(service) }));

    [Fact]
    public async Task SCM_12_plan_d_execution_dresse_depuis_les_cartes_des_services_vises()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var other = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Hébergeur {tag}" })));
        // Deux services partagent un serveur physique, tenu par un autre périmètre : A (Élevée) ← appli A ← VM ← hôte ; B (Faible) ← appli B ← hôte.
        var host = await Ci(admin, $"hote-{tag}", other);
        var vm = await Ci(admin, $"vm-{tag}", site);
        var appA = await Ci(admin, $"appli-a-{tag}", site);
        var appB = await Ci(admin, $"appli-b-{tag}", site);
        await Hosts(admin, host, vm); await Hosts(admin, vm, appA); await Hosts(admin, host, appB);
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(vm)}/reconstruction", new { rebuildHours = 2, recoverySite = "Salle B" }));
        var a = await Service(admin, $"A {tag}", site);
        var b = await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title = $"B {tag}", status = "En service", criticality = "Faible", serviceHours = "24/7", perimeterId = site,
            ownerType = "User", ownerId = "svc.owner", ownerDisplayName = "Responsable", rtoHours = 8, rpoHours = 2,
        }));
        await Supports(admin, appA, a); await Supports(admin, appB, b);

        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(a), Id(b) }, format: "Simulation"))));
        var planUrl = $"{Url}/{id}/plan";
        object Ready(object? serviceIds = null, string? status = null) => Exercise($"Simulation {tag}", site, serviceIds, format: "Simulation", status: status,
            scenario: "Le site est perdu.", objectives: "Tenir le RTO.", participants: new[] { new { principalType = "User", principalId = memberName } });
        // Une Reprise mesurée ne se prépare qu'avec son plan ; seul l'organisateur ou un gestionnaire le dresse.
        Assert.Contains("Dresser le plan", await Refusal(await manager.PutAsJsonAsync($"{Url}/{id}", Ready(status: "Préparé"))));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", memberName).PostAsync(planUrl, null)).StatusCode);

        // Le serveur partagé n'a qu'une étape, en vague 1 ; en vague 2, la VM du service Élevée passe avant l'application du service Faible.
        var plan = await Json(await manager.PostAsync(planUrl, null));
        var steps = plan.GetProperty("steps").EnumerateArray().ToList();
        static string Title(JsonElement s) => s.GetProperty("title").GetString()!;
        static int Wave(JsonElement s) => s.GetProperty("wave").GetInt32();
        Assert.Equal(3, plan.GetProperty("waves").GetInt32());
        Assert.Equal(new[] { 1, 2, 2, 3 }, steps.Select(Wave));
        // Le gestionnaire du site ne voit pas le périmètre de l'hôte : son étape figure sans être décrite (CAR-08).
        Assert.Equal(("CI d'un autre périmètre", true), (Title(steps[0]), steps[0].GetProperty("hidden").GetBoolean()));
        Assert.Equal(new[] { Id(a), Id(b) }.Order(), steps[0].GetProperty("serviceIds").EnumerateArray().Select(x => x.GetInt32()).Order());
        Assert.EndsWith($"vm-{tag}", Title(steps[1]));
        Assert.EndsWith($"appli-b-{tag}", Title(steps[2]));
        Assert.EndsWith($"appli-a-{tag}", Title(steps[3]));
        // La durée prévue et le site de secours viennent de la fiche de reconstruction.
        Assert.Equal((2m, "Salle B", "À faire"), (steps[1].GetProperty("plannedHours").GetDecimal(), steps[1].GetProperty("recoverySite").GetString(),
            steps[1].GetProperty("status").GetString()));
        // L'Admin, lui, lit le nom de l'hôte.
        var seen = (await Json(await admin.GetAsync(planUrl))).GetProperty("steps").EnumerateArray().First();
        Assert.EndsWith($"hote-{tag}", Title(seen));

        // Un intervenant par étape ; une étape s'écarte du champ avec un motif ; une action libre s'ajoute après les CI de sa vague.
        var (vmStep, appBStep) = (Id(steps[1]), Id(steps[2]));
        var assigned = await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{vmStep}", new { assigneeId = memberName, assigneeDisplayName = "Membre" }));
        Assert.Equal(memberName, assigned.GetProperty("assigneeId").GetString());
        Assert.Contains("motif", await Refusal(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{appBStep}", new { excluded = true })));
        var excluded = await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{appBStep}", new { excluded = true, exclusionReason = "Hors du scénario." }));
        Assert.Equal("Sans objet", excluded.GetProperty("status").GetString());
        var free = await Json(await manager.PostAsJsonAsync($"{Url}/{id}/steps", new { title = "Prévenir les métiers", wave = 1, plannedHours = 0.5 }));
        Assert.True(free.GetProperty("free").GetBoolean());
        Assert.Contains("Nommer l'action", await Refusal(await manager.PostAsJsonAsync($"{Url}/{id}/steps", new { title = " " })));
        // Une étape de CI vient de la cartographie : ni renommée, ni retirée.
        Assert.Contains("cartographie", await Refusal(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{vmStep}", new { title = "Autre" })));
        Assert.Contains("s'écarte du champ", await Refusal(await manager.DeleteAsync($"{Url}/{id}/steps/{vmStep}")));

        // Redressé, le plan garde l'intervenant, l'étape écartée et l'action libre.
        var again = (await Json(await manager.PostAsync(planUrl, null))).GetProperty("steps").EnumerateArray().ToList();
        Assert.Equal(new[] { 1, 1, 2, 2, 3 }, again.Select(Wave));
        Assert.Equal("Prévenir les métiers", Title(again[1]));
        Assert.Equal(memberName, again.Single(s => Id(s) == vmStep).GetProperty("assigneeId").GetString());
        Assert.Equal("Hors du scénario.", again.Single(s => Id(s) == appBStep).GetProperty("exclusionReason").GetString());

        // Le service B quitte l'exercice : le plan se redresse de lui-même, sans son application ; l'exercice se prépare.
        var prepared = await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Ready(new[] { Id(a) }, "Préparé")));
        Assert.Equal("Préparé", Status(prepared));
        var after = (await Json(await manager.GetAsync(planUrl))).GetProperty("steps").EnumerateArray().ToList();
        Assert.Equal(4, after.Count);
        Assert.DoesNotContain(after, s => Id(s) == appBStep);
        // Sorti du plan, l'hôte ne sert plus que A.
        Assert.Equal(new[] { Id(a) }, after[0].GetProperty("serviceIds").EnumerateArray().Select(x => x.GetInt32()));

        // La feuille de conduite s'exporte ; un simple membre du périmètre la lit, comme le plan.
        var member = api.Client("User", memberName);
        var csv = await member.GetAsync(planUrl + "?format=csv");
        Assert.Equal("text/csv", csv.Content.Headers.ContentType!.MediaType);
        var lines = System.Text.Encoding.UTF8.GetString(await csv.Content.ReadAsByteArrayAsync()).TrimStart('\uFEFF').Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.StartsWith("Feuille de conduite;EXE-", lines[0]);
        Assert.Equal("Vague;Étape;Durée prévue (heures);Procédure;Site de secours;Intervenant;Statut;Motif", lines[1]);
        Assert.Equal("1;Prévenir les métiers;0,5;;;;À faire;", lines[3]);
        Assert.Contains(";2;;Salle B;Membre;À faire;", lines[4]);
        Assert.Equal(6, lines.Length);
        Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync($"{Url}/{id}/steps/{Id(free)}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client("User", $"ailleurs.{tag}").GetAsync(planUrl)).StatusCode);

        // Un exercice Sur table n'a pas de plan d'exécution.
        var table = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Sur table {tag}", site, new[] { Id(a) }))));
        Assert.Contains("format mesuré", await Refusal(await manager.PostAsync($"{Url}/{table}/plan", null)));
    }
}

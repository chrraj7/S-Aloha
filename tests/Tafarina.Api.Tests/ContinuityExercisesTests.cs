using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ComplianceAssessment;
using Tafarina.Api.Modules.ServiceContinuityManagement;
using Tafarina.Api.Modules.ServiceLevelManagement;

namespace Tafarina.Api.Tests;

/// <summary>
/// Gestion de la continuité des services, étapes 2a à 2d et 3c (F20) : registre et fiche des exercices de reprise et de crise,
/// services visés, participants, préparation et annulation (SCM-01 à SCM-04, SCM-09) ; plan d'exécution (SCM-12) ; réalisation sans conduite et tests de
/// restauration (SCM-05, SCM-06) ; constats, suites et clôture (SCM-07, SCM-08) ;
/// programme annuel (SCM-10) ; conduite en direct : départ, étapes, journal (SCM-13, SCM-15),
/// reprise des services, fin de l'opération et saisie après coup (SCM-14, SCM-17, SCM-18), activation réelle (SCM-16).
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

        // SCM-11 : le registre s'exporte en CSV, avec les mêmes filtres ; chacun n'y lit que ce qu'il voit.
        var export = await member.GetAsync($"{Url}/export?perimeter={site}&type=Reprise");
        Assert.Equal("text/csv", export.Content.Headers.ContentType!.MediaType);
        var exported = System.Text.Encoding.UTF8.GetString(await export.Content.ReadAsByteArrayAsync()).TrimStart('\uFEFF').Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, exported.Length);
        Assert.StartsWith("Référence;Titre;Type;Format;Nature du scénario;Statut;Date prévue;Réalisé le;", exported[0]);
        Assert.Contains($";Reprise {tag};Reprise;Sur table;Perte d'un site;Planifié;10/03/2031;;;;", exported[1]);
        Assert.EndsWith($";Messagerie {tag};", exported[1]);
        var foreign = System.Text.Encoding.UTF8.GetString(await (await api.Client("User", $"ailleurs.{tag}").GetAsync($"{Url}/export")).Content.ReadAsByteArrayAsync());
        Assert.DoesNotContain($"Reprise {tag}", foreign);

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
    public async Task SCM_02_annuaire_injoignable_un_exercice_prevu_refuse_l_organisateur_une_activation_reelle_l_accepte()
    {
        // Décision du mainteneur du 2027-01-02 : un exercice prévu attend le retour de l'annuaire ; une crise n'attend pas (INC-13).
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, _) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var mail = await Service(admin, $"Messagerie {tag}", site);
        var down = $"annuaire.hs.{tag}";

        Assert.Contains("Annuaire injoignable",
            await Refusal(await manager.PostAsJsonAsync(Url, Exercise($"Reprise {tag}", site, new[] { Id(mail) }, ownerId: down)), HttpStatusCode.ServiceUnavailable));
        var planned = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Reprise {tag}", site, new[] { Id(mail) }))));
        Assert.Contains("Annuaire injoignable",
            await Refusal(await manager.PutAsJsonAsync($"{Url}/{planned}", Exercise($"Reprise {tag}", site, ownerId: down)), HttpStatusCode.ServiceUnavailable));
        Assert.Equal(managerName, (await Json(await manager.GetAsync($"{Url}/{planned}"))).GetProperty("ownerId").GetString());

        var incident = await Json(await manager.PostAsJsonAsync("/api/incidents", new
        {
            title = $"Messagerie arrêtée {tag}", description = "d", impact = "Élevé", urgency = "Élevée", category = "", affectedService = "", isMajor = true,
            perimeterId = site, serviceId = Id(mail), ownerType = "User", ownerId = managerName, ownerDisplayName = managerName,
        }));
        var opened = await Json(await manager.PostAsJsonAsync($"/api/incidents/{Id(incident)}/activation", new { }));
        var handed = await Json(await manager.PutAsJsonAsync($"{Url}/{Id(opened)}", new
        {
            title = opened.GetProperty("title").GetString(), type = "Reprise", format = "Activation réelle", scenarioKind = "Autre", perimeterId = site,
            scenario = opened.GetProperty("scenario").GetString(), objectives = opened.GetProperty("objectives").GetString(),
            ownerType = "User", ownerId = down, ownerDisplayName = down,
        }));
        Assert.Equal(down, handed.GetProperty("ownerId").GetString());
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

    /// <summary>SCM-04 : le corps d'une réalisation sans conduite, complété de la présence de chaque participant.</summary>
    private static async Task<System.Text.Json.Nodes.JsonObject> WithPresences(HttpClient client, int id, object body)
    {
        var exercise = await Json(await client.GetAsync($"{Url}/{id}"));
        var node = JsonSerializer.SerializeToNode(body)!.AsObject();
        node["presences"] = new System.Text.Json.Nodes.JsonArray(exercise.GetProperty("participants").EnumerateArray().Select(p => (System.Text.Json.Nodes.JsonNode)new System.Text.Json.Nodes.JsonObject
        {
            ["principalType"] = p.GetProperty("principalType").GetString(), ["principalId"] = p.GetProperty("principalId").GetString(), ["present"] = true,
        }).ToArray());
        return node;
    }

    /// <summary>SCM-04 : le corps d'une fin d'opération, chaque participant de l'exercice noté présent.</summary>
    private static async Task<object> Finishing(HttpClient client, int id, string result)
    {
        var exercise = await Json(await client.GetAsync($"{Url}/{id}"));
        return new
        {
            result,
            presences = exercise.GetProperty("participants").EnumerateArray()
                .Select(p => new { principalType = p.GetProperty("principalType").GetString(), principalId = p.GetProperty("principalId").GetString(), present = true }).ToArray(),
        };
    }

    /// <summary>Le jour de l'organisation (ORG-12) : la réalisation se date sur lui.</summary>
    private async Task<DateTime> TodayAsync()
    {
        await using var db = api.Database();
        return Tafarina.Api.Core.Organisation.OrganisationClock.TodayIn(await Tafarina.Api.Core.Organisation.OrganisationClock.ZoneAsync(db), DateTime.UtcNow);
    }

    [Fact]
    public async Task SCM_42_le_dossier_hors_ligne_lit_la_CMDB_une_fois_pour_tous_les_services()
    {
        // #1014 : le plan de chaque service relisait le graphe, les CI et les procédures, une lecture de la CMDB par service.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, _) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var (app, host) = (await Ci(admin, $"app-{tag}", site), await Ci(admin, $"srv-{tag}", site));
        await Hosts(admin, host, app);
        await Supports(admin, app, await Service(admin, $"Paie {tag} 00", site));
        var url = $"/api/continuity/offline-kit?perimeter={site}&format=json";
        using var sql = new ResilienceTests.SqlCounter(api);
        await Json(await manager.PostAsync(url, null));
        var before = sql.Take();

        // Vingt services de plus, appuyés sur la même application : même plan pour chacun.
        for (var i = 1; i <= 20; i++) await Supports(admin, app, await Service(admin, $"Paie {tag} {i:00}", site));
        sql.Take();
        var kit = await Json(await manager.PostAsync(url, null));
        var after = sql.Take();

        Assert.True(after - before < 20, $"{before} commandes SQL avant, {after} avec vingt services de plus : la CMDB est relue par service.");
        var services = kit.GetProperty("services").EnumerateArray().ToList();
        Assert.Equal(21, services.Count);
        Assert.All(services, s => Assert.Equal(new[] { (Ref(host), 1), (Ref(app), 2) },
            s.GetProperty("items").EnumerateArray().Select(i => (i.GetProperty("reference").GetString()!, i.GetProperty("wave").GetInt32()))));
    }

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

    [Fact]
    public async Task SCM_05_realisation_sans_conduite_d_un_exercice_sur_table_sans_aucune_mesure()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var srv = await Ci(admin, $"srv-{tag}", site);
        var svc = await Service(admin, $"Paie {tag}", site);
        await Supports(admin, srv, svc);
        var people = new[] { new { principalType = "User", principalId = memberName }, new { principalType = "User", principalId = $"absent.{tag}" } };
        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Sur table {tag}", site, new[] { Id(svc) }))));
        var url = $"{Url}/{id}/realization";
        var today = await TodayAsync();
        object Done(object? services = null, DateTime? on = null, decimal? hours = 2.5m, string? result = "Partiellement atteint", object? presences = null) =>
            new { performedOn = on ?? today, durationHours = hours, result, services, presences };

        // Planifié, il ne se réalise pas : il se prépare d'abord.
        Assert.Contains("exercice Préparé", await Refusal(await manager.PostAsJsonAsync(url, Done())));
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}",
            Exercise($"Sur table {tag}", site, status: "Préparé", scenario: "Le site est perdu.", objectives: "Dérouler le plan.", participants: people)));

        // Rien n'est exécuté Sur table : une mesure est refusée ; la date, la durée et le résultat sont exigés.
        Assert.Contains("rien n'y est exécuté",
            await Refusal(await manager.PostAsJsonAsync(url, Done(new[] { new { serviceId = Id(svc), recoveryHours = 3.5, dataLossHours = 0.0 } }))));
        Assert.Contains("futur", await Refusal(await manager.PostAsJsonAsync(url, Done(on: today.AddDays(3)))));
        Assert.Contains("précéder la création", await Refusal(await manager.PostAsJsonAsync(url, Done(on: today.AddDays(-30)))));
        Assert.Contains("durée", await Refusal(await manager.PostAsJsonAsync(url, Done(hours: 0))));
        Assert.Contains("Résultat invalide", await Refusal(await manager.PostAsJsonAsync(url, Done(result: "Bien"))));
        Assert.Contains("pas participant",
            await Refusal(await manager.PostAsJsonAsync(url, Done(presences: new[] { new { principalType = "User", principalId = "inconnu", present = true } }))));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", memberName).PostAsJsonAsync(url, Done())).StatusCode);

        // SCM-04 : la présence de chaque participant est exigée ; il en manque une, la réalisation est refusée.
        Assert.Contains("Noter la présence de chaque participant pour enregistrer la réalisation", await Refusal(await manager.PostAsJsonAsync(url,
            Done(presences: new[] { new { principalType = "User", principalId = memberName, present = true } }))));
        // Sans mesure, la réalisation passe : Réalisé, présences notées, aucun test de restauration.
        var done = (await Json(await manager.PostAsJsonAsync(url, Done(presences: new[]
        {
            new { principalType = "User", principalId = memberName, present = true }, new { principalType = "User", principalId = $"absent.{tag}", present = false },
        })))).GetProperty("exercise");
        Assert.Equal(("Réalisé", "Partiellement atteint", 2.5m), (Status(done), done.GetProperty("result").GetString(), done.GetProperty("durationHours").GetDecimal()));
        Assert.Equal(today, done.GetProperty("performedOn").GetDateTime().Date);
        Assert.Equal(new bool?[] { false, true },
            done.GetProperty("participants").EnumerateArray().OrderBy(p => p.GetProperty("principalId").GetString()).Select(p => (bool?)p.GetProperty("present").GetBoolean()));
        await using (var db = api.Database())
            Assert.False(db.RestorationTests.Any(t => t.ConfigurationItemId == Id(srv)));
        // SCM-04 : notée, une présence ne se corrige plus, sauf par l'Admin, avec un motif, tracé au journal d'audit.
        object Correction(string? reason) => new { reason, presences = new[] { new { principalType = "User", principalId = $"absent.{tag}", present = true } } };
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.PutAsJsonAsync($"{Url}/{id}/presences", Correction("Arrivé en retard."))).StatusCode);
        Assert.Contains("motif", await Refusal(await admin.PutAsJsonAsync($"{Url}/{id}/presences", Correction(" "))));
        var corrected = await Json(await admin.PutAsJsonAsync($"{Url}/{id}/presences", Correction("Arrivé en retard, noté absent à tort.")));
        Assert.All(corrected.GetProperty("participants").EnumerateArray(), p => Assert.True(p.GetProperty("present").GetBoolean()));
        Assert.Contains("Aucune présence ne change", await Refusal(await admin.PutAsJsonAsync($"{Url}/{id}/presences", Correction("Encore."))));
        await using (var db = api.Database())
            Assert.True(await db.AuditEntries.AnyAsync(x => x.EntityType == "exercise" && x.EntityId == id && x.OldValue == "Absent" && x.NewValue == "Présent"
                && x.Reason == "Arrivé en retard, noté absent à tort."));
        // Réalisé, il ne se réalise pas deux fois, et sa fiche relue le dit.
        Assert.Contains("celui-ci est « Réalisé »", await Refusal(await manager.PostAsJsonAsync(url, Done())));
        Assert.Equal("Réalisé", Status(await Json(await manager.GetAsync($"{Url}/{id}"))));
    }

    [Fact]
    public async Task SCM_12_SCM_04_demarre_un_exercice_garde_type_format_services_et_participants_notes()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var (paie, rh) = (Id(await Service(admin, $"Paie {tag}", site)), Id(await Service(admin, $"RH {tag}", site)));
        var people = new[] { new { principalType = "User", principalId = memberName }, new { principalType = "User", principalId = $"absent.{tag}" } };
        object Sheet(string type = "Reprise", string format = "Sur table", int[]? services = null, object? participants = null, string objectives = "Dérouler le plan.") =>
            Exercise($"Exercice {tag}", site, services ?? new[] { paie }, type: type, format: format, scenario: "Le site est perdu.", objectives: objectives,
                participants: participants);
        async Task<int> PreparedAsync()
        {
            var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Exercice {tag}", site, new[] { paie }))));
            await Json(await manager.PutAsJsonAsync($"{Url}/{id}",
                Exercise($"Exercice {tag}", site, new[] { paie }, status: "Préparé", scenario: "Le site est perdu.", objectives: "Dérouler le plan.", participants: people)));
            return id;
        }

        // Préparé, tout se change encore : le type, les services visés.
        var prepared = await PreparedAsync();
        await Json(await manager.PutAsJsonAsync($"{Url}/{prepared}", Sheet(type: "Crise", services: new[] { paie, rh })));

        // En cours : le type, le format et les services visés sont figés (SCM-12).
        var running = await PreparedAsync();
        await Json(await manager.PostAsync($"{Url}/{running}/start", null));
        Assert.Contains("garde son type et son format", await Refusal(await manager.PutAsJsonAsync($"{Url}/{running}", Sheet(format: "Simulation"))));
        Assert.Contains("garde son type et son format", await Refusal(await manager.PutAsJsonAsync($"{Url}/{running}", Sheet(type: "Crise"))));
        Assert.Contains("garde ses services visés", await Refusal(await manager.PutAsJsonAsync($"{Url}/{running}", Sheet(services: new[] { paie, rh }))));
        // Témoin : le reste de la fiche s'écrit encore, services renvoyés tels quels.
        Assert.Equal("Tenir le RTO.", (await Json(await manager.PutAsJsonAsync($"{Url}/{running}", Sheet(objectives: "Tenir le RTO."))))
            .GetProperty("objectives").GetString());

        // Réalisé : de même, et un participant dont la présence est notée ne se retire plus (SCM-04).
        var done = await PreparedAsync();
        await Json(await manager.PostAsJsonAsync($"{Url}/{done}/realization", new
        {
            performedOn = await TodayAsync(), durationHours = 2m, result = "Atteint",
            presences = new[] { new { principalType = "User", principalId = memberName, present = true }, new { principalType = "User", principalId = $"absent.{tag}", present = false } },
        }));
        Assert.Contains("garde son type et son format", await Refusal(await manager.PutAsJsonAsync($"{Url}/{done}", Sheet(format: "Simulation"))));
        Assert.Contains("garde ses services visés", await Refusal(await manager.PutAsJsonAsync($"{Url}/{done}", Sheet(services: new[] { rh }))));
        Assert.Contains("est notée : il reste participant", await Refusal(await manager.PutAsJsonAsync($"{Url}/{done}", Sheet(participants: new[] { people[0] }))));
        var read = await Json(await manager.GetAsync($"{Url}/{done}"));
        Assert.Equal(("Sur table", 1, 2), (read.GetProperty("format").GetString(), read.GetProperty("services").GetArrayLength(), read.GetProperty("participants").GetArrayLength()));
        Assert.Contains(read.GetProperty("participants").EnumerateArray(), p => p.GetProperty("present").ValueKind == JsonValueKind.False);
    }

    [Fact]
    public async Task SCM_06_la_realisation_d_une_reprise_mesuree_enregistre_les_tests_de_restauration()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var other = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Hébergeur {tag}" })));
        // Portail ← VM ← hôte ; l'hôte est d'un périmètre que l'organisateur ne gère pas.
        var host = await Ci(admin, $"hote-{tag}", other);
        var vm = await Ci(admin, $"vm-{tag}", site);
        var portal = await Ci(admin, $"portail-{tag}", site);
        await Hosts(admin, host, vm); await Hosts(admin, vm, portal);
        var svc = await Service(admin, $"Sinistres {tag}", site);
        await Supports(admin, portal, svc);

        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(svc) }, format: "Simulation"))));
        var steps = (await Json(await manager.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().Select(Id).ToList();   // hôte, VM, portail
        var prepared = await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag}", site, format: "Simulation", status: "Préparé",
            scenario: "Le site est perdu.", objectives: "Tenir le RTO.", participants: new[] { new { principalType = "User", principalId = memberName } })));
        var url = $"{Url}/{id}/realization";
        var day = await TodayAsync();
        object Done(object? services, object? outcomes) => new { performedOn = day, durationHours = 6, result = "Atteint", services, steps = outcomes };
        var measure = new[] { new { serviceId = Id(svc), recoveryHours = 3.5, dataLossHours = 0.5 } };
        object[] Outcomes(params string[] o) => o.Select((outcome, n) => (object)new { stepId = steps[n], outcome }).ToArray();

        // À un format mesuré : la mesure de chaque service visé et l'issue de chaque étape sont exigées.
        Assert.Contains($"service {prepared.GetProperty("services")[0].GetProperty("reference").GetString()}",
            await Refusal(await manager.PostAsJsonAsync(url, Done(null, Outcomes("Faite", "En échec", "Faite")))));
        Assert.Contains("Donner l'issue de l'étape", await Refusal(await manager.PostAsJsonAsync(url, Done(measure, Outcomes("Faite", "En échec")))));
        Assert.Contains("Donner l'issue de l'étape", await Refusal(await manager.PostAsJsonAsync(url, Done(measure, Outcomes("Faite", "En cours", "Faite")))));

        // Hôte Faite, VM En échec, portail Faite : la réalisation passe et les mesures s'inscrivent.
        var done = await Json(await manager.PostAsJsonAsync(url, await WithPresences(manager, id, Done(measure, Outcomes("Faite", "En échec", "Faite")))));
        var aimed = done.GetProperty("exercise").GetProperty("services")[0];
        Assert.Equal((3.5m, 0.5m), (aimed.GetProperty("recoveryHours").GetDecimal(), aimed.GetProperty("dataLossHours").GetDecimal()));
        var after = done.GetProperty("steps").EnumerateArray().ToList();
        Assert.Equal(new[] { "Faite", "En échec", "Faite" }, after.Select(s => s.GetProperty("status").GetString()));
        // L'hôte est d'un périmètre que l'organisateur ne gère pas : son test n'est pas enregistré, et l'étape le dit.
        Assert.Equal(new bool?[] { false, true, true }, after.Select(s => (bool?)s.GetProperty("testRecorded").GetBoolean()));

        await using var db = api.Database();
        var reference = done.GetProperty("exercise").GetProperty("reference").GetString()!;
        Assert.False(db.RestorationTests.Any(t => t.ConfigurationItemId == Id(host)));
        var portalTest = db.RestorationTests.Single(t => t.ConfigurationItemId == Id(portal));
        Assert.Equal(("Réussi", day, managerName), (portalTest.Result, portalTest.TestedOn, portalTest.RecordedBy));
        Assert.Contains(reference, portalTest.Comment);
        Assert.Equal("Échoué", db.RestorationTests.Single(t => t.ConfigurationItemId == Id(vm)).Result);
        // L'exercice est relié aux CI testés.
        Assert.Equal(new[] { Id(vm), Id(portal) }.Order(),
            db.ItemLinks.Where(l => l.FromType == "exercise" && l.FromId == id && l.ToType == "ci").Select(l => l.ToId).ToList().Order());
    }

    [Fact]
    public async Task SCM_07_SCM_08_constats_suites_et_cloture()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var member = api.Client("User", memberName);
        var outsider = $"autre.{tag}";   // membre du périmètre, sans être participant
        await using (var db = api.Database())
        {
            db.PerimeterAssignments.Add(new PerimeterAssignment { PerimeterId = site, PrincipalType = "User", PrincipalId = outsider, PrincipalDisplayName = outsider, Role = "User" });
            await db.SaveChangesAsync();
        }
        // Une Crise Sur table, préparée puis réalisée sans conduite.
        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Crise {tag}", site, type: "Crise"))));
        var reference = (await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Crise {tag}", site, type: "Crise", status: "Préparé",
            scenario: "L'annuaire est perdu.", objectives: "Réunir la cellule de crise.",
            participants: new[] { new { principalType = "User", principalId = memberName } })))).GetProperty("reference").GetString()!;
        var findings = $"{Url}/{id}/findings";
        var closure = $"{Url}/{id}/closure";
        Assert.Contains("exercice Réalisé", await Refusal(await manager.PostAsJsonAsync(closure, new { feedback = "Trop tôt." })));
        await Json(await manager.PostAsJsonAsync($"{Url}/{id}/realization",
            await WithPresences(manager, id, new { performedOn = await TodayAsync(), durationHours = 2, result = "Partiellement atteint" })));

        // Un participant ajoute un constat ; un membre du périmètre qui ne participe pas, non ; la gravité est Mineur ou Majeur.
        var minor = await Json(await member.PostAsJsonAsync(findings, new { text = "Les numéros d'astreinte étaient périmés." }));
        Assert.Equal(("Mineur", memberName), (minor.GetProperty("severity").GetString(), minor.GetProperty("createdBy").GetString()));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", outsider).PostAsJsonAsync(findings, new { text = "Vu de loin." })).StatusCode);
        Assert.Contains("Décrire le constat", await Refusal(await manager.PostAsJsonAsync(findings, new { text = " " })));
        Assert.Contains("Gravité invalide", await Refusal(await manager.PostAsJsonAsync(findings, new { text = "x", severity = "Grave" })));
        var major = await Json(await manager.PostAsJsonAsync(findings, new { text = "Aucune cellule de crise désignée.", severity = "Majeur" }));

        // Clore exige le retour d'expérience, puis une suite à chaque constat.
        Assert.Contains("retour d'expérience", await Refusal(await manager.PostAsJsonAsync(closure, new { feedback = " " })));
        Assert.Contains("numéros d'astreinte étaient périmés. » n'a pas de suite", await Refusal(await manager.PostAsJsonAsync(closure, new { feedback = "À refaire." })));

        // Un constat Mineur s'accepte, avec un motif ; un Majeur ne s'accepte pas ; la suite revient à l'organisateur ou à un gestionnaire.
        Assert.Equal(HttpStatusCode.Forbidden, (await member.PutAsJsonAsync($"{findings}/{Id(minor)}", new { accepted = true, acceptanceReason = "Vu." })).StatusCode);
        Assert.Contains("motif", await Refusal(await manager.PutAsJsonAsync($"{findings}/{Id(minor)}", new { accepted = true })));
        var accepted = await Json(await manager.PutAsJsonAsync($"{findings}/{Id(minor)}", new { accepted = true, acceptanceReason = "Liste refaite depuis." }));
        Assert.Equal(("Accepté", "Liste refaite depuis."), (accepted.GetProperty("followUp").GetString(), accepted.GetProperty("acceptanceReason").GetString()));
        Assert.Contains("ne s'accepte pas", await Refusal(await manager.PutAsJsonAsync($"{findings}/{Id(major)}", new { accepted = true, acceptanceReason = "Tant pis." })));

        // « Proposer une amélioration » : Proposée, source « Exercice », l'exercice relié comme origine ; une seule suite par constat.
        var proposed = await Json(await manager.PostAsync($"{findings}/{Id(major)}/improvement", null));
        Assert.Equal("Amélioration", proposed.GetProperty("followUp").GetString());
        var improvementId = proposed.GetProperty("linkedId").GetInt32();
        var improvement = await Json(await manager.GetAsync($"/api/improvements/{improvementId}"));
        Assert.Equal(("Proposée", "Exercice", "Élevée", site), (Status(improvement), improvement.GetProperty("source").GetString(),
            improvement.GetProperty("priority").GetString(), improvement.GetProperty("perimeterId").GetInt32()));
        Assert.Contains(reference, improvement.GetProperty("title").GetString());
        await using (var db = api.Database())
            Assert.True(db.ItemLinks.Any(l => l.FromType == "improvement" && l.FromId == improvementId && l.ToType == "exercise" && l.ToId == id));
        Assert.Equal(HttpStatusCode.Conflict, (await manager.PostAsync($"{findings}/{Id(major)}/improvement", null)).StatusCode);

        // Le constat accepté est requalifié Majeur : la clôture le refuse et le cite ; relié à l'amélioration, elle passe.
        await Json(await manager.PutAsJsonAsync($"{findings}/{Id(minor)}", new { severity = "Majeur" }));
        Assert.Contains("constat Majeur « Les numéros d'astreinte", await Refusal(await manager.PostAsJsonAsync(closure, new { feedback = "À refaire." })));
        Assert.Contains("Aucun problème, changement ou amélioration", await Refusal(await manager.PutAsJsonAsync($"{findings}/{Id(minor)}", new { linkedReference = "PRB-1999-0001" })));
        Assert.Contains("Aucun problème, changement ou amélioration", await Refusal(await manager.PutAsJsonAsync($"{findings}/{Id(minor)}", new { linkedReference = reference })));
        var linked = await Json(await manager.PutAsJsonAsync($"{findings}/{Id(minor)}", new { linkedReference = proposed.GetProperty("linkedReference").GetString() }));
        Assert.Equal(("Amélioration", improvementId), (linked.GetProperty("followUp").GetString(), linked.GetProperty("linkedId").GetInt32()));
        Assert.Equal(JsonValueKind.Null, linked.GetProperty("acceptanceReason").ValueKind);

        var closed = await Json(await manager.PostAsJsonAsync(closure, new { feedback = "La cellule de crise est désormais désignée." }));
        Assert.Equal(("Clos", "La cellule de crise est désormais désignée."), (Status(closed), closed.GetProperty("feedback").GetString()));

        // Clos, tout est figé : ni constat, ni suite, ni modification, ni seconde clôture.
        Assert.Contains("clos", await Refusal(await member.PostAsJsonAsync(findings, new { text = "Trop tard." })));
        Assert.Contains("clos", await Refusal(await manager.PutAsJsonAsync($"{findings}/{Id(minor)}", new { text = "Réécrit." })));
        Assert.Contains("clos", await Refusal(await manager.DeleteAsync($"{findings}/{Id(minor)}")));
        Assert.Contains("ne se modifie plus", await Refusal(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Crise {tag} bis", site, type: "Crise"))));
        Assert.Contains("celui-ci est « Clos »", await Refusal(await manager.PostAsJsonAsync(closure, new { feedback = "Encore." })));
        Assert.Equal(2, (await Json(await member.GetAsync(findings))).GetArrayLength());
    }

    [Fact]
    public async Task SCM_10_programme_annuel_du_perimetre()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var today = await TodayAsync();
        var yesterday = today.AddDays(-1);
        var svc = await Service(admin, $"Messagerie {tag}", site);
        var people = new[] { new { principalType = "User", principalId = memberName }, new { principalType = "User", principalId = $"absent.{tag}" } };

        // Trois exercices prévus hier : une Reprise Sur table réalisée aujourd'hui, une Crise restée planifiée (en retard), une Crise annulée.
        var reprise = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Reprise {tag}", site, new[] { Id(svc) }, plannedOn: yesterday))));
        await Json(await manager.PutAsJsonAsync($"{Url}/{reprise}", Exercise($"Reprise {tag}", site, status: "Préparé", scenario: "S", objectives: "O", participants: people, plannedOn: yesterday)));
        await Json(await manager.PostAsJsonAsync($"{Url}/{reprise}/realization", new
        {
            performedOn = today, durationHours = 2, result = "Atteint",
            presences = new[] { new { principalType = "User", principalId = memberName, present = true }, new { principalType = "User", principalId = $"absent.{tag}", present = false } },
        }));
        var late = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Crise {tag}", site, type: "Crise", plannedOn: yesterday))));
        var cancelled = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Crise annulée {tag}", site, type: "Crise", plannedOn: yesterday))));
        await Json(await manager.PutAsJsonAsync($"{Url}/{cancelled}",
            Exercise($"Crise annulée {tag}", site, type: "Crise", status: "Annulé", cancellationReason: "Reportée.", plannedOn: yesterday)));

        var url = $"{Url}/programme?perimeter={site}&year={yesterday.Year}";
        var programme = await Json(await api.Client("User", memberName).GetAsync(url));
        var counts = programme.GetProperty("counts");
        // Un réalisé sur deux prévus hors annulés : 50 % ; un présent sur deux participants : 50 %.
        Assert.Equal((3, 1, 1, 1, 50, 50), (counts.GetProperty("total").GetInt32(), counts.GetProperty("done").GetInt32(), counts.GetProperty("cancelled").GetInt32(),
            counts.GetProperty("late").GetInt32(), counts.GetProperty("realizationRate").GetInt32(), counts.GetProperty("participationRate").GetInt32()));
        var rows = programme.GetProperty("exercises").EnumerateArray().ToDictionary(Id);
        Assert.Equal(new[] { reprise, late, cancelled }.Order(), rows.Keys.Order());
        Assert.True(rows[late].GetProperty("late").GetBoolean());
        Assert.False(rows[reprise].GetProperty("late").GetBoolean());
        Assert.False(rows[cancelled].GetProperty("late").GetBoolean());

        // Le service au RTO cible, avec sa dernière Reprise ; le périmètre, sans Crise réalisée ; les natures de scénario jouées ou non.
        var service = programme.GetProperty("services").EnumerateArray().Single();
        Assert.Equal((Id(svc), "Sur table", reprise), (Id(service), service.GetProperty("lastRecoveryFormat").GetString(), service.GetProperty("lastRecoveryExerciseId").GetInt32()));
        Assert.Equal(today, service.GetProperty("lastRecoveryOn").GetDateTime().Date);
        var perimeter = programme.GetProperty("perimeters").EnumerateArray().Single();
        Assert.Equal((site, JsonValueKind.Null), (Id(perimeter), perimeter.GetProperty("lastCrisisOn").ValueKind));
        var scenarios = programme.GetProperty("scenarios").EnumerateArray().ToDictionary(s => s.GetProperty("kind").GetString()!);
        Assert.Equal(7, scenarios.Count);
        Assert.True(scenarios["Perte d'un site"].GetProperty("recent").GetBoolean());
        Assert.Equal((JsonValueKind.Null, false), (scenarios["Autre"].GetProperty("lastPlayedOn").ValueKind, scenarios["Autre"].GetProperty("recent").GetBoolean()));
        Assert.Equal(0, programme.GetProperty("activations").GetArrayLength());

        // Une autre année est vide ; l'export CSV porte une ligne par exercice ; hors du périmètre : 403.
        Assert.Equal(0, (await Json(await manager.GetAsync($"{Url}/programme?perimeter={site}&year={yesterday.Year - 5}"))).GetProperty("counts").GetProperty("total").GetInt32());
        var csv = await manager.GetAsync(url + "&format=csv");
        Assert.Equal("text/csv", csv.Content.Headers.ContentType!.MediaType);
        var lines = System.Text.Encoding.UTF8.GetString(await csv.Content.ReadAsByteArrayAsync()).TrimStart('\uFEFF').Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(5, lines.Length);
        Assert.Equal("Référence;Titre;Type;Format;Nature du scénario;Date prévue;Statut;Réalisé le;En retard", lines[1]);
        Assert.Contains(lines, l => l.Contains($"Crise {tag};Crise;") && l.EndsWith(";Planifié;;oui"));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", $"ailleurs.{tag}").GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task SCM_13_SCM_15_conduite_en_direct_depart_etapes_et_journal()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var member = api.Client("User", memberName);
        var outsider = $"autre.{tag}";   // membre du périmètre : ni intervenant, ni participant
        await using (var db = api.Database())
        {
            db.PerimeterAssignments.Add(new PerimeterAssignment { PerimeterId = site, PrincipalType = "User", PrincipalId = outsider, PrincipalDisplayName = outsider, Role = "User" });
            await db.SaveChangesAsync();
        }
        // Application ← VM ← hôte, tout dans le site ; un CI de plus, hors des cartes.
        var host = await Ci(admin, $"hote-{tag}", site);
        var vm = await Ci(admin, $"vm-{tag}", site);
        var app = await Ci(admin, $"appli-{tag}", site);
        var spare = await Ci(admin, $"pare-feu-{tag}", site);
        await Hosts(admin, host, vm); await Hosts(admin, vm, app);
        var svc = await Service(admin, $"Sinistres {tag}", site);
        await Supports(admin, app, svc);
        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(svc) }, format: "Simulation"))));
        var steps = (await Json(await manager.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().Select(Id).ToList();   // hôte, VM, application
        var (hostStep, vmStep, appStep) = (steps[0], steps[1], steps[2]);
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{appStep}", new { assigneeId = memberName }));
        Task<HttpResponseMessage> Do(HttpClient who, int step, string gesture) => who.PostAsync($"{Url}/{id}/steps/{step}/{gesture}", null);
        static string State(JsonElement s) => s.GetProperty("status").GetString()!;

        // Avant le départ : ni étape, ni journal ; seul qui mène l'exercice le démarre, une fois préparé.
        Assert.Contains("pendant l'opération", await Refusal(await Do(manager, hostStep, "start")));
        Assert.Contains("exercice Préparé", await Refusal(await manager.PostAsync($"{Url}/{id}/start", null)));
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag}", site, format: "Simulation", status: "Préparé",
            scenario: "Le site est perdu.", objectives: "Tenir le RTO.", participants: new[] { new { principalType = "User", principalId = memberName } })));
        Assert.Contains("une fois l'opération démarrée", await Refusal(await member.PostAsJsonAsync($"{Url}/{id}/log", new { kind = "Décision", text = "Trop tôt." })));
        Assert.Equal(HttpStatusCode.Forbidden, (await member.PostAsync($"{Url}/{id}/start", null)).StatusCode);
        var started = await Json(await manager.PostAsync($"{Url}/{id}/start", null));
        Assert.Equal("En cours", State(started));
        Assert.Equal(JsonValueKind.String, started.GetProperty("startedAt").ValueKind);
        // Le plan est figé : ni redressé, ni étape écartée ; l'intervenant se désigne encore.
        Assert.Contains("figé au démarrage", await Refusal(await manager.PostAsync($"{Url}/{id}/plan", null)));
        Assert.Contains("figé au démarrage", await Refusal(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{vmStep}", new { excluded = true, exclusionReason = "Non." })));
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{vmStep}", new { assigneeId = managerName }));

        // L'intervenant lance l'application avant que sa VM soit Faite : acceptée, signalée, notée au journal.
        var early = await Json(await Do(member, appStep, "start"));
        Assert.Equal(("En cours", true, 1), (State(early), early.GetProperty("beforePrerequisites").GetBoolean(), early.GetProperty("attempts").GetInt32()));
        // Qui n'est ni l'intervenant, ni l'organisateur, ni gestionnaire ne la termine pas ; l'intervenant n'agit que sur la sienne.
        Assert.Equal(HttpStatusCode.Forbidden, (await Do(api.Client("User", outsider), appStep, "finish")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Do(member, hostStep, "start")).StatusCode);
        Assert.Contains("Seule une étape En cours", await Refusal(await Do(manager, hostStep, "finish")));

        // L'hôte : lancé, en échec, repris (deuxième tentative), fait. L'échec de la VM se signale sur l'application.
        await Json(await Do(manager, hostStep, "start"));
        Assert.Equal("En échec", State(await Json(await Do(manager, hostStep, "fail"))));
        var retried = await Json(await Do(manager, hostStep, "start"));
        Assert.Equal(("En cours", 2, false), (State(retried), retried.GetProperty("attempts").GetInt32(), retried.GetProperty("beforePrerequisites").GetBoolean()));
        var done = await Json(await Do(manager, hostStep, "finish"));
        Assert.Equal("Faite", State(done));
        Assert.True(done.GetProperty("endedAt").GetDateTime() >= done.GetProperty("startedAt").GetDateTime());
        Assert.Contains("se lance quand elle est À faire", await Refusal(await Do(manager, hostStep, "start")));
        await Json(await Do(manager, vmStep, "start"));
        await Json(await Do(manager, vmStep, "fail"));
        var plan = (await Json(await member.GetAsync($"{Url}/{id}/plan"))).GetProperty("steps").EnumerateArray().ToList();
        Assert.EndsWith($"vm-{tag}", plan.Single(s => Id(s) == appStep).GetProperty("failedPrerequisites").EnumerateArray().Single().GetString());

        // Une dépendance découverte : un CI absent du plan, ajouté en cours d'opération, une seule fois ; une action libre aussi.
        var found = await Json(await manager.PostAsJsonAsync($"{Url}/{id}/steps", new { configurationItemId = Id(spare), wave = 1 }));
        Assert.EndsWith($"pare-feu-{tag}", found.GetProperty("title").GetString());
        Assert.Equal((true, false), (found.GetProperty("addedDuringOperation").GetBoolean(), found.GetProperty("free").GetBoolean()));
        Assert.Equal(HttpStatusCode.Conflict, (await manager.PostAsJsonAsync($"{Url}/{id}/steps", new { configurationItemId = Id(spare) })).StatusCode);
        Assert.Contains("n'existe pas", await Refusal(await manager.PostAsJsonAsync($"{Url}/{id}/steps", new { configurationItemId = 2147483000 })));
        Assert.True((await Json(await manager.PostAsJsonAsync($"{Url}/{id}/steps", new { title = "Prévenir la direction" }))).GetProperty("addedDuringOperation").GetBoolean());

        // Le journal : ce que Tafarina y inscrit de lui-même, puis les entrées des participants ; il ne se modifie pas.
        var written = await Json(await member.PostAsJsonAsync($"{Url}/{id}/log", new { kind = "Décision", text = "On bascule sur le site de secours." }));
        Assert.Equal((memberName, false), (written.GetProperty("author").GetString(), written.GetProperty("automatic").GetBoolean()));
        Assert.Contains("Nature invalide", await Refusal(await member.PostAsJsonAsync($"{Url}/{id}/log", new { kind = "Rumeur", text = "x" })));
        Assert.Contains("Écrire l'entrée", await Refusal(await member.PostAsJsonAsync($"{Url}/{id}/log", new { kind = "Décision", text = " " })));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", outsider).PostAsJsonAsync($"{Url}/{id}/log", new { kind = "Décision", text = "Vu de loin." })).StatusCode);
        var log = (await Json(await api.Client("User", outsider).GetAsync($"{Url}/{id}/log"))).EnumerateArray().ToList();
        var texts = log.Select(l => l.GetProperty("text").GetString()!).ToList();
        Assert.Equal("Départ de l'opération.", texts[0]);
        Assert.Contains(texts, t => t.StartsWith("Étape lancée avant ses prérequis") && t.Contains($"appli-{tag}") && t.Contains($"vm-{tag}"));
        Assert.Equal(2, texts.Count(t => t.StartsWith("Étape en échec")));
        Assert.Equal("On bascule sur le site de secours.", texts[^1]);
        Assert.Equal(log.Count - 1, log.Count(l => l.GetProperty("automatic").GetBoolean()));
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await manager.DeleteAsync($"{Url}/{id}/log")).StatusCode);

        // La fiche relue porte T0 ; un exercice Sur table se démarre aussi, sans plan.
        Assert.Equal(JsonValueKind.String, (await Json(await member.GetAsync($"{Url}/{id}"))).GetProperty("startedAt").ValueKind);
        var table = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Crise {tag}", site, type: "Crise"))));
        await Json(await manager.PutAsJsonAsync($"{Url}/{table}", Exercise($"Crise {tag}", site, type: "Crise", status: "Préparé", scenario: "S", objectives: "O",
            participants: new[] { new { principalType = "User", principalId = memberName } })));
        Assert.Equal("En cours", State(await Json(await manager.PostAsync($"{Url}/{table}/start", null))));
        await Json(await member.PostAsJsonAsync($"{Url}/{table}/log", new { kind = "Point de situation", text = "Cellule de crise réunie." }));
    }

    [Fact]
    public async Task SCM_42_dossier_de_reconstruction_hors_ligne_produit_trace_et_relance()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var article = await Json(await admin.PostAsJsonAsync("/api/knowledge", new
        {
            title = $"Reconstruire {tag}", description = "Procédure", articleType = "Procédure", content = "1. Restaurer la base.", keywords = "pra", perimeterId = site,
        }));
        var srv = await Ci(admin, $"srv-{tag}", site);
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(srv)}/reconstruction", new { rebuildHours = 2, procedureArticleId = Id(article), recoverySite = "Site B" }));
        var svc = await Service(admin, $"Messagerie {tag}", site);
        await Supports(admin, srv, svc);
        var (svcRef, srvRef, kbRef) = (svc.GetProperty("reference").GetString()!, srv.GetProperty("reference").GetString()!, article.GetProperty("reference").GetString()!);
        var url = $"/api/continuity/offline-kit?perimeter={site}";
        async Task<JsonElement?> Relance() => (await Json(await manager.GetAsync("/api/console"))).GetProperty("management").GetProperty("continuityFollowUps").EnumerateArray()
            .Where(x => x.GetProperty("type").GetString() == "continuity-offline-kit" && x.GetProperty("id").GetInt32() == site).Select(x => (JsonElement?)x).SingleOrDefault();

        // Gestionnaires du périmètre, périmètre nommé ; jamais produit, le périmètre portant un service, il est relancé.
        Assert.Contains("Nommer le périmètre", await Refusal(await manager.PostAsync("/api/continuity/offline-kit", null)));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", memberName).PostAsync(url, null)).StatusCode);
        var none = await Json(await manager.GetAsync(url));
        Assert.Equal((JsonValueKind.Null, false, 90), (none.GetProperty("last").GetProperty("producedAt").ValueKind, none.GetProperty("last").GetProperty("overdue").GetBoolean(),
            none.GetProperty("last").GetProperty("maxDays").GetInt32()));
        Assert.Contains("hors du système d'information", none.GetProperty("reminder").GetString());
        Assert.Equal("Jamais produit", (await Relance())!.Value.GetProperty("status").GetString());

        // Le contenu à imprimer : le service, son plan, la procédure et son texte, les points de préparation de l'organisation
        // que le périmètre suit — sans leurs mentions, le gestionnaire ne gérant pas l'organisation.
        var kit = await Json(await manager.PostAsync(url + "&format=json", null));
        Assert.Equal(($"Site {tag}", false, "Organisation"), (kit.GetProperty("perimeter").GetString(), kit.GetProperty("notesIncluded").GetBoolean(), kit.GetProperty("preparationHolder").GetString()));
        var service = kit.GetProperty("services").EnumerateArray().Single();
        var item = service.GetProperty("items").EnumerateArray().Single();
        Assert.Equal((svcRef, 4, srvRef, 1, 2m, kbRef, "Site B"), (service.GetProperty("reference").GetString(), service.GetProperty("rtoHours").GetInt32(), item.GetProperty("reference").GetString(),
            item.GetProperty("wave").GetInt32(), item.GetProperty("rebuildHours").GetDecimal(), item.GetProperty("procedure").GetString(), item.GetProperty("recoverySite").GetString()));
        Assert.Equal("1. Restaurer la base.", kit.GetProperty("procedures").EnumerateArray().Single().GetProperty("content").GetString());
        Assert.True(kit.GetProperty("points").GetArrayLength() >= 27);
        Assert.Equal("ANSSI", kit.GetProperty("source").GetProperty("publisher").GetString());

        // L'archive : un LISEZ-MOI qui nomme la source, des CSV et le texte de la procédure.
        var res = await manager.PostAsync(url, null);
        Assert.Equal("application/zip", res.Content.Headers.ContentType?.MediaType);
        using (var zip = new System.IO.Compression.ZipArchive(await res.Content.ReadAsStreamAsync()))
        {
            Assert.Equal(new[] { "LISEZ-MOI.txt", "preparation.csv", $"procedures/{kbRef}.txt", $"reconstruction/{svcRef}.csv", "services.csv" }, zip.Entries.Select(e => e.FullName).Order(StringComparer.Ordinal));
            string Read(string name) { using var r = new StreamReader(zip.GetEntry(name)!.Open()); return r.ReadToEnd(); }
            Assert.Contains($"périmètre « Site {tag} »", Read("LISEZ-MOI.txt"));
            Assert.Contains("n'engage pas l'ANSSI", Read("LISEZ-MOI.txt"));
            Assert.Contains($"1;{srvRef};", Read($"reconstruction/{svcRef}.csv"));
            Assert.Contains("1. Restaurer la base.", Read($"procedures/{kbRef}.txt"));
            Assert.Contains("IX.a;Les indispensables techniques;Médias d'installation;Guide de l'ANSSI;", Read("preparation.csv"));
        }

        // Chaque production est tracée ; le dossier du jour n'est pas relancé.
        var fresh = (await Json(await manager.GetAsync(url))).GetProperty("last");
        Assert.Equal((0, false), (fresh.GetProperty("ageDays").GetInt32(), fresh.GetProperty("overdue").GetBoolean()));
        Assert.Null(await Relance());
        await using (var db = api.Database())
        {
            Assert.Equal(2, await db.OfflineKitExports.CountAsync(x => x.PerimeterId == site));
            // Plus de 90 jours plus tard, au réglage par défaut : relance, âge au poste de pilotage et au reporting. L'âge se compte en
            // jours du calendrier de l'organisation : 92 fois 24 heures en font 91 ou 92, selon l'heure et le changement d'heure.
            await db.OfflineKitExports.Where(x => x.PerimeterId == site).ExecuteUpdateAsync(u => u.SetProperty(x => x.ProducedAt, x => x.ProducedAt.AddDays(-92)));
        }
        var old = (await Json(await manager.GetAsync(url))).GetProperty("last");
        var age = old.GetProperty("ageDays").GetInt32();
        Assert.InRange(age, 91, 93);
        Assert.True(old.GetProperty("overdue").GetBoolean());
        Assert.StartsWith($"Produit il y a {age} jours (au plus 90)", (await Relance())!.Value.GetProperty("status").GetString());
        Assert.True((await Json(await manager.GetAsync($"/api/continuity/capacity?perimeter={site}"))).GetProperty("offlineKit").GetProperty("overdue").GetBoolean());
        var report = await Json(await manager.GetAsync($"/api/reports/dashboard/continuity?perimeter={site}"));
        Assert.Equal(age, report.GetProperty("offlineKitAgeDays").GetInt32());
        Assert.True(report.GetProperty("preparationTotal").GetInt32() >= 27);
    }

    [Fact]
    public async Task SCM_42_un_cycle_de_dependances_ne_vide_pas_le_plan_du_dossier_hors_ligne()
    {
        // Deux serveurs qui dépendent l'un de l'autre hébergent l'application du service : le cycle partage une vague, signalée,
        // et l'application, hors du cycle, vient après lui, avec sa durée et son propriétaire.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, _) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var (app, first, second) = (await Ci(admin, $"app-{tag}", site), await Ci(admin, $"srv-a-{tag}", site), await Ci(admin, $"srv-b-{tag}", site));
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(app)}/reconstruction", new { rebuildHours = 3, recoverySite = "Site B" }));
        var svc = await Service(admin, $"Paie {tag}", site);
        await Supports(admin, app, svc);
        await Hosts(admin, first, app);
        foreach (var (from, to) in new[] { (first, second), (second, first) })
            await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(from)}/relations", new { type = "Dépend de", targetReference = Ref(to) }));

        var kit = await Json(await manager.PostAsync($"/api/continuity/offline-kit?perimeter={site}&format=json", null));
        var service = kit.GetProperty("services").EnumerateArray().Single();
        Assert.Equal(new[] { $"{Ref(first)} srv-a-{tag}", $"{Ref(second)} srv-b-{tag}" }, service.GetProperty("cycle").EnumerateArray().Select(x => x.GetString()!));
        var items = service.GetProperty("items").EnumerateArray()
            .Select(i => (Ref: i.GetProperty("reference").GetString()!, Wave: i.GetProperty("wave").GetInt32(), InCycle: i.GetProperty("inCycle").GetBoolean())).ToList();
        Assert.Equal(new[] { (Ref(first), 1, true), (Ref(second), 1, true), (Ref(app), 2, false) }, items);
        var outside = service.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("reference").GetString() == Ref(app));
        Assert.Equal((3m, "Site B", "Propriétaire"), (outside.GetProperty("rebuildHours").GetDecimal(), outside.GetProperty("recoverySite").GetString(), outside.GetProperty("owner").GetString()));

        // L'archive range aussi les trois CI, le cycle nommé à sa vague.
        var res = await manager.PostAsync($"/api/continuity/offline-kit?perimeter={site}", null);
        using var zip = new System.IO.Compression.ZipArchive(await res.Content.ReadAsStreamAsync());
        using var reader = new StreamReader(zip.GetEntry($"reconstruction/{Ref(svc)}.csv")!.Open());
        var plan = reader.ReadToEnd();
        Assert.Contains($"1;{Ref(first)};", plan);
        Assert.Contains($"2;{Ref(app)};", plan);
        Assert.Contains("partagent la vague 1", plan);
    }

    [Fact]
    public async Task SCM_33_indicateurs_de_la_continuite_au_reporting_des_gestionnaires()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var mail = await Service(admin, $"Messagerie {tag}", site);
        var pay = await Service(admin, $"Paie {tag}", site);
        string Report(int days = 30) => $"/api/reports/dashboard/continuity?perimeter={site}&from={DateTime.UtcNow.Date.AddDays(-days):yyyy-MM-dd}";
        // Gestionnaires seulement ; sans exercice, les taux n'ont pas de valeur et rien n'est couvert.
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", memberName).GetAsync(Report())).StatusCode);
        var before = await Json(await manager.GetAsync(Report()));
        Assert.Equal((0, 2, 0, JsonValueKind.Null), (before.GetProperty("planned").GetInt32(), before.GetProperty("withTarget").GetInt32(),
            before.GetProperty("covered").GetInt32(), before.GetProperty("programmeRate").ValueKind));
        Assert.Equal(6, before.GetProperty("byLevel").GetArrayLength());

        // Une Simulation réalisée il y a 10 jours sur « Messagerie », reprise en 3 heures pour un RTO cible de 4, validée en
        // 30 minutes, close 4 jours après ; un constat sans suite, un participant présent sur deux ; un autre exercice Planifié.
        var done = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(mail) }, format: "Simulation"))));
        await Json(await manager.PostAsJsonAsync(Url, Exercise($"Crise {tag}", site, type: "Crise")));
        var performed = DateTime.UtcNow.Date.AddDays(-10);
        var discovered = Id(await Ci(admin, $"decouvert-{tag}", site));
        await using (var db = api.Database())
        {
            var e = await db.ContinuityExercises.Include(x => x.Services).FirstAsync(x => x.Id == done);
            (e.Status, e.PerformedOn, e.StartedAt) = ("Clos", performed, performed.AddHours(8));
            var aimed = e.Services.Single();
            (aimed.RecoveryHours, aimed.DataLossHours, aimed.RestoredAt, aimed.RecoveredAt) = (3, 0, performed.AddHours(10.5), performed.AddHours(11));
            db.ExerciseParticipants.AddRange(
                new ExerciseParticipant { ExerciseId = done, PrincipalId = memberName, PrincipalDisplayName = memberName, Present = true },
                new ExerciseParticipant { ExerciseId = done, PrincipalId = $"absent.{tag}", PrincipalDisplayName = "Absent", Present = false });
            db.ExerciseFindings.Add(new ExerciseFinding { ExerciseId = done, Text = "Procédure périmée.", Severity = "Majeur", CreatedBy = managerName });
            db.ExerciseSteps.Add(new ExerciseStep
            {
                ExerciseId = done, Title = "CI découvert", ConfigurationItemId = discovered, CiPerimeterId = site, AddedDuringOperation = true, Status = "Faite", DurationReview = "Retenue",
            });
            await db.SaveChangesAsync();
            // Les deux exercices sont au programme de l'année en cours ; la clôture date de la dernière modification.
            await db.ContinuityExercises.Where(x => x.PerimeterId == site).ExecuteUpdateAsync(u => u.SetProperty(x => x.PlannedOn, DateTime.UtcNow.Date));
            await db.ContinuityExercises.Where(x => x.Id == done).ExecuteUpdateAsync(u => u.SetProperty(x => x.UpdatedAt, performed.AddDays(4)));
        }
        var r = await Json(await manager.GetAsync(Report()));
        Assert.Equal((2, 1, 50.0), (r.GetProperty("planned").GetInt32(), r.GetProperty("realized").GetInt32(), r.GetProperty("programmeRate").GetDouble()));
        // « Messagerie » est couverte et éprouvée ; « Paie », jamais exercée, ne l'est pas.
        Assert.Equal((2, 1, 1, 50.0), (r.GetProperty("withTarget").GetInt32(), r.GetProperty("covered").GetInt32(), r.GetProperty("proven").GetInt32(), r.GetProperty("coverageRate").GetDouble()));
        Assert.Equal((1, 1, 1, 100.0, 75.0), (r.GetProperty("proofs").GetInt32(), r.GetProperty("recoveriesMeasured").GetInt32(), r.GetProperty("rtoHeld").GetInt32(),
            r.GetProperty("rtoHeldRate").GetDouble(), r.GetProperty("marginMedianPercent").GetDouble()));
        Assert.Equal((1, 30.0, 30.0), (r.GetProperty("validations").GetInt32(), r.GetProperty("validationMedianMinutes").GetDouble(), r.GetProperty("validationMaxMinutes").GetDouble()));
        Assert.Equal((1, $"Simulation {tag}"), (r.GetProperty("discoveredDependencies").GetInt32(), r.GetProperty("discoveredByProof")[0].GetProperty("title").GetString()));
        Assert.Equal((1, 1, 100.0), (r.GetProperty("durationsFlagged").GetInt32(), r.GetProperty("durationsRetained").GetInt32(), r.GetProperty("durationsReviewedRate").GetDouble()));
        Assert.Equal((1, 4.0, 4.0), (r.GetProperty("closed").GetInt32(), r.GetProperty("feedbackAverageDays").GetDouble(), r.GetProperty("feedbackMaxDays").GetDouble()));
        Assert.Equal((1, 0, 0.0, 1), (r.GetProperty("findings").GetInt32(), r.GetProperty("findingsFollowed").GetInt32(), r.GetProperty("findingsFollowedRate").GetDouble(), r.GetProperty("openFindings").GetInt32()));
        Assert.Equal("Sans suite", r.GetProperty("findingsByFollowUp")[0].GetProperty("label").GetString());
        Assert.Equal((2, 1, 50.0), (r.GetProperty("participantsDesignated").GetInt32(), r.GetProperty("participantsPresent").GetInt32(), r.GetProperty("participationRate").GetDouble()));
        // Hors de la période, l'épreuve ne compte plus ; l'état à date, lui, demeure.
        var week = await Json(await manager.GetAsync(Report(7)));
        Assert.Equal((0, 0, 1, 1), (week.GetProperty("proofs").GetInt32(), week.GetProperty("closed").GetInt32(), week.GetProperty("covered").GetInt32(), week.GetProperty("durationsFlagged").GetInt32()));
    }

    [Fact]
    public async Task SCM_23_notifications_de_l_exercice_de_l_operation_et_des_echeances()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var (manager, member, owner) = (api.Client("User", managerName), api.Client("User", memberName), api.Client("User", $"resp.{tag}"));
        async Task<List<string>> Events(HttpClient c, string reference) => (await Json(await c.GetAsync("/api/notifications"))).GetProperty("items").EnumerateArray()
            .Where(n => n.GetProperty("reference").GetString() == reference).Select(n => n.GetProperty("event").GetString()!).ToList();
        async Task Run() => await Json(await api.Client().PostAsync("/api/notifications/run", null));

        // Le responsable du service est membre du périmètre : une notification ne se lit que de qui voit son périmètre.
        await using (var db = api.Database())
        {
            db.PerimeterAssignments.Add(new PerimeterAssignment { PerimeterId = site, PrincipalType = "User", PrincipalId = $"resp.{tag}", PrincipalDisplayName = "Responsable", Role = "User" });
            await db.SaveChangesAsync();
        }
        var app = await Ci(admin, $"appli-{tag}", site);
        var mail = await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title = $"Messagerie {tag}", status = "En service", criticality = "Élevée", serviceHours = "24/7", perimeterId = site,
            ownerType = "User", ownerId = $"resp.{tag}", ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
        }));
        await Supports(admin, app, mail);
        var mailRef = mail.GetProperty("reference").GetString()!;
        // SCM-21 : le service, jamais exercé, est signalé une fois à son responsable.
        await Run();
        await Run();
        Assert.Single(await Events(owner, mailRef), e => e == "À exercer : aucune Reprise depuis 12 mois");

        var created = await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(mail) }, format: "Simulation", ownerId: managerName)));
        var (id, reference) = (Id(created), created.GetProperty("reference").GetString()!);
        var step = Id((await Json(await admin.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().Single());
        // Étape confiée → son intervenant ; la même désignation répétée ne le notifie pas deux fois.
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{step}", new { assigneeId = memberName, assigneeDisplayName = "Membre" }));
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{step}", new { assigneeId = memberName, assigneeDisplayName = "Membre" }));
        Assert.Single(await Events(member, reference), e => e.StartsWith("Étape confiée"));
        // Exercice Préparé → participants.
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag}", site, format: "Simulation", status: "Préparé", ownerId: managerName,
            scenario: "Le site est perdu.", objectives: "Tenir le RTO.", participants: new[] { new { principalType = "User", principalId = memberName } })));
        Assert.Contains("Exercice préparé : vous y participez", await Events(member, reference));
        // J-7 d'un exercice Préparé → participants et organisateur, une fois.
        await using (var db = api.Database())
            await db.ContinuityExercises.Where(e => e.Id == id).ExecuteUpdateAsync(u => u.SetProperty(e => e.PlannedOn, DateTime.UtcNow.Date.AddDays(3)));
        await Run();
        await Run();
        Assert.Single(await Events(member, reference), e => e.StartsWith("Exercice à 7 jours ou moins"));
        Assert.Single(await Events(manager, reference), e => e.StartsWith("Exercice à 7 jours ou moins"));

        // Départ → participants ; étape En échec → organisateur et gestionnaires.
        await Json(await manager.PostAsync($"{Url}/{id}/start", null));
        Assert.Contains("Opération démarrée", await Events(member, reference));
        await Json(await member.PostAsync($"{Url}/{id}/steps/{step}/start", null));
        await Json(await member.PostAsync($"{Url}/{id}/steps/{step}/fail", null));
        Assert.Contains(await Events(manager, reference), e => e.StartsWith("Étape en échec : ") && e.EndsWith($"appli-{tag}"));
        // Dernière étape de la carte Faite : reprise à prononcer → responsable du service ; service repris → lui aussi.
        await Json(await member.PostAsync($"{Url}/{id}/steps/{step}/start", null));
        await Json(await member.PostAsync($"{Url}/{id}/steps/{step}/finish", null));
        Assert.Contains($"Service remis en état, reprise à prononcer ({reference})", await Events(owner, mailRef));
        await Json(await manager.PostAsJsonAsync($"{Url}/{id}/services/{Id(mail)}/recovery", new { dataLossHours = 0 }));
        Assert.Contains(await Events(owner, mailRef), e => e.StartsWith("Service repris en ") && e.EndsWith($"reprise complète ({reference})"));
        // Fin → participants ; leur présence s'y note (SCM-04), pour un participant de l'exercice seulement.
        Assert.Contains($"Noter la présence de chaque participant", await Refusal(await manager.PostAsJsonAsync($"{Url}/{id}/finish", new { result = "Atteint" })));
        Assert.Contains("pas participant", await Refusal(await manager.PostAsJsonAsync($"{Url}/{id}/finish",
            new { result = "Atteint", presences = new[] { new { principalType = "User", principalId = "inconnu", present = true } } })));
        var finished = await Json(await manager.PostAsJsonAsync($"{Url}/{id}/finish",
            new { result = "Atteint", presences = new[] { new { principalType = "User", principalId = memberName, present = true } } }));
        Assert.True(finished.GetProperty("exercise").GetProperty("participants")[0].GetProperty("present").GetBoolean());
        Assert.Contains("Opération terminée : Atteint", await Events(member, reference));

        // SCM-22 : retour d'expérience en retard → organisateur, une fois.
        await using (var db = api.Database())
            await db.ContinuityExercises.Where(e => e.Id == id).ExecuteUpdateAsync(u => u.SetProperty(e => e.PerformedOn, DateTime.UtcNow.Date.AddDays(-40)));
        await Run();
        await Run();
        Assert.Single(await Events(manager, reference), e => e.StartsWith("Retour d'expérience en retard"));
    }

    [Fact]
    public async Task SCM_23_l_etape_confiee_ne_nomme_pas_un_ci_d_un_autre_perimetre()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var (manager, member) = (api.Client("User", managerName), api.Client("User", memberName));
        var other = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Hébergeur {tag}" })));
        // Service du site ← application du site ← hôte tenu par un autre périmètre, que ni le gestionnaire ni le membre ne voient.
        var host = await Ci(admin, $"hote-secret-{tag}", other);
        var app = await Ci(admin, $"appli-{tag}", site);
        await Hosts(admin, host, app);
        var svc = await Service(admin, $"Messagerie {tag}", site);
        await Supports(admin, app, svc);

        var created = await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(svc) }, format: "Simulation")));
        var (id, reference) = (Id(created), created.GetProperty("reference").GetString()!);
        var steps = (await Json(await manager.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().ToList();
        var hidden = steps.Single(s => s.GetProperty("hidden").GetBoolean());
        var visible = steps.Single(s => !s.GetProperty("hidden").GetBoolean());
        Assert.Equal("CI d'un autre périmètre", hidden.GetProperty("title").GetString());

        // L'étape masquée confiée au membre : la notification ne livre ni la référence ni le nom du CI (CAR-08).
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{Id(hidden)}", new { assigneeId = memberName, assigneeDisplayName = "Membre" }));
        // Témoin : l'étape d'un CI du périmètre de l'exercice garde son nom.
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{Id(visible)}", new { assigneeId = memberName, assigneeDisplayName = "Membre" }));
        var events = (await Json(await member.GetAsync("/api/notifications"))).GetProperty("items").EnumerateArray()
            .Where(n => n.GetProperty("reference").GetString() == reference).Select(n => n.GetProperty("event").GetString()!)
            .Where(e => e.StartsWith("Étape confiée")).ToList();
        Assert.Equal(2, events.Count);
        Assert.DoesNotContain(events, e => e.Contains("hote-secret"));
        Assert.Contains("Étape confiée : un CI d'un autre périmètre", events);
        Assert.Contains(events, e => e.EndsWith($"appli-{tag}"));
    }

    [Fact]
    public async Task SCM_13_le_journal_ne_nomme_pas_un_ci_d_un_autre_perimetre()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var (manager, member) = (api.Client("User", managerName), api.Client("User", memberName));
        var other = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Hébergeur {tag}" })));
        // Service du site ← application du site ← hôte tenu par un autre périmètre, que ni le gestionnaire ni le membre ne voient.
        var host = await Ci(admin, $"hote-secret-{tag}", other);
        var app = await Ci(admin, $"appli-{tag}", site);
        await Hosts(admin, host, app);
        var svc = await Service(admin, $"Messagerie {tag}", site);
        await Supports(admin, app, svc);

        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(svc) }, format: "Simulation"))));
        var steps = (await Json(await manager.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().ToList();
        var hidden = Id(steps.Single(s => s.GetProperty("hidden").GetBoolean()));
        var visible = Id(steps.Single(s => !s.GetProperty("hidden").GetBoolean()));
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag}", site, format: "Simulation", status: "Préparé",
            scenario: "Le site est perdu.", objectives: "Tenir le RTO.", participants: new[] { new { principalType = "User", principalId = memberName } })));
        await Json(await manager.PostAsync($"{Url}/{id}/start", null));

        // L'application lancée avant l'hôte masqué, puis l'hôte lancé et dit En échec : Tafarina l'inscrit au journal.
        await Json(await manager.PostAsync($"{Url}/{id}/steps/{visible}/start", null));
        await Json(await manager.PostAsync($"{Url}/{id}/steps/{hidden}/start", null));
        await Json(await manager.PostAsync($"{Url}/{id}/steps/{hidden}/fail", null));

        // Le journal, lu d'un membre du seul périmètre de l'exercice, ne livre ni la référence ni le nom de l'hôte (CAR-08).
        var texts = (await Json(await member.GetAsync($"{Url}/{id}/log"))).EnumerateArray().Select(l => l.GetProperty("text").GetString()!).ToList();
        Assert.DoesNotContain(texts, t => t.Contains("hote-secret"));
        Assert.Contains("Étape en échec : un CI d'un autre périmètre.", texts);
        // Témoin : l'étape d'un CI du périmètre de l'exercice garde son nom.
        Assert.Contains(texts, t => t.StartsWith("Étape lancée avant ses prérequis") && t.Contains($"appli-{tag}")
            && t.Contains("reste : un CI d'un autre périmètre"));
        var conduct = await member.GetStringAsync($"{Url}/{id}/conduct");
        Assert.DoesNotContain("hote-secret", conduct);
    }

    [Fact]
    public async Task SCM_13_un_ci_deplace_apres_le_plan_n_est_plus_nomme_au_plan_ni_au_journal()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var (manager, member) = (api.Client("User", managerName), api.Client("User", memberName));
        var other = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Autre {tag}" })));
        // Service du site ← application du site ← hôte du site : le plan se dresse avec le nom de chaque étape.
        var host = await Ci(admin, $"hote-deplace-{tag}", site);
        var app = await Ci(admin, $"appli-{tag}", site);
        await Hosts(admin, host, app);
        var svc = await Service(admin, $"Messagerie {tag}", site);
        await Supports(admin, app, svc);

        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(svc) }, format: "Simulation"))));
        var steps = (await Json(await manager.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().ToList();
        var hostStep = Id(steps.Single(s => s.GetProperty("title").GetString()!.EndsWith($"hote-deplace-{tag}")));
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag}", site, format: "Simulation", status: "Préparé",
            scenario: "Le site est perdu.", objectives: "Tenir le RTO.", participants: new[] { new { principalType = "User", principalId = memberName } })));
        await Json(await manager.PostAsync($"{Url}/{id}/start", null));

        // L'opération partie (le plan ne se redresse plus), l'Admin déplace l'hôte vers un périmètre que le site ne voit pas.
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(host)}", new
        {
            title = $"hote-deplace-{tag}", ciType = "Serveur", environment = "Production", status = "En service", perimeterId = other,
            ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Propriétaire",
        }));
        Assert.Equal(HttpStatusCode.NotFound, (await member.GetAsync($"/api/configuration-items/{Id(host)}")).StatusCode);
        await Json(await manager.PostAsync($"{Url}/{id}/steps/{hostStep}/start", null));
        await Json(await manager.PostAsync($"{Url}/{id}/steps/{hostStep}/fail", null));

        // Plan, feuille de conduite et journal, lus d'un membre du seul site, ne nomment plus l'hôte (CAR-08).
        var plan = await member.GetStringAsync($"{Url}/{id}/plan");
        Assert.DoesNotContain("hote-deplace", plan);
        Assert.DoesNotContain("hote-deplace", await member.GetStringAsync($"{Url}/{id}/plan?format=csv"));
        var texts = (await Json(await member.GetAsync($"{Url}/{id}/log"))).EnumerateArray().Select(l => l.GetProperty("text").GetString()!).ToList();
        Assert.DoesNotContain(texts, t => t.Contains("hote-deplace"));
        Assert.Contains("Étape en échec : un CI d'un autre périmètre.", texts);
        // Témoin : l'application, restée dans le site, garde son nom.
        Assert.Contains($"appli-{tag}", plan);
    }

    [Fact]
    public async Task SCM_14_SCM_17_SCM_18_reprise_des_services_fin_de_l_operation_et_saisie_apres_coup()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var rh = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"RH {tag}" })));
        // « Messagerie » (Siège) ← application ← VM ← hôte ; « Paie » (périmètre RH, responsable svc.owner) ← son application.
        var host = await Ci(admin, $"hote-{tag}", site);
        var vm = await Ci(admin, $"vm-{tag}", site);
        var app = await Ci(admin, $"appli-{tag}", site);
        var payroll = await Ci(admin, $"paie-{tag}", rh);
        await Hosts(admin, host, vm); await Hosts(admin, vm, app);
        var mail = await Service(admin, $"Messagerie {tag}", site);
        var pay = await Service(admin, $"Paie {tag}", rh);
        await Supports(admin, app, mail); await Supports(admin, payroll, pay);

        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(mail), Id(pay) }, format: "Simulation"))));
        var plan = (await Json(await admin.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().ToList();
        int StepOf(string name) => Id(plan.Single(s => s.GetProperty("title").GetString()!.EndsWith($"{name}-{tag}")));
        var (hostStep, vmStep, appStep, payStep) = (StepOf("hote"), StepOf("vm"), StepOf("appli"), StepOf("paie"));
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag}", site, format: "Simulation", status: "Préparé",
            scenario: "Le site est perdu.", objectives: "Tenir le RTO.", participants: new[] { new { principalType = "User", principalId = memberName } })));
        var recoveryOf = (JsonElement svc) => $"{Url}/{id}/services/{Id(svc)}/recovery";
        // Avant le départ, aucune reprise ne se prononce.
        Assert.Contains("pendant l'opération", await Refusal(await manager.PostAsJsonAsync(recoveryOf(mail), new { dataLossHours = 0 })));
        await Json(await manager.PostAsync($"{Url}/{id}/start", null));

        // SCM-18 : l'opération a été menée sur le papier, partie il y a cinq heures. T0 se corrige avec un motif, jamais dans le futur.
        var now = DateTime.UtcNow;
        var t0 = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc).AddHours(-5);
        Assert.Contains("motif", await Refusal(await manager.PutAsJsonAsync($"{Url}/{id}/start", new { startedAt = t0 })));
        Assert.Contains("futur", await Refusal(await manager.PutAsJsonAsync($"{Url}/{id}/start", new { startedAt = now.AddHours(2), reason = "Erreur." })));
        var corrected = await Json(await manager.PutAsJsonAsync($"{Url}/{id}/start", new { startedAt = t0, reason = "Opération menée sur le papier." }));
        Assert.Equal((t0, true), (corrected.GetProperty("startedAt").GetDateTime(), corrected.GetProperty("startEnteredAfterwards").GetBoolean()));
        // Les instants de chaque étape se saisissent après coup, entre T0 et maintenant ; ils sont marqués tels.
        Task<HttpResponseMessage> Times(int step, double from, double to, string? outcome = "Faite") =>
            manager.PutAsJsonAsync($"{Url}/{id}/steps/{step}/times", new { startedAt = t0.AddMinutes(from), endedAt = t0.AddMinutes(to), outcome });
        Assert.Contains("précéder le départ", await Refusal(await Times(hostStep, -30, 60)));
        Assert.Contains("futur", await Refusal(await Times(hostStep, 10, 60 * 9)));
        Assert.Contains("précéder son début", await Refusal(await Times(hostStep, 60, 10)));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", memberName).PutAsJsonAsync($"{Url}/{id}/steps/{hostStep}/times",
            new { startedAt = t0.AddMinutes(10), endedAt = t0.AddMinutes(60), outcome = "Faite" })).StatusCode);
        var reported = await Json(await Times(hostStep, 10, 60));
        Assert.Equal(("Faite", true, 1), (reported.GetProperty("status").GetString(), reported.GetProperty("enteredAfterwards").GetBoolean(), reported.GetProperty("attempts").GetInt32()));
        await Json(await Times(vmStep, 60, 120));

        // SCM-14 : une étape de la carte encore À faire — la reprise n'est acceptée qu'avec un commentaire, et elle est partielle.
        Assert.Contains("partielle", await Refusal(await manager.PostAsJsonAsync(recoveryOf(mail), new { recoveredAt = t0.AddMinutes(210), dataLossHours = 0.5 })));
        var partial = await Json(await manager.PostAsJsonAsync(recoveryOf(mail), new { recoveredAt = t0.AddMinutes(210), dataLossHours = 0.5, comment = "Reste l'application." }));
        Assert.Equal((true, JsonValueKind.Null), (partial.GetProperty("partial").GetBoolean(), partial.GetProperty("restoredAt").ValueKind));
        // La dernière étape Faite à T0 + 3 h 10, la reprise prononcée à T0 + 3 h 30 : 3,5 heures, complète, validée en 20 minutes.
        await Json(await Times(appStep, 120, 190));
        Assert.Contains("perte de données", await Refusal(await manager.PostAsJsonAsync(recoveryOf(mail), new { recoveredAt = t0.AddMinutes(210) })));
        Assert.Contains("précéder le départ", await Refusal(await manager.PostAsJsonAsync(recoveryOf(mail), new { recoveredAt = t0.AddMinutes(-5), dataLossHours = 0 })));
        var recovered = await Json(await manager.PostAsJsonAsync(recoveryOf(mail), new { recoveredAt = t0.AddMinutes(210), dataLossHours = 0.5 }));
        Assert.Equal((3.5m, 0.5m, false, 20, true), (recovered.GetProperty("recoveryHours").GetDecimal(), recovered.GetProperty("dataLossHours").GetDecimal(),
            recovered.GetProperty("partial").GetBoolean(), recovered.GetProperty("validationMinutes").GetInt32(), recovered.GetProperty("enteredAfterwards").GetBoolean()));
        Assert.Equal("Gestionnaire du périmètre du service", recovered.GetProperty("recoveredAs").GetString());

        // « Paie » est d'un autre périmètre : l'organisateur ne prononce pas sa reprise ; il peut y renoncer, avec un motif.
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.PostAsJsonAsync(recoveryOf(pay), new { dataLossHours = 0 })).StatusCode);
        // SCM-17 : tant qu'un service visé n'est ni repris ni non repris, la fin est refusée.
        Assert.Contains("ni repris ni non repris", await Refusal(await manager.PostAsJsonAsync($"{Url}/{id}/finish", new { result = "Atteint" })));
        Assert.Contains("motif", await Refusal(await manager.PostAsJsonAsync(recoveryOf(pay), new { notRecovered = true })));
        Assert.True((await Json(await manager.PostAsJsonAsync(recoveryOf(pay), new { notRecovered = true, reason = "Hors de portée aujourd'hui." }))).GetProperty("notRecovered").GetBoolean());
        // Son responsable, lui, la prononce, sans voir l'exercice par ailleurs : partielle, son étape n'étant pas faite.
        var owner = api.Client("User", "svc.owner");
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"{Url}/{id}")).StatusCode);
        var byOwner = await Json(await owner.PostAsJsonAsync(recoveryOf(pay), new { dataLossHours = 4, comment = "Paie rejouée à la main." }));
        Assert.Equal(("Responsable du service", true, false, false), (byOwner.GetProperty("recoveredAs").GetString(), byOwner.GetProperty("partial").GetBoolean(),
            byOwner.GetProperty("notRecovered").GetBoolean(), byOwner.GetProperty("enteredAfterwards").GetBoolean()));
        Assert.InRange(byOwner.GetProperty("recoveryHours").GetDecimal(), 5m, 5.2m);

        // La fin : refusée tant qu'une étape est En cours ; réservée à qui mène l'exercice ; avec son résultat.
        await Json(await manager.PostAsJsonAsync($"{Url}/{id}/steps", new { title = "Prévenir la direction" }));
        await Json(await manager.PostAsync($"{Url}/{id}/steps/{payStep}/start", null));
        Assert.Contains("est En cours", await Refusal(await manager.PostAsJsonAsync($"{Url}/{id}/finish", new { result = "Atteint" })));
        await Json(await manager.PostAsync($"{Url}/{id}/steps/{payStep}/fail", null));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", memberName).PostAsJsonAsync($"{Url}/{id}/finish", new { result = "Atteint" })).StatusCode);
        Assert.Contains("Résultat invalide", await Refusal(await manager.PostAsJsonAsync($"{Url}/{id}/finish", new { result = "Bien" })));
        var finished = await Json(await manager.PostAsJsonAsync($"{Url}/{id}/finish", await Finishing(manager, id, "Partiellement atteint")));
        var exercise = finished.GetProperty("exercise");
        Assert.Equal(("Réalisé", "Partiellement atteint", await TodayAsync()), (Status(exercise), exercise.GetProperty("result").GetString(), exercise.GetProperty("performedOn").GetDateTime().Date));
        // La durée est celle de l'opération, fin − T0 ; les étapes restées À faire sont « Non réalisée ».
        Assert.InRange(exercise.GetProperty("durationHours").GetDecimal(), 5m, 5.2m);
        var after = finished.GetProperty("steps").EnumerateArray().ToList();
        Assert.Equal("Non réalisée", after.Single(s => s.GetProperty("title").GetString() == "Prévenir la direction").GetProperty("status").GetString());
        // SCM-06 : un test par étape Faite, daté de la fin de l'étape ; celui du CI de l'autre périmètre n'est pas enregistré.
        Assert.Equal(new bool?[] { true, true, true, false }, new[] { hostStep, vmStep, appStep, payStep }.Select(step => (bool?)after.Single(s => Id(s) == step).GetProperty("testRecorded").GetBoolean()));
        await using (var db = api.Database())
        {
            var zone = await Tafarina.Api.Core.Organisation.OrganisationClock.ZoneAsync(db);
            var test = db.RestorationTests.Single(t => t.ConfigurationItemId == Id(app));
            Assert.Equal(("Réussi", Tafarina.Api.Core.Organisation.OrganisationClock.TodayIn(zone, t0.AddMinutes(190))), (test.Result, test.TestedOn));
            Assert.False(db.RestorationTests.Any(t => t.ConfigurationItemId == Id(payroll)));
        }
        Assert.Contains("Seule une opération En cours", await Refusal(await manager.PostAsJsonAsync($"{Url}/{id}/finish", new { result = "Atteint" })));

        // Le journal a tout noté ; une entrée se date après coup par qui mène l'exercice, entre T0 et maintenant.
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", memberName).PostAsJsonAsync($"{Url}/{id}/log", new { kind = "Décision", text = "x", at = t0.AddMinutes(30) })).StatusCode);
        Assert.Contains("entre le départ", await Refusal(await manager.PostAsJsonAsync($"{Url}/{id}/log", new { kind = "Décision", text = "x", at = t0.AddMinutes(-30) })));
        var late = await Json(await manager.PostAsJsonAsync($"{Url}/{id}/log", new { kind = "Décision", text = "Bascule décidée.", at = t0.AddMinutes(30) }));
        Assert.Equal((t0.AddMinutes(30), true), (late.GetProperty("at").GetDateTime(), late.GetProperty("enteredAfterwards").GetBoolean()));
        var texts = (await Json(await manager.GetAsync($"{Url}/{id}/log"))).EnumerateArray().Select(l => l.GetProperty("text").GetString()!).ToList();
        Assert.Equal("Bascule décidée.", texts[0]);   // la plus ancienne par son instant
        Assert.Contains(texts, t => t.StartsWith("Départ de l'opération (T0) corrigé") && t.EndsWith("Opération menée sur le papier."));
        Assert.Contains(texts, t => t.StartsWith($"Service repris : ") && t.Contains($"Messagerie {tag}, en 3,5 h, reprise complète") && t.Contains("Gestionnaire du périmètre du service"));
        Assert.Contains(texts, t => t.StartsWith("Service non repris : ") && t.Contains("Hors de portée aujourd'hui."));
        Assert.Contains(texts, t => t.StartsWith("Fin de l'opération : Partiellement atteint"));
    }

    [Fact]
    public async Task SCM_30_le_poste_de_pilotage_montre_les_operations_en_cours_de_ses_perimetres()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        // « Messagerie » ← application ← hôte : deux étapes au plan, sans durée de reconstruction.
        var host = await Ci(admin, $"hote-{tag}", site);
        var app = await Ci(admin, $"appli-{tag}", site);
        await Hosts(admin, host, app);
        var mail = await Service(admin, $"Messagerie {tag}", site);
        await Supports(admin, app, mail);

        async Task<int> Prepared(string title)
        {
            var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise(title, site, new[] { Id(mail) }, format: "Simulation"))));
            await Json(await admin.PostAsync($"{Url}/{id}/plan", null));
            await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise(title, site, format: "Simulation", status: "Préparé",
                scenario: "Le site est perdu.", objectives: "Tenir le RTO.", participants: new[] { new { principalType = "User", principalId = memberName } })));
            return id;
        }
        var running = await Prepared($"Simulation {tag}");
        var waiting = await Prepared($"Attente {tag}");
        await Json(await manager.PostAsync($"{Url}/{running}/start", null));

        async Task<List<JsonElement>> Operations(HttpClient c, int? perimeter) =>
            (await Json(await c.GetAsync("/api/continuity/capacity" + (perimeter is { } p ? $"?perimeter={p}" : ""))))
                .GetProperty("operations").EnumerateArray().ToList();

        // Seule l'opération partie est en cours ; un exercice Préparé n'y figure pas.
        var op = (await Operations(manager, site)).Single();
        Assert.Equal(running, Id(op));
        Assert.DoesNotContain(waiting, (await Operations(manager, site)).Select(Id));
        Assert.False(op.GetProperty("real").GetBoolean());
        Assert.Equal((0, 2, 1, 0), (op.GetProperty("done").GetInt32(), op.GetProperty("total").GetInt32(),
            op.GetProperty("aimed").GetInt32(), op.GetProperty("recovered").GetInt32()));
        // Sans durée de reconstruction, la reprise projetée est incomplète : elle n'est pas donnée pour sûre.
        Assert.True(op.GetProperty("incomplete").GetBoolean());
        Assert.False(op.GetProperty("startedAt").ValueKind == JsonValueKind.Null);

        // L'avancement suit les étapes faites.
        var hostStep = Id((await Json(await manager.GetAsync($"{Url}/{running}/plan"))).GetProperty("steps").EnumerateArray()
            .Single(s => s.GetProperty("title").GetString()!.EndsWith($"hote-{tag}")));
        await Json(await manager.PostAsync($"{Url}/{running}/steps/{hostStep}/start", null));
        await Json(await manager.PostAsync($"{Url}/{running}/steps/{hostStep}/finish", null));
        Assert.Equal(1, (await Operations(manager, site)).Single().GetProperty("done").GetInt32());

        // L'Admin la voit sur l'ensemble ; le gestionnaire d'un autre périmètre, non.
        Assert.Contains(running, (await Operations(admin, null)).Select(Id));
        var (_, _, otherName, _, _) = await SiteAsync(Guid.NewGuid().ToString("N")[..6]);
        Assert.DoesNotContain(running, (await Operations(api.Client("User", otherName), null)).Select(Id));
    }

    [Fact]
    public async Task SCM_30_le_poste_de_pilotage_montre_les_preuves_de_ses_services()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        // Un service de niveau 4, prêt à être éprouvé, et un second sans épreuve ; tous deux ont un RTO cible de 4 heures.
        var article = await Json(await admin.PostAsJsonAsync("/api/knowledge", new
        {
            title = $"Reconstruire {tag}", description = "Procédure", articleType = "Solution", content = "1. Restaurer", keywords = "pra", perimeterId = site,
        }));
        var srv = await Ci(admin, $"srv-{tag}", site);
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(srv)}/reconstruction", new { rebuildHours = 2, procedureArticleId = Id(article) }));
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(srv)}/restoration-tests", new { testedOn = (await TodayAsync()).AddDays(-5), result = "Réussi" }));
        var svc = await Service(admin, $"Messagerie {tag}", site);
        await Supports(admin, srv, svc);
        await Service(admin, $"Paie {tag}", site);

        async Task Proof(decimal hours)
        {
            var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag} {hours}", site, new[] { Id(svc) }, format: "Simulation"))));
            var step = Id((await Json(await manager.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().Single());
            await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag} {hours}", site, format: "Simulation", status: "Préparé",
                scenario: "S", objectives: "O", participants: new[] { new { principalType = "User", principalId = memberName } })));
            await Json(await manager.PostAsJsonAsync($"{Url}/{id}/realization", await WithPresences(manager, id, new
            {
                performedOn = await TodayAsync(), durationHours = hours, result = "Atteint",
                services = new[] { new { serviceId = Id(svc), recoveryHours = hours, dataLossHours = 0.5 } }, steps = new[] { new { stepId = step, outcome = "Faite" } },
            })));
        }
        async Task<(int Expected, int Proven, int WithinRto, int ToConfirm)> Proofs()
        {
            var p = (await Json(await manager.GetAsync($"/api/continuity/capacity?perimeter={site}"))).GetProperty("proofs");
            return (p.GetProperty("expected").GetInt32(), p.GetProperty("proven").GetInt32(), p.GetProperty("withinRto").GetInt32(), p.GetProperty("toConfirm").GetInt32());
        }

        Assert.Equal((2, 0, 0, 0), await Proofs());
        // Une épreuve de 3 heures, dans le RTO cible : un service éprouvé depuis 12 mois, son temps de reprise tenu.
        await Proof(3);
        Assert.Equal((2, 1, 1, 0), await Proofs());
        // SCM-37 : un changement Normal mis en œuvre depuis sur un CI de sa carte — sa preuve est à confirmer.
        await using (var db = api.Database())
        {
            var change = new Tafarina.Api.Modules.ChangeEnablement.Change
            {
                Reference = $"CHG-P-{tag}", Title = $"Mise à jour du serveur {tag}", Status = "Mis en œuvre", ChangeType = "Normal", PerimeterId = site,
                ImplementedAt = DateTime.UtcNow, CreatedBy = managerName,
            };
            db.Changes.Add(change);
            await db.SaveChangesAsync();
            db.ItemLinks.Add(new Tafarina.Api.Core.Links.ItemLink { FromType = "change", FromId = change.Id, ToType = "ci", ToId = Id(srv), CreatedBy = managerName });
            await db.SaveChangesAsync();
        }
        Assert.Equal((2, 1, 1, 1), await Proofs());
        // Une nouvelle épreuve de 6 heures, au-delà du RTO cible : toujours éprouvé depuis 12 mois, mais le temps de reprise n'est plus tenu.
        await Proof(6);
        Assert.Equal((2, 1, 0, 0), await Proofs());
    }

    [Fact]
    public async Task SCM_30_le_poste_de_pilotage_montre_les_perimetres_exerces_en_crise()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        // Un second site, géré par le même gestionnaire : le champ sans périmètre choisi compte les deux.
        var other = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag} bis" })));
        await using (var db = api.Database())
        {
            db.PerimeterAssignments.Add(new PerimeterAssignment
            {
                PerimeterId = other, PrincipalType = "User", PrincipalId = managerName, PrincipalDisplayName = managerName, Role = "Manager",
            });
            await db.SaveChangesAsync();
        }
        async Task<(int Perimeters, int Exercised, string Missing)> Crises(string query = "")
        {
            var c = (await Json(await manager.GetAsync($"/api/continuity/capacity{query}"))).GetProperty("crises");
            return (c.GetProperty("perimeters").GetInt32(), c.GetProperty("exercised").GetInt32(),
                string.Join(" ", c.GetProperty("missing").EnumerateArray().Select(Id)));
        }
        async Task<int> Prepared(int perimeter, string title)
        {
            var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise(title, perimeter, type: "Crise"))));
            await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise(title, perimeter, type: "Crise", status: "Préparé", scenario: "S", objectives: "O",
                participants: new[] { new { principalType = "User", principalId = memberName } })));
            return id;
        }

        Assert.Equal((2, 0, $"{site} {other}"), await Crises());
        // Une Crise préparée, pas encore réalisée, ne compte pas.
        await Prepared(other, $"Crise {tag} bis");
        Assert.Equal((2, 0, $"{site} {other}"), await Crises());
        // Une Crise Sur table réalisée aujourd'hui sur le premier site : il est exercé, le second reste à exercer.
        var done = await Prepared(site, $"Crise {tag}");
        await Json(await manager.PostAsJsonAsync($"{Url}/{done}/realization",
            await WithPresences(manager, done, new { performedOn = await TodayAsync(), durationHours = 2, result = "Atteint" })));
        Assert.Equal((2, 1, $"{other}"), await Crises());
        var missing = (await Json(await manager.GetAsync("/api/continuity/capacity"))).GetProperty("crises").GetProperty("missing").EnumerateArray().Single();
        Assert.Equal(($"Site {tag} bis", JsonValueKind.Null), (missing.GetProperty("name").GetString(), missing.GetProperty("lastCrisisOn").ValueKind));
        // Sur le seul premier site : exercé, rien ne manque.
        Assert.Equal((1, 1, ""), await Crises($"?perimeter={site}"));
    }

    [Fact]
    public async Task SCM_30_le_poste_de_pilotage_montre_les_constats_sans_suite_et_les_suites_en_retard()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (_, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        async Task<(int Open, string Exercises, int Late, string Improvements)> Findings()
        {
            var f = (await Json(await manager.GetAsync($"/api/continuity/capacity?perimeter={site}"))).GetProperty("findings");
            return (f.GetProperty("open").GetInt32(), string.Join(" ", f.GetProperty("exercises").EnumerateArray().Select(e => $"{Id(e)}:{e.GetProperty("open").GetInt32()}")),
                f.GetProperty("late").GetInt32(), string.Join(" ", f.GetProperty("improvements").EnumerateArray().Select(Id)));
        }
        async Task<int> Realized(string title)
        {
            var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise(title, site, type: "Crise"))));
            await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise(title, site, type: "Crise", status: "Préparé", scenario: "S", objectives: "O",
                participants: new[] { new { principalType = "User", principalId = memberName } })));
            await Json(await manager.PostAsJsonAsync($"{Url}/{id}/realization",
                await WithPresences(manager, id, new { performedOn = await TodayAsync(), durationHours = 2, result = "Partiellement atteint" })));
            return id;
        }

        Assert.Equal((0, "", 0, ""), await Findings());
        // Deux constats sans suite sur un exercice réalisé : il est nommé, avec leur nombre.
        var id = await Realized($"Crise {tag}");
        var findings = $"{Url}/{id}/findings";
        var minor = Id(await Json(await manager.PostAsJsonAsync(findings, new { text = "Les numéros d'astreinte étaient périmés." })));
        var major = Id(await Json(await manager.PostAsJsonAsync(findings, new { text = "Aucune cellule de crise désignée.", severity = "Majeur" })));
        Assert.Equal((2, $"{id}:2", 0, ""), await Findings());
        // Un constat accepté a sa suite ; l'autre reçoit une amélioration, sans échéance : rien n'est en retard.
        await Json(await manager.PutAsJsonAsync($"{findings}/{minor}", new { accepted = true, acceptanceReason = "Liste refaite depuis." }));
        var improvement = (await Json(await manager.PostAsync($"{findings}/{major}/improvement", null))).GetProperty("linkedId").GetInt32();
        Assert.Equal((0, "", 0, ""), await Findings());
        // L'échéance de l'amélioration passe : la suite est en retard ; réalisée, elle ne l'est plus.
        var today = await TodayAsync();
        await using (var db = api.Database())
        {
            var i = await db.Improvements.SingleAsync(x => x.Id == improvement);
            i.DueDate = today.AddDays(-1);
            await db.SaveChangesAsync();
        }
        Assert.Equal((0, "", 1, $"{improvement}"), await Findings());
        await using (var db = api.Database())
        {
            var i = await db.Improvements.SingleAsync(x => x.Id == improvement);
            i.Status = "Réalisée";
            await db.SaveChangesAsync();
        }
        Assert.Equal((0, "", 0, ""), await Findings());
        // Un exercice annulé n'a plus de suite à donner : son constat ne compte pas.
        var cancelled = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Crise {tag} bis", site, type: "Crise"))));
        await Json(await manager.PostAsJsonAsync($"{Url}/{cancelled}/findings", new { text = "Constat d'un exercice abandonné." }));
        Assert.Equal((1, $"{cancelled}:1", 0, ""), await Findings());
        await using (var db = api.Database())
        {
            var e = await db.ContinuityExercises.SingleAsync(x => x.Id == cancelled);
            e.Status = "Annulé";
            await db.SaveChangesAsync();
        }
        Assert.Equal((0, "", 0, ""), await Findings());
    }

    [Fact]
    public async Task SCM_30_le_poste_de_pilotage_montre_le_declare_de_la_derniere_evaluation_NIS2_validee()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, _) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var other = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Autre {tag}" })));
        // Le déclaré du site : la référence de son évaluation, puis le score de chaque thématique, « - » sans réponse notée.
        async Task<string> Declared()
        {
            var lines = (await Json(await manager.GetAsync($"/api/continuity/capacity?perimeter={site}"))).GetProperty("declared");
            var d = Assert.Single(lines.EnumerateArray());
            Assert.Equal(site, d.GetProperty("perimeterId").GetInt32());
            if (d.GetProperty("assessment").ValueKind == JsonValueKind.Null) return "aucune";
            return d.GetProperty("assessment").GetProperty("reference").GetString() + " " + string.Join(" ", d.GetProperty("themes").EnumerateArray()
                .Select(t => t.GetProperty("percent") is { ValueKind: JsonValueKind.Number } p ? p.GetDouble().ToString(System.Globalization.CultureInfo.InvariantCulture) : "-"));
        }
        // Une évaluation du périmètre donné, ses réponses par thématique (un score par exigence, dans l'ordre du questionnaire).
        async Task<(int Id, string Reference)> Evaluate(int perimeter, Dictionary<string, int?[]> answers)
        {
            var created = await Json(await admin.PostAsJsonAsync("/api/assessments", new
            {
                title = $"NIS 2 {tag}", description = "Périmètre évalué", entityCategory = Tafarina.Api.Modules.ComplianceAssessment.Assessment.Essential, perimeterId = perimeter,
            }));
            var id = Id(created);
            var themes = (await Json(await admin.GetAsync($"/api/assessments/{id}/questionnaire"))).GetProperty("objectives").EnumerateArray()
                .SelectMany(o => o.GetProperty("themes").EnumerateArray()).ToList();
            foreach (var (theme, scores) in answers)
            {
                var requirements = themes.Where(t => t.GetProperty("theme").GetString() == theme)
                    .SelectMany(t => t.GetProperty("requirements").EnumerateArray()).Select(Id).ToList();
                for (var k = 0; k < scores.Length; k++)
                    await Json(await admin.PutAsJsonAsync($"/api/assessments/{id}/responses/{requirements[k]}", scores[k] is { } score
                        ? new { score = (int?)score, notApplicable = false, justification = "" } : new { score = (int?)null, notApplicable = true, justification = "Hors champ" }));
            }
            return (id, created.GetProperty("reference").GetString()!);
        }
        // Validée à la date donnée : ses exigences sont figées comme à la validation (NIS-18).
        async Task Validate(int id, DateTime at)
        {
            await using var db = api.Database();
            var a = await db.Assessments.SingleAsync(x => x.Id == id);
            (a.Status, a.ValidatedAt, a.ValidatedBy) = ("Validée", at, "Validation de test");
            await AssessmentReferential.AlignAsync(db, a);
            await db.SaveChangesAsync();
        }

        // Rien de validé : le site n'a rien déclaré.
        Assert.Equal("aucune", await Declared());
        // Continuité : 3 et 0, 50 % ; crise : 2, 66,7 % ; exercices : une seule réponse, non applicable, aucun score.
        var first = await Evaluate(site, new()
        {
            ["Continuité et reprise d'activité"] = [3, 0], ["Gestion de crise"] = [2], ["Exercices, tests et entraînements"] = [null],
        });
        Assert.Equal("aucune", await Declared());
        await Validate(first.Id, DateTime.UtcNow.AddDays(-30));
        Assert.Equal($"{first.Reference} 50 66.7 -", await Declared());
        // Ces thématiques ensemble (NIS-10) : 3, 0 et 2 sur 9, 55,6 %, chaque exigence pesant autant ; la moyenne des scores dirait 58,4.
        var together = (await Json(await manager.GetAsync($"/api/continuity/capacity?perimeter={site}"))).GetProperty("declared")[0];
        Assert.Equal(55.6, together.GetProperty("percent").GetDouble());
        // Une évaluation plus récente, encore en cours, ne remplace pas la dernière validée ; validée, elle la remplace.
        var second = await Evaluate(site, new() { ["Continuité et reprise d'activité"] = [3], ["Exercices, tests et entraînements"] = [1] });
        Assert.Equal($"{first.Reference} 50 66.7 -", await Declared());
        await Validate(second.Id, DateTime.UtcNow.AddDays(-1));
        Assert.Equal($"{second.Reference} 100 - 33.3", await Declared());
        // L'évaluation validée d'un autre périmètre, plus récente encore, ne compte pas pour le site.
        var elsewhere = await Evaluate(other, new() { ["Gestion de crise"] = [3] });
        await Validate(elsewhere.Id, DateTime.UtcNow);
        Assert.Equal($"{second.Reference} 100 - 33.3", await Declared());
        // L'Admin, sur l'ensemble, voit chaque périmètre avec la sienne.
        var all = (await Json(await admin.GetAsync("/api/continuity/capacity"))).GetProperty("declared").EnumerateArray()
            .Where(d => d.GetProperty("perimeterId").GetInt32() is var p && (p == site || p == other))
            .ToDictionary(d => d.GetProperty("perimeterId").GetInt32(), d => d.GetProperty("assessment").GetProperty("id").GetInt32());
        Assert.Equal(new Dictionary<int, int> { [site] = second.Id, [other] = elsewhere.Id }, all);
    }

    [Fact]
    public async Task SCM_30_une_suite_en_retard_d_un_perimetre_qu_on_ne_voit_pas_est_comptee_sans_etre_nommee()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var other = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Autre {tag}" })));
        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Crise {tag}", site, type: "Crise"))));
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Crise {tag}", site, type: "Crise", status: "Préparé", scenario: "S", objectives: "O",
            participants: new[] { new { principalType = "User", principalId = memberName } })));
        await Json(await manager.PostAsJsonAsync($"{Url}/{id}/realization",
            await WithPresences(manager, id, new { performedOn = await TodayAsync(), durationHours = 2, result = "Partiellement atteint" })));
        var finding = Id(await Json(await manager.PostAsJsonAsync($"{Url}/{id}/findings", new { text = "Aucune cellule de crise désignée.", severity = "Majeur" })));
        var improvement = (await Json(await manager.PostAsync($"{Url}/{id}/findings/{finding}/improvement", null))).GetProperty("linkedId").GetInt32();
        await using (var db = api.Database())
        {
            var i = await db.Improvements.SingleAsync(x => x.Id == improvement);
            (i.Title, i.DueDate) = ($"Titre confidentiel {tag}", (await TodayAsync()).AddDays(-1));
            await db.SaveChangesAsync();
        }
        async Task<(string Body, JsonElement Findings)> Read()
        {
            var body = await (await manager.GetAsync($"/api/continuity/capacity?perimeter={site}")).Content.ReadAsStringAsync();
            return (body, JsonDocument.Parse(body).RootElement.GetProperty("findings"));
        }

        // Témoin : vue du gestionnaire, la suite en retard est nommée, vers sa fiche.
        var (_, seen) = await Read();
        Assert.Equal(1, seen.GetProperty("late").GetInt32());
        var named = Assert.Single(seen.GetProperty("improvements").EnumerateArray());
        Assert.Equal(improvement, Id(named));
        Assert.Contains("confidentiel", named.GetProperty("title").GetString());

        // L'amélioration passe dans un périmètre que le gestionnaire ne voit pas : sa fiche lui est refusée…
        await using (var db = api.Database())
        {
            (await db.Improvements.SingleAsync(x => x.Id == improvement)).PerimeterId = other;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.NotFound, (await manager.GetAsync($"/api/improvements/{improvement}")).StatusCode);
        // … et le poste de pilotage la compte toujours, comme les indicateurs (SCM-33), sans la nommer ni y mener.
        var (body, hidden) = await Read();
        Assert.DoesNotContain("confidentiel", body);
        Assert.Equal(1, hidden.GetProperty("late").GetInt32());
        var row = Assert.Single(hidden.GetProperty("improvements").EnumerateArray());
        Assert.Equal(0, Id(row));
        Assert.Equal("", row.GetProperty("reference").GetString());
        Assert.Equal("Amélioration d'un autre périmètre", row.GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("dueDate").ValueKind);
        Assert.True(row.GetProperty("hidden").GetBoolean());
        // L'Admin, qui voit tout, la lit nommée.
        var all = (await Json(await admin.GetAsync($"/api/continuity/capacity?perimeter={site}"))).GetProperty("findings");
        Assert.Equal(improvement, Id(Assert.Single(all.GetProperty("improvements").EnumerateArray())));
    }

    [Fact]
    public async Task SCM_16_activation_reelle_ouverte_depuis_un_incident_majeur()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var app = await Ci(admin, $"appli-{tag}", site);
        var mail = await Service(admin, $"Messagerie {tag}", site);
        await Supports(admin, app, mail);
        var other = await Ci(admin, $"appli-paie-{tag}", site);
        var pay = await Service(admin, $"Paie {tag}", site);
        await Supports(admin, other, pay);
        object Incident(string title, bool major, int? serviceId) => new
        {
            title, description = "d", impact = "Élevé", urgency = "Élevée", category = "", affectedService = "", isMajor = major, perimeterId = site, serviceId,
            ownerType = "User", ownerId = managerName, ownerDisplayName = managerName,
        };
        var major = await Json(await manager.PostAsJsonAsync("/api/incidents", Incident($"Messagerie arrêtée {tag}", true, Id(mail))));
        var minor = await Json(await manager.PostAsJsonAsync("/api/incidents", Incident($"Lenteur {tag}", false, Id(mail))));
        var bare = await Json(await manager.PostAsJsonAsync("/api/incidents", Incident($"Panne sans service {tag}", true, null)));
        string Activation(JsonElement incident) => $"/api/incidents/{Id(incident)}/activation";

        // Réservée aux gestionnaires du périmètre de l'incident, devant un incident majeur qui vise au moins un service.
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", memberName).PostAsJsonAsync(Activation(major), new { })).StatusCode);
        Assert.Contains("incident majeur", await Refusal(await manager.PostAsJsonAsync(Activation(minor), new { })));
        Assert.Contains("au moins un service", await Refusal(await manager.PostAsJsonAsync(Activation(bare), new { })));
        Assert.Contains("motif", await Refusal(await manager.PostAsJsonAsync(Activation(major), new { startedAt = DateTime.UtcNow.AddHours(-3) })));

        // Ouverte : En cours d'emblée, au format « Activation réelle », elle vise le service de l'incident et part de sa création.
        var opened = await Json(await manager.PostAsJsonAsync(Activation(major), new { }));
        var id = Id(opened);
        Assert.Equal(("En cours", "Reprise", "Activation réelle", Id(major)), (Status(opened), opened.GetProperty("type").GetString(), opened.GetProperty("format").GetString(),
            opened.GetProperty("incidentId").GetInt32()));
        Assert.Equal(Id(mail), Id(opened.GetProperty("services").EnumerateArray().Single()));
        // À la milliseconde : la base garde les instants à la microseconde, la réponse de la création à 100 nanosecondes.
        Assert.Equal(major.GetProperty("createdAt").GetDateTime(), opened.GetProperty("startedAt").GetDateTime(), TimeSpan.FromMilliseconds(1));
        Assert.Equal(JsonValueKind.Null, opened.GetProperty("plannedOn").ValueKind);
        // L'incident la cite, par son lien ; son plan est dressé ; une seule activation En cours par incident.
        await using (var db = api.Database())
            Assert.True(db.ItemLinks.Any(l => l.FromType == "exercise" && l.FromId == id && l.ToType == "incident" && l.ToId == Id(major)));
        Assert.EndsWith($"appli-{tag}", (await Json(await manager.GetAsync($"{Url}/{id}/plan"))).GetProperty("steps").EnumerateArray().Single().GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await manager.PostAsJsonAsync(Activation(major), new { })).StatusCode);

        // Elle se complète en cours d'opération : un service ajouté, et son étape avec lui ; son format ne change pas.
        object Update(string format, object serviceIds) => new
        {
            title = opened.GetProperty("title").GetString(), type = "Reprise", format, scenarioKind = "Autre", perimeterId = site, serviceIds,
            scenario = opened.GetProperty("scenario").GetString(), objectives = opened.GetProperty("objectives").GetString(),
        };
        Assert.Contains("garde son format", await Refusal(await manager.PutAsJsonAsync($"{Url}/{id}", Update("Simulation", new[] { Id(mail) }))));
        var widened = await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Update("Activation réelle", new[] { Id(mail), Id(pay) })));
        Assert.Equal(2, widened.GetProperty("services").GetArrayLength());
        Assert.Equal(2, (await Json(await manager.GetAsync($"{Url}/{id}/plan"))).GetProperty("steps").GetArrayLength());

        // Le tableau de conduite se lit de qui voit l'exercice : deux étapes prêtes, deux services à l'état calculé.
        var conduct = await Json(await api.Client("User", memberName).GetAsync($"{Url}/{id}/conduct"));
        var table = conduct.GetProperty("table");
        Assert.Equal((0, 2, 2), (table.GetProperty("done").GetInt32(), table.GetProperty("total").GetInt32(), table.GetProperty("ready").GetArrayLength()));
        Assert.Equal(2, table.GetProperty("services").GetArrayLength());
        Assert.Contains("Activation réelle ouverte", conduct.GetProperty("log").EnumerateArray().Single().GetProperty("text").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client("User", $"ailleurs.{tag}").GetAsync($"{Url}/{id}/conduct")).StatusCode);

        // Elle ne figure pas au programme parmi les exercices prévus, mais à part ; elle suit ensuite le cycle commun.
        var programme = await Json(await manager.GetAsync($"{Url}/programme?perimeter={site}&year={major.GetProperty("createdAt").GetDateTime().Year}"));
        Assert.Equal((0, id), (programme.GetProperty("counts").GetProperty("total").GetInt32(), Id(programme.GetProperty("activations").EnumerateArray().Single())));
        foreach (var svc in new[] { mail, pay })
            await Json(await manager.PostAsJsonAsync($"{Url}/{id}/services/{Id(svc)}/recovery", new { notRecovered = true, reason = "Reprise manuelle hors plan." }));
        Assert.Equal("Réalisé", Status((await Json(await manager.PostAsJsonAsync($"{Url}/{id}/finish", await Finishing(manager, id, "Non atteint")))).GetProperty("exercise")));
        // Terminée, l'incident peut en rouvrir une.
        Assert.Equal("En cours", Status(await Json(await manager.PostAsJsonAsync(Activation(major), new { startedAt = DateTime.UtcNow.AddMinutes(-20), reason = "Seconde interruption." }))));
    }

    [Fact]
    public async Task SCM_27_reglages_de_la_pratique_lus_de_tous_regles_par_l_Admin_et_traces()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var admin = api.Client("Admin", $"admin.{tag}");
        var user = api.Client("User", $"agent.{tag}");
        const string url = "/api/settings/continuity";
        // Chacun lit les réglages ; seul l'Admin les change, dans leurs bornes.
        var read = await Json(await user.GetAsync(url));
        Assert.Equal("Élevée", read.GetProperty("proofCriticality").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await user.PutAsJsonAsync(url, new { feedbackDays = 45 })).StatusCode);
        foreach (var body in new object[] { new { durationGapPercent = 4 }, new { durationGapPercent = 101 }, new { offlineKitDays = 29 }, new { feedbackDays = 91 }, new { proofCriticality = "Vitale" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(url, body)).StatusCode);
        var before = read.GetProperty("feedbackDays").GetInt32();
        try
        {
            var set = await Json(await admin.PutAsJsonAsync(url, new { feedbackDays = 45, proofCriticality = "Toutes" }));
            Assert.Equal((45, "Toutes"), (set.GetProperty("feedbackDays").GetInt32(), set.GetProperty("proofCriticality").GetString()));
            // Un champ absent ne change pas ; chaque changement est au journal d'audit.
            Assert.Equal(read.GetProperty("durationGapPercent").GetInt32(), set.GetProperty("durationGapPercent").GetInt32());
            await using var db = api.Database();
            Assert.True(db.AuditEntries.Any(a => a.Reference == "Continuité" && a.Field == "feedbackDays" && a.NewValue == "45" && a.Author == $"admin.{tag}"));
            Assert.True(db.AuditEntries.Any(a => a.Reference == "Continuité" && a.Field == "proofCriticality" && a.NewValue == "Toutes"));
        }
        finally { await admin.PutAsJsonAsync(url, new { feedbackDays = before, proofCriticality = "Élevée" }); }
    }

    [Fact]
    public async Task SCM_14_SCM_17_SCM_20_quatre_yeux_durees_a_revoir_et_ecarts_mesures()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, secondName, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        // Hôte (2 h) puis application (1 h) : durée estimée de 3 heures, pour un service au RTO cible de 4 heures et au RPO de 1 heure.
        var host = await Ci(admin, $"hote-{tag}", site);
        var app = await Ci(admin, $"appli-{tag}", site);
        await Hosts(admin, host, app);
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(host)}/reconstruction", new { rebuildHours = 2 }));
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(app)}/reconstruction", new { rebuildHours = 1 }));
        var svc = await Service(admin, $"Messagerie {tag}", site);
        await Supports(admin, app, svc);
        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(svc) }, format: "Simulation"))));
        var steps = (await Json(await manager.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().Select(Id).ToList();   // hôte, application
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag}", site, format: "Simulation", status: "Préparé",
            scenario: "S", objectives: "O", participants: new[] { new { principalType = "User", principalId = memberName } })));
        await Json(await manager.PostAsync($"{Url}/{id}/start", null));
        var now = DateTime.UtcNow;
        var t0 = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc).AddHours(-6);
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/start", new { startedAt = t0, reason = "Sur le papier." }));
        // L'hôte, prévu pour 2 heures, est Fait en 3 ; l'application, prévue pour 1 heure, en 1.
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{steps[0]}/times", new { startedAt = t0, endedAt = t0.AddHours(3), outcome = "Faite" }));
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{steps[1]}/times", new { startedAt = t0.AddHours(3), endedAt = t0.AddHours(4), outcome = "Faite" }));

        // SCM-14 : les quatre yeux réglés, l'organisateur ne prononce plus la reprise ; un autre gestionnaire du périmètre, si.
        var recovery = new { recoveredAt = t0.AddHours(5), dataLossHours = 2 };
        await Json(await admin.PutAsJsonAsync("/api/settings/continuity", new { fourEyes = true }));
        try
        {
            Assert.Contains("quatre yeux", await Refusal(await manager.PostAsJsonAsync($"{Url}/{id}/services/{Id(svc)}/recovery", recovery), HttpStatusCode.Forbidden));
            // #829 : le tableau de conduite le dit à l'organisateur avant qu'il ne saisisse la reprise ; pas aux autres.
            Assert.True((await Json(await manager.GetAsync($"{Url}/{id}/conduct"))).GetProperty("exercise").GetProperty("organizerBarredFromRecovery").GetBoolean());
            Assert.False((await Json(await api.Client("User", secondName).GetAsync($"{Url}/{id}/conduct"))).GetProperty("exercise").GetProperty("organizerBarredFromRecovery").GetBoolean());
            // Renoncer reste possible à l'organisateur : ce n'est pas une validation.
            await Json(await manager.PostAsJsonAsync($"{Url}/{id}/services/{Id(svc)}/recovery", new { notRecovered = true, reason = "En attente du second regard." }));
            var bySecond = await Json(await api.Client("User", secondName).PostAsJsonAsync($"{Url}/{id}/services/{Id(svc)}/recovery", recovery));
            Assert.Equal((5m, false), (bySecond.GetProperty("recoveryHours").GetDecimal(), bySecond.GetProperty("notRecovered").GetBoolean()));
        }
        finally { await admin.PutAsJsonAsync("/api/settings/continuity", new { fourEyes = false }); }
        Assert.False((await Json(await manager.GetAsync($"{Url}/{id}/conduct"))).GetProperty("exercise").GetProperty("organizerBarredFromRecovery").GetBoolean());

        // SCM-17 : à la fin, la durée réelle de chaque étape Faite ; au-delà de 25 % d'écart, elle est à revoir.
        var finished = await Json(await manager.PostAsJsonAsync($"{Url}/{id}/finish", await Finishing(manager, id, "Partiellement atteint")));
        var after = finished.GetProperty("steps").EnumerateArray().ToList();
        Assert.Equal((3m, "À revoir"), (after[0].GetProperty("measuredHours").GetDecimal(), after[0].GetProperty("durationReview").GetString()));
        Assert.Equal((1m, JsonValueKind.Null), (after[1].GetProperty("measuredHours").GetDecimal(), after[1].GetProperty("durationReview").ValueKind));
        // SCM-20 : 5 heures mesurées pour un RTO cible de 4 ; 2 heures de données perdues pour un RPO de 1 ; 3 heures estimées, à revoir.
        var aimed = finished.GetProperty("exercise").GetProperty("services")[0];
        Assert.Equal(3m, aimed.GetProperty("estimatedHours").GetDecimal());
        var gaps = aimed.GetProperty("gaps").EnumerateArray().Select(g => g.GetString()!).ToList();
        Assert.Equal(3, gaps.Count);
        Assert.Contains(gaps, g => g.Contains("au-delà du RTO cible (4 h)"));
        Assert.Contains(gaps, g => g.Contains("au-delà du RPO cible (1 h)"));
        Assert.Contains(gaps, g => g.Contains("au-delà de la durée estimée (3 h) : estimation à revoir"));

        // La fiche de reconstruction de l'hôte affiche la durée mesurée, à revoir ; qui peut modifier le CI la retient d'un geste.
        var card = await Json(await manager.GetAsync($"/api/configuration-items/{Id(host)}/reconstruction"));
        var due = card.GetProperty("durationsToReview").EnumerateArray().Single();
        Assert.Equal((steps[0], 3m, 2m, id), (due.GetProperty("stepId").GetInt32(), due.GetProperty("measuredHours").GetDecimal(), due.GetProperty("plannedHours").GetDecimal(),
            due.GetProperty("exerciseId").GetInt32()));
        Assert.Equal(0, (await Json(await manager.GetAsync($"/api/configuration-items/{Id(app)}/reconstruction"))).GetProperty("durationsToReview").GetArrayLength());
        var review = $"{Url}/{id}/steps/{steps[0]}/duration-review";
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", memberName).PostAsJsonAsync(review, new { retain = true })).StatusCode);
        var retained = await Json(await manager.PostAsJsonAsync(review, new { retain = true }));
        Assert.Equal(("Retenue", 3m), (retained.GetProperty("durationReview").GetString(), retained.GetProperty("rebuildHours").GetDecimal()));
        card = await Json(await manager.GetAsync($"/api/configuration-items/{Id(host)}/reconstruction"));
        Assert.Equal((3m, 0), (card.GetProperty("rebuildHours").GetDecimal(), card.GetProperty("durationsToReview").GetArrayLength()));
        Assert.Contains("pas de durée mesurée à revoir", await Refusal(await manager.PostAsJsonAsync(review, new { retain = false })));
        Assert.Contains("pas de durée mesurée à revoir", await Refusal(await manager.PostAsJsonAsync($"{Url}/{id}/steps/{steps[1]}/duration-review", new { retain = true })));
    }

    [Fact]
    public async Task SCM_18_une_etape_corrigee_apres_coup_recalcule_la_reprise_et_la_duree_mesuree()
    {
        // #928 : corriger l'issue ou les instants d'une étape, après la reprise ou après la fin, recalcule ce qui en dérive.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var host = await Ci(admin, $"hote-{tag}", site);
        var app = await Ci(admin, $"appli-{tag}", site);
        await Hosts(admin, host, app);
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(host)}/reconstruction", new { rebuildHours = 2 }));
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(app)}/reconstruction", new { rebuildHours = 1 }));
        var svc = await Service(admin, $"Messagerie {tag}", site);
        await Supports(admin, app, svc);
        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(svc) }, format: "Simulation"))));
        var steps = (await Json(await manager.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().Select(Id).ToList();   // hôte, application
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag}", site, format: "Simulation", status: "Préparé",
            scenario: "S", objectives: "O", participants: new[] { new { principalType = "User", principalId = memberName } })));
        await Json(await manager.PostAsync($"{Url}/{id}/start", null));
        var now = DateTime.UtcNow;
        var t0 = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc).AddHours(-6);
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/start", new { startedAt = t0, reason = "Sur le papier." }));
        async Task<JsonElement> Times(int step, double from, double to, string outcome) =>
            await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{step}/times", new { startedAt = t0.AddHours(from), endedAt = t0.AddHours(to), outcome }));
        async Task<JsonElement> Aimed() => (await Json(await manager.GetAsync($"{Url}/{id}"))).GetProperty("services")[0];
        // L'hôte, prévu pour 2 heures, est Fait en 3 ; l'application, prévue pour 1 heure, en 1 : reprise complète, remise en état à T0 + 4 h.
        await Times(steps[0], 0, 3, "Faite");
        await Times(steps[1], 3, 4, "Faite");
        var recovered = await Json(await manager.PostAsJsonAsync($"{Url}/{id}/services/{Id(svc)}/recovery", new { recoveredAt = t0.AddHours(5), dataLossHours = 0 }));
        Assert.Equal((false, t0.AddHours(4)), (recovered.GetProperty("partial").GetBoolean(), recovered.GetProperty("restoredAt").GetDateTime()));
        var finished = await Json(await manager.PostAsJsonAsync($"{Url}/{id}/finish", await Finishing(manager, id, "Atteint")));
        Assert.Equal((3m, "À revoir"), (finished.GetProperty("steps")[0].GetProperty("measuredHours").GetDecimal(), finished.GetProperty("steps")[0].GetProperty("durationReview").GetString()));

        // Après la fin, l'hôte corrigé à 2 heures : sa durée mesurée suit, et n'est plus à revoir.
        var hostStep = await Times(steps[0], 0, 2, "Faite");
        Assert.Equal((2m, JsonValueKind.Null), (hostStep.GetProperty("measuredHours").GetDecimal(), hostStep.GetProperty("durationReview").ValueKind));
        // L'application corrigée à 2 h 30 : durée mesurée et écart recalculés, remise en état déplacée à sa nouvelle fin.
        var appStep = await Times(steps[1], 2, 4.5, "Faite");
        Assert.Equal((2.5m, "À revoir"), (appStep.GetProperty("measuredHours").GetDecimal(), appStep.GetProperty("durationReview").GetString()));
        Assert.Equal((false, t0.AddHours(4.5)), ((await Aimed()).GetProperty("partial").GetBoolean(), (await Aimed()).GetProperty("restoredAt").GetDateTime()));

        // L'application corrigée En échec : la reprise repasse partielle, sans remise en état, et le journal nomme l'étape.
        appStep = await Times(steps[1], 2, 4.5, "En échec");
        Assert.Equal((JsonValueKind.Null, JsonValueKind.Null), (appStep.GetProperty("measuredHours").ValueKind, appStep.GetProperty("durationReview").ValueKind));
        var aimed = await Aimed();
        Assert.Equal((true, JsonValueKind.Null), (aimed.GetProperty("partial").GetBoolean(), aimed.GetProperty("restoredAt").ValueKind));
        var texts = (await Json(await manager.GetAsync($"{Url}/{id}/log"))).EnumerateArray().Select(l => l.GetProperty("text").GetString()!).ToList();
        Assert.Contains(texts, t => t.StartsWith("Reprise repassée partielle : ") && t.Contains($"Messagerie {tag}") && t.Contains($"appli-{tag}"));
        // Corrigée de nouveau en Faite, l'étape ne rend pas la reprise complète : celle-ci se prononce de nouveau (SCM-14).
        await Times(steps[1], 2, 4.5, "Faite");
        Assert.True((await Aimed()).GetProperty("partial").GetBoolean());
    }

    [Fact]
    public async Task SCM_06_un_test_de_restauration_d_exercice_garde_son_etape()
    {
        // #928 (option B) : le test qu'une étape enregistre garde cette étape, pour être remplacé si son issue est corrigée
        // après la fin ; un test saisi sur le CI n'en a pas.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var host = await Ci(admin, $"hote-{tag}", site);
        var app = await Ci(admin, $"appli-{tag}", site);
        await Hosts(admin, host, app);
        var svc = await Service(admin, $"Messagerie {tag}", site);
        await Supports(admin, app, svc);
        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(svc) }, format: "Simulation"))));
        var steps = (await Json(await manager.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().Select(Id).ToList();   // hôte, application
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag}", site, format: "Simulation", status: "Préparé",
            scenario: "S", objectives: "O", participants: new[] { new { principalType = "User", principalId = memberName } })));
        await Json(await manager.PostAsync($"{Url}/{id}/start", null));
        var now = DateTime.UtcNow;
        var t0 = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc).AddHours(-6);
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/start", new { startedAt = t0, reason = "Sur le papier." }));
        async Task Times(int step, double from, double to, string outcome) =>
            await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{step}/times", new { startedAt = t0.AddHours(from), endedAt = t0.AddHours(to), outcome }));
        await Times(steps[0], 0, 2, "Faite");
        await Times(steps[1], 2, 3, "Faite");
        await Json(await manager.PostAsJsonAsync($"{Url}/{id}/services/{Id(svc)}/recovery", new { recoveredAt = t0.AddHours(4), dataLossHours = 0 }));
        var finished = await Json(await manager.PostAsJsonAsync($"{Url}/{id}/finish", await Finishing(manager, id, "Atteint")));
        Assert.True(finished.GetProperty("steps")[1].GetProperty("testRecorded").GetBoolean());
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(app)}/restoration-tests", new { testedOn = t0.Date, result = "Réussi", comment = "Test manuel" }));

        await using var db = api.Database();
        var tests = await db.RestorationTests.AsNoTracking().Where(t => t.ConfigurationItemId == Id(host) || t.ConfigurationItemId == Id(app))
            .Select(t => new { t.ConfigurationItemId, t.Result, t.Comment, t.ExerciseStepId }).ToListAsync();
        Assert.Equal(steps[0], tests.Single(t => t.ConfigurationItemId == Id(host)).ExerciseStepId);
        Assert.Equal((steps[1], "Réussi"), tests.Where(t => t.ConfigurationItemId == Id(app) && t.Comment != "Test manuel").Select(t => (t.ExerciseStepId, t.Result)).Single());
        Assert.Null(tests.Single(t => t.Comment == "Test manuel").ExerciseStepId);
    }

    [Fact]
    public async Task SCM_06_SCM_18_l_etape_corrigee_apres_la_fin_remplace_son_test_de_restauration()
    {
        // #928 (option B) : après la fin, l'issue ou la fin d'une étape corrigée remplace le test de restauration qu'elle a
        // enregistré (Réussi ↔ Échoué, jour de la nouvelle fin) ; les autres tests du CI restent tels quels.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        var host = await Ci(admin, $"hote-{tag}", site);
        var app = await Ci(admin, $"appli-{tag}", site);
        await Hosts(admin, host, app);
        var svc = await Service(admin, $"Messagerie {tag}", site);
        await Supports(admin, app, svc);
        var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag}", site, new[] { Id(svc) }, format: "Simulation"))));
        var steps = (await Json(await manager.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().Select(Id).ToList();   // hôte, application
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag}", site, format: "Simulation", status: "Préparé",
            scenario: "S", objectives: "O", participants: new[] { new { principalType = "User", principalId = memberName } })));
        await Json(await manager.PostAsync($"{Url}/{id}/start", null));
        var now = DateTime.UtcNow;
        // T0 la veille : une fin corrigée de 25 heures tombe un autre jour, quel que soit le fuseau de l'organisation.
        var t0 = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc).AddHours(-30);
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}/start", new { startedAt = t0, reason = "Sur le papier." }));
        async Task Times(int step, double from, double to, string outcome) =>
            await Json(await manager.PutAsJsonAsync($"{Url}/{id}/steps/{step}/times", new { startedAt = t0.AddHours(from), endedAt = t0.AddHours(to), outcome }));
        await Times(steps[0], 0, 2, "Faite");
        await Times(steps[1], 2, 3, "Faite");
        await Json(await manager.PostAsJsonAsync($"{Url}/{id}/services/{Id(svc)}/recovery", new { recoveredAt = t0.AddHours(4), dataLossHours = 0 }));
        await Json(await manager.PostAsJsonAsync($"{Url}/{id}/finish", await Finishing(manager, id, "Atteint")));
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(app)}/restoration-tests", new { testedOn = t0.Date, result = "Réussi", comment = "Test manuel" }));
        async Task<List<(int Ci, int? Step, string Result, DateTime Day)>> Tests()
        {
            await using var db = api.Database();
            return (await db.RestorationTests.AsNoTracking().Where(t => t.ConfigurationItemId == Id(host) || t.ConfigurationItemId == Id(app))
                .OrderBy(t => t.Id).Select(t => new { t.ConfigurationItemId, t.ExerciseStepId, t.Result, t.TestedOn }).ToListAsync())
                .Select(t => (t.ConfigurationItemId, t.ExerciseStepId, t.Result, t.TestedOn)).ToList();
        }
        var before = await Tests();
        var first = before.Single(t => t.Step == steps[1]);
        Assert.Equal("Réussi", first.Result);

        // L'application corrigée En échec, finie 25 heures plus tard : son test est Échoué, à son nouveau jour, sans doublon.
        await Times(steps[1], 2, 28, "En échec");
        var after = await Tests();
        Assert.Equal(before.Count, after.Count);
        var replaced = after.Single(t => t.Step == steps[1]);
        Assert.Equal("Échoué", replaced.Result);
        Assert.True(replaced.Day > first.Day);
        // Le test de l'hôte et le test saisi sur le CI ne bougent pas.
        Assert.Equal(before.Where(t => t.Step != steps[1]), after.Where(t => t.Step != steps[1]));

        // Corrigée de nouveau Faite, à sa première fin : le test redevient Réussi, à son premier jour.
        await Times(steps[1], 2, 3, "Faite");
        Assert.Equal(("Réussi", first.Day), (await Tests()).Where(t => t.Step == steps[1]).Select(t => (t.Result, t.Day)).Single());
    }

    [Fact]
    public async Task SCM_34_SCM_37_niveau_5_par_la_derniere_epreuve_et_preuve_a_confirmer()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (admin, site, managerName, _, memberName) = await SiteAsync(tag);
        var manager = api.Client("User", managerName);
        // Un service de niveau 4 : son serveur a une durée, une procédure et un test de restauration réussi de moins de 12 mois.
        var article = await Json(await admin.PostAsJsonAsync("/api/knowledge", new
        {
            title = $"Reconstruire {tag}", description = "Procédure", articleType = "Solution", content = "1. Restaurer", keywords = "pra", perimeterId = site,
        }));
        var srv = await Ci(admin, $"srv-{tag}", site);
        await Json(await admin.PutAsJsonAsync($"/api/configuration-items/{Id(srv)}/reconstruction", new { rebuildHours = 2, procedureArticleId = Id(article) }));
        await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(srv)}/restoration-tests", new { testedOn = (await TodayAsync()).AddDays(-5), result = "Réussi" }));
        var svc = await Service(admin, $"Messagerie {tag}", site);   // RTO cible de 4 heures, RPO de 1 heure
        await Supports(admin, srv, svc);
        var proofUrl = $"/api/services/{Id(svc)}/continuity-proof";
        var before = await Json(await manager.GetAsync(proofUrl));
        Assert.Equal((4, JsonValueKind.Null, false), (before.GetProperty("level").GetInt32(), before.GetProperty("lastProof").ValueKind, before.GetProperty("toConfirm").GetBoolean()));
        Assert.Contains("Aucune épreuve", before.GetProperty("missing")[0].GetString());

        // Une épreuve : une Simulation réalisée, la reprise du service en `hours` heures, sa seule étape `outcome`.
        async Task<int> Proof(decimal hours, string outcome = "Faite")
        {
            var id = Id(await Json(await manager.PostAsJsonAsync(Url, Exercise($"Simulation {tag} {hours}", site, new[] { Id(svc) }, format: "Simulation"))));
            var step = Id((await Json(await manager.PostAsync($"{Url}/{id}/plan", null))).GetProperty("steps").EnumerateArray().Single());
            await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Simulation {tag} {hours}", site, format: "Simulation", status: "Préparé",
                scenario: "S", objectives: "O", participants: new[] { new { principalType = "User", principalId = memberName } })));
            await Json(await manager.PostAsJsonAsync($"{Url}/{id}/realization", await WithPresences(manager, id, new
            {
                performedOn = await TodayAsync(), durationHours = hours, result = "Atteint",
                services = new[] { new { serviceId = Id(svc), recoveryHours = hours, dataLossHours = 0.5 } }, steps = new[] { new { stepId = step, outcome } },
            })));
            return id;
        }
        // Reprise en 3 heures, complète, dans le RTO et le RPO cibles : le service est Éprouvé, et l'indice de son périmètre vaut 100.
        var first = await Proof(3);
        var proven = await Json(await manager.GetAsync(proofUrl));
        Assert.Equal((5, "Éprouvé", first, 3m, true), (proven.GetProperty("level").GetInt32(), proven.GetProperty("levelName").GetString(),
            proven.GetProperty("lastProof").GetProperty("exerciseId").GetInt32(), proven.GetProperty("lastProof").GetProperty("recoveryHours").GetDecimal(),
            proven.GetProperty("lastProof").GetProperty("complete").GetBoolean()));
        var capacity = await Json(await manager.GetAsync($"/api/continuity/capacity?perimeter={site}"));
        var row = capacity.GetProperty("services").EnumerateArray().Single();
        Assert.Equal((100, 5, 3m, false), (capacity.GetProperty("index").GetInt32(), row.GetProperty("level").GetInt32(), row.GetProperty("lastRecoveryHours").GetDecimal(),
            row.GetProperty("proofToConfirm").GetBoolean()));
        Assert.Equal(JsonValueKind.Null, row.GetProperty("nextLevelGain").ValueKind);
        // Qui ne voit pas le périmètre de l'exercice lit la dernière épreuve du service, sans son exercice.
        Assert.Equal(JsonValueKind.Null, (await Json(await api.Client("User", $"ailleurs.{tag}").GetAsync(proofUrl))).GetProperty("lastProof").GetProperty("exerciseId").ValueKind);

        // SCM-37 : un changement Normal mis en œuvre depuis sur un CI de sa carte — le service garde son niveau, signalé « preuve à confirmer ».
        var confirm = $"/api/services/{Id(svc)}/proof-confirmation";
        Assert.Contains("pas de preuve à confirmer", await Refusal(await manager.PostAsJsonAsync(confirm, new { reason = "Rien à dire." })));
        await using (var db = api.Database())
        {
            var change = new Tafarina.Api.Modules.ChangeEnablement.Change
            {
                Reference = $"CHG-T-{tag}", Title = $"Mise à jour du serveur {tag}", Status = "Mis en œuvre", ChangeType = "Normal", PerimeterId = site,
                ImplementedAt = DateTime.UtcNow, CreatedBy = managerName,
            };
            db.Changes.Add(change);
            await db.SaveChangesAsync();
            db.ItemLinks.Add(new Tafarina.Api.Core.Links.ItemLink { FromType = "change", FromId = change.Id, ToType = "ci", ToId = Id(srv), CreatedBy = managerName });
            await db.SaveChangesAsync();
        }
        var flagged = await Json(await manager.GetAsync(proofUrl));
        Assert.Equal((5, true), (flagged.GetProperty("level").GetInt32(), flagged.GetProperty("toConfirm").GetBoolean()));
        var cause = flagged.GetProperty("causes").EnumerateArray().Single();
        Assert.Equal(("change", $"CHG-T-{tag}"), (cause.GetProperty("type").GetString(), cause.GetProperty("reference").GetString()));
        Assert.True((await Json(await manager.GetAsync($"/api/continuity/capacity?perimeter={site}"))).GetProperty("services")[0].GetProperty("proofToConfirm").GetBoolean());
        // Un gestionnaire du périmètre du service atteste « preuve maintenue », avec un motif : le signal tombe.
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", memberName).PostAsJsonAsync(confirm, new { reason = "Vu." })).StatusCode);
        Assert.Contains("motif", await Refusal(await manager.PostAsJsonAsync(confirm, new { reason = " " })));
        var kept = await Json(await manager.PostAsJsonAsync(confirm, new { reason = "Mise à jour mineure, sans effet sur la reprise." }));
        Assert.Equal((false, "Mise à jour mineure, sans effet sur la reprise."), (kept.GetProperty("toConfirm").GetBoolean(), kept.GetProperty("confirmation").GetProperty("reason").GetString()));
        // Un nouvel événement le relance : un incident majeur touche le service.
        await using (var db = api.Database())
        {
            db.Incidents.Add(new Tafarina.Api.Modules.IncidentManagement.Incident
            {
                Reference = $"INC-T-{tag}", Title = $"Messagerie arrêtée {tag}", Status = "En cours", IsMajor = true, ServiceId = Id(svc), PerimeterId = site,
                CreatedBy = managerName, CreatedAt = DateTime.UtcNow,
            });
            await db.SaveChangesAsync();
        }
        Assert.Equal("incident", (await Json(await manager.GetAsync(proofUrl))).GetProperty("causes").EnumerateArray().Single().GetProperty("type").GetString());

        // La dernière épreuve fait foi : une reprise en 6 heures, hors du RTO cible, ramène le service sous le niveau 5 ; plus rien à confirmer.
        var second = await Proof(6);
        var back = await Json(await manager.GetAsync(proofUrl));
        Assert.Equal((4, second, false), (back.GetProperty("level").GetInt32(), back.GetProperty("lastProof").GetProperty("exerciseId").GetInt32(), back.GetProperty("toConfirm").GetBoolean()));
        Assert.Contains("hors cible", back.GetProperty("missing")[0].GetString());
        Assert.Contains("au-delà du RTO cible (4 h)", back.GetProperty("lastProof").GetProperty("gaps")[0].GetString());
        // Une étape En échec : la reprise est partielle, elle ne vaut pas preuve.
        await Proof(2, "En échec");
        Assert.Contains("reprise partielle", (await Json(await manager.GetAsync(proofUrl))).GetProperty("missing")[0].GetString());
    }
}


/// <summary>SCM-25 : le tableau de conduite se calcule à un instant donné, sans base ni horloge réelle.</summary>
public class ExerciseConductTableTests
{
    private static readonly DateTime T0 = new(2027, 3, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly PerimeterScope Everything = new(true, new Dictionary<int, string>());

    private static ExerciseStep Step(int ci, string title, decimal? planned, string status, int[] prerequisites, double? startedAfter = null, double? endedAfter = null) => new()
    {
        Id = ci, ExerciseId = 1, ConfigurationItemId = ci, CiPerimeterId = 1, Title = title, Wave = ci, Position = 1, PlannedHours = planned, Status = status,
        ServiceIds = [7], Prerequisites = prerequisites, StartedAt = startedAfter is { } s ? T0.AddHours(s) : null, EndedAt = endedAfter is { } e ? T0.AddHours(e) : null,
    };

    private static ContinuityExercise Operation(DateTime? recoveredAt = null) => new()
    {
        Id = 1, Type = "Reprise", Format = "Simulation", Status = "En cours", StartedAt = T0,
        Services = [new ExerciseService { ServiceId = 7, RecoveredAt = recoveredAt, Service = new ItService { Id = 7, Reference = "SVC-2027-0007", Title = "Messagerie", Criticality = "Élevée", RtoHours = 4 } }],
    };

    [Fact]
    public void SCM_25_reprise_projetee_par_la_plus_longue_chaine_de_durees_restantes()
    {
        // Un serveur (2 h) Fait, sa VM (1 h) En cours depuis 30 minutes, l'application (3 h) À faire ; RTO cible de 4 heures.
        List<ExerciseStep> steps =
        [
            Step(1, "serveur", 2, "Faite", [], 0, 2), Step(2, "vm", 1, "En cours", [1], 2), Step(3, "application", 3, "À faire", [2]),
        ];
        // Deux heures et demie après T0 : il reste 0,5 h à la VM puis 3 h à l'application, la reprise est projetée à T0 + 6 heures.
        var table = ExerciseConductTable.Of(Operation(), steps, T0.AddHours(2.5), Everything);
        var service = table.Services.Single();
        Assert.Equal((T0.AddHours(6), "en risque", false, 2.5m), (service.ProjectedAt, service.State, service.Incomplete, service.ElapsedHours));
        Assert.Equal((1, 3), (table.Done, table.Total));
        Assert.Equal(new[] { new WaveProgress(1, 1, 1), new WaveProgress(2, 0, 1), new WaveProgress(3, 0, 1) }, table.Waves);
        // L'application attend sa VM : rien n'est prêt ; la VM est En cours, dans sa durée prévue.
        Assert.Empty(table.Ready);
        Assert.Equal("vm", table.Running.Single().Title);
        Assert.Empty(table.Late);
        Assert.Equal(new[] { new RecoveryPoint(T0, 0) }, table.Curve);

        // Une heure plus tard, la VM dépasse sa durée prévue : elle est en retard, et ne compte plus que pour zéro dans la projection.
        var later = ExerciseConductTable.Of(Operation(), steps, T0.AddHours(3.5), Everything);
        Assert.Equal("vm", later.Late.Single().Title);
        Assert.Equal(T0.AddHours(6.5), later.Services.Single().ProjectedAt);
        // À T0 + 4 heures sans reprise, le RTO cible est passé : le service est dépassé.
        Assert.Equal("dépassé", ExerciseConductTable.Of(Operation(), steps, T0.AddHours(4), Everything).Services.Single().State);
    }

    [Fact]
    public void SCM_25_etats_d_un_service_tenable_a_valider_repris_et_projection_incomplete()
    {
        // Le serveur Fait en une heure, la VM et l'application d'une heure chacune : à T0 + 1 h, la reprise tient dans le RTO cible.
        List<ExerciseStep> steps = [Step(1, "serveur", 2, "Faite", [], 0, 1), Step(2, "vm", 1, "À faire", [1]), Step(3, "application", 1, "À faire", [2])];
        var table = ExerciseConductTable.Of(Operation(), steps, T0.AddHours(1), Everything);
        Assert.Equal(("tenable", T0.AddHours(3)), (table.Services.Single().State, table.Services.Single().ProjectedAt));
        // La VM est prête : son prérequis est Fait ; l'application ne l'est pas encore.
        Assert.Equal("vm", table.Ready.Single().Title);

        // Une étape restante sans durée : la projection est dite incomplète.
        steps[2].PlannedHours = null;
        Assert.True(ExerciseConductTable.Of(Operation(), steps, T0.AddHours(1), Everything).Services.Single().Incomplete);
        // Une étape En échec figure à part, et bloque celles qui en dépendent.
        steps[1].Status = "En échec";
        var failed = ExerciseConductTable.Of(Operation(), steps, T0.AddHours(1), Everything);
        Assert.Equal("vm", failed.Failed.Single().Title);
        Assert.Empty(failed.Ready);

        // Toutes les étapes Faites ou hors champ, la reprise pas encore prononcée : à valider ; prononcée : repris, et la courbe monte à 100 %.
        (steps[1].Status, steps[2].Status) = ("Faite", "Sans objet");
        Assert.Equal("à valider", ExerciseConductTable.Of(Operation(), steps, T0.AddHours(2), Everything).Services.Single().State);
        var recovered = ExerciseConductTable.Of(Operation(T0.AddHours(2.5)), steps, T0.AddHours(3), Everything);
        Assert.Equal(("repris", (DateTime?)null), (recovered.Services.Single().State, recovered.Services.Single().ProjectedAt));
        Assert.Equal(new[] { new RecoveryPoint(T0, 0), new RecoveryPoint(T0.AddHours(2.5), 100) }, recovered.Curve);
        // L'étape hors champ ne compte pas à l'avancement.
        Assert.Equal((2, 2), (recovered.Done, recovered.Total));
    }
}

/// <summary>SCM-20 : les écarts d'un service mesuré se disent sans base.</summary>
public class ExerciseMeasuresTests
{
    [Fact]
    public void SCM_34_niveau_5_la_derniere_epreuve_fait_foi()
    {
        var today = new DateTime(2027, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var service = new ItService { Id = 7, Reference = "SVC-2027-0007", Title = "Messagerie", Criticality = "Élevée", RtoHours = 4, RpoHours = 1 };
        // Une carte complète et testée : niveau 4 sans épreuve.
        var plan = new Tafarina.Api.Modules.ServiceConfigurationManagement.ReconstructionPlan([], 3, [], [], [], 4, false, 1);
        var ready = new Tafarina.Api.Modules.ServiceConfigurationManagement.Resilience.Preparation(1, false, plan, [], [], new HashSet<int> { 1 });
        LastProof Proof(DateTime on, decimal? hours = 3, decimal? loss = 0.5m, bool complete = true, bool notRecovered = false) =>
            new(12, "EXE-2027-0012", 1, "Simulation", on, hours, loss, complete, notRecovered, []);
        int LevelWith(LastProof? proof) => ReconstructionCapacity.Of(service, ready, proof, today).Level;

        Assert.Equal(4, LevelWith(null));
        Assert.Equal(5, LevelWith(Proof(today.AddMonths(-11))));
        // À la borne : 12 mois jour pour jour, l'épreuve est trop ancienne ; aux cibles exactes, elle tient.
        Assert.Equal(4, LevelWith(Proof(today.AddMonths(-12))));
        Assert.Equal(5, LevelWith(Proof(today.AddDays(-1), hours: 4, loss: 1)));
        Assert.Equal(4, LevelWith(Proof(today.AddDays(-1), hours: 4.5m)));
        Assert.Equal(4, LevelWith(Proof(today.AddDays(-1), loss: 1.5m)));
        Assert.Equal(4, LevelWith(Proof(today.AddDays(-1), complete: false)));
        Assert.Equal(4, LevelWith(Proof(today.AddDays(-1), hours: null, complete: false, notRecovered: true)));
        // Éprouvé, le service n'a plus rien à gagner ; « à confirmer » ne se dit que d'un service éprouvé.
        var proven = ReconstructionCapacity.Of(service, ready, Proof(today.AddDays(-1)), today, toConfirm: true);
        Assert.Equal((5, true, 0), (proven.Level, proven.ProofToConfirm, proven.Missing.Count));
        Assert.False(ReconstructionCapacity.Of(service, ready, Proof(today.AddDays(-1), hours: 6), today, toConfirm: true).ProofToConfirm);
    }

    private static ExerciseService Aimed(decimal? recovery, decimal? loss, decimal? estimated, bool incomplete = false) => new()
    {
        ServiceId = 7, RecoveryHours = recovery, DataLossHours = loss, EstimatedHours = estimated, EstimateIncomplete = incomplete,
        Service = new ItService { Id = 7, Reference = "SVC-2027-0007", Title = "Messagerie", Criticality = "Élevée", RtoHours = 4, RpoHours = 1 },
    };

    [Fact]
    public void SCM_20_ecarts_mesures_signales_sans_blocage()
    {
        // 5 heures mesurées pour un RTO cible de 4 et une estimation de 3 : le dépassement du RTO, et une estimation à revoir.
        var gaps = ExerciseMeasures.Gaps(Aimed(5, 0.5m, 3));
        Assert.Equal(2, gaps.Count);
        Assert.Contains("au-delà du RTO cible (4 h)", gaps[0]);
        Assert.Contains("au-delà de la durée estimée (3 h) : estimation à revoir", gaps[1]);
        // Dans les cibles et sous l'estimation : aucun écart ; à la borne exacte non plus.
        Assert.Empty(ExerciseMeasures.Gaps(Aimed(3.5m, 1, 4)));
        Assert.Empty(ExerciseMeasures.Gaps(Aimed(4, 1, 4)));
        // Une perte de données au-delà du RPO cible.
        Assert.Contains("au-delà du RPO cible (1 h)", ExerciseMeasures.Gaps(Aimed(2, 1.5m, 4)).Single());
        // Une estimation incomplète est dite telle, jamais comparée.
        Assert.Contains("incomplète", ExerciseMeasures.Gaps(Aimed(2, 0, null, incomplete: true)).Single());
        // Sans mesure (exercice Sur table, service non repris) : rien à comparer.
        Assert.Empty(ExerciseMeasures.Gaps(Aimed(null, null, 3)));
    }
}

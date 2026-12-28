using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Features;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceConfigurationManagement;
using Tafarina.Api.Modules.ServiceContinuityManagement;
using Tafarina.Api.Modules.ServiceLevelManagement;

namespace Tafarina.Api.Tests;

/// <summary>
/// Gestion de la continuité des services, étape 7a (F20) : les sources des trois brouillons assistés, en fonctions pures
/// (SCM-50, SCM-51) — ce qu'elles disent, et ce qu'elles taisent d'un autre périmètre.
/// </summary>
public class ExerciseDraftSourcesTests
{
    private static readonly TimeZoneInfo Paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");
    private static readonly DateTime T0 = new(2027, 3, 10, 8, 0, 0, DateTimeKind.Utc);

    private static ItService Messagerie => new() { Id = 7, Reference = "SVC-2027-0007", Title = "Messagerie", Criticality = "Élevée", RtoHours = 4, RpoHours = 1, PerimeterId = 3 };

    private static ContinuityExercise Exercise(string status, string format = "Simulation") => new()
    {
        Id = 1, PerimeterId = 3, Reference = "EXE-2027-0001", Title = "Reprise de la messagerie", Type = "Reprise", Format = format, Status = status,
        ScenarioKind = "Perte d'un site", PlannedOn = new DateTime(2027, 3, 10), OwnerType = "User", OwnerId = "lova.rabe", OwnerDisplayName = "Lova Rabe",
        Participants = [new ExerciseParticipant { PrincipalType = "User", PrincipalId = "tiana.rakoto", PrincipalDisplayName = "Tiana Rakoto", Present = true },
            new ExerciseParticipant { PrincipalType = "Group", PrincipalId = "Exploitation", PrincipalDisplayName = "Exploitation" }],
        Services = [new ExerciseService { ServiceId = 7, Service = Messagerie }],
    };

    private static ExerciseStep Step(int ci, int perimeter, string title, string status, decimal? planned = 2, double? startedAfter = null, double? endedAfter = null) => new()
    {
        Id = ci, ExerciseId = 1, ConfigurationItemId = ci, CiPerimeterId = perimeter, Title = title, Wave = ci, Position = 1, PlannedHours = planned, Status = status,
        ServiceIds = [7], StartedAt = startedAfter is { } s ? T0.AddHours(s) : null, EndedAt = endedAfter is { } e ? T0.AddHours(e) : null, Attempts = 1,
    };

    [Fact]
    public void SCM_50_chaque_tache_demande_son_etat()
    {
        Assert.Null(ExerciseDrafts.Ineligible(AssistedDraftingTasks.ExerciseScenario, Exercise("Planifié")));
        Assert.Contains("Planifié", ExerciseDrafts.Ineligible(AssistedDraftingTasks.ExerciseScenario, Exercise("Préparé")));
        Assert.Contains("activation réelle", ExerciseDrafts.Ineligible(AssistedDraftingTasks.ExerciseScenario, Exercise("Planifié", ContinuityExercise.RealActivation)));
        var running = Exercise("En cours");
        Assert.Contains("En cours", ExerciseDrafts.Ineligible(AssistedDraftingTasks.SituationReport, running));
        running.StartedAt = T0;
        Assert.Null(ExerciseDrafts.Ineligible(AssistedDraftingTasks.SituationReport, running));
        Assert.Contains("Réalisé", ExerciseDrafts.Ineligible(AssistedDraftingTasks.ExerciseFeedback, running));
        Assert.Null(ExerciseDrafts.Ineligible(AssistedDraftingTasks.ExerciseFeedback, Exercise("Réalisé")));
    }

    [Fact]
    public void SCM_50_scenario_services_vises_composants_critiques_et_constats_precedents()
    {
        var e = Exercise("Planifié");
        var plan = new ReconstructionPlan(
            [new Wave(1, [new WaveItem("ci:1", 1, "CI-2027-0001", "srv-ad-01", "Serveur", false, 2, null, null, 2, true),
                new WaveItem("ci:2", 2, "", CmdbMap.Hidden, "Serveur", true, 1, null, null, 1, true)]),
             new Wave(2, [new WaveItem("ci:3", 3, "CI-2027-0003", "srv-mail-01", "Serveur", false, 3, null, null, 5, false)])],
            5, [], [], [], 4, true, 3);
        var card = new Resilience.Preparation(3, false, plan, [], [], new HashSet<int> { 3 });
        var readiness = ReconstructionCapacity.Of(Messagerie, card);
        var sources = ExerciseDrafts.Scenario(e, [(readiness, card)],
            [new PreviousFinding("EXE-2026-0004", new DateTime(2026, 11, 3), "Majeur", "Sauvegarde de l'annuaire introuvable.", "Amélioration", "AME-2026-0012")], Paris);

        Assert.Contains("Exercice EXE-2027-0001 : Reprise de la messagerie", sources.Text);
        Assert.Contains("Date prévue : 10/03/2027", sources.Text);
        Assert.Contains("SVC-2027-0007 Messagerie — criticité Élevée, RTO cible 4 h, RPO cible 1 h, niveau de préparation 2 (Cadré)", sources.Text);
        Assert.Contains("Il lui manque : Durée estimée de 5 h, au-delà du RTO cible (4 h).", sources.Text);
        Assert.Contains("Carte : 3 composants, 2 vagues de reconstruction, durée estimée 5 h", sources.Text);
        // Un composant d'un autre périmètre reste tu ; il n'est pas déclaré au pseudonymiseur non plus.
        Assert.Contains($"Composants critiques : srv-ad-01 (Serveur), {CmdbMap.Hidden}", sources.Text);
        Assert.Equal(["srv-ad-01", "srv-mail-01"], sources.Hosts);
        Assert.Contains("- EXE-2026-0004, réalisé le 03/11/2026 — [Majeur] Sauvegarde de l'annuaire introuvable. (suite : Amélioration AME-2026-0012)", sources.Text);
        // Les personnes se déclarent ; un groupe n'est pas une personne.
        Assert.Contains("Lova Rabe", sources.People);
        Assert.Contains("tiana.rakoto", sources.People);
        Assert.DoesNotContain("Exploitation", sources.People);
        Assert.Equal([("EXE-2027-0001", "exercise", 1), ("SVC-2027-0007", "service", 7)], sources.Records.Select(r => (r.Reference, r.Type, r.Id)));
        Assert.Equal("Europe/Paris", sources.TimeZone);
    }

    [Fact]
    public void SCM_50_point_de_situation_avancement_reprise_projetee_face_au_RTO_et_journal_a_l_heure_de_l_organisation()
    {
        var e = Exercise("En cours");
        e.StartedAt = T0;
        // Trois heures après T0 : le serveur d'annuaire est fait, le serveur de messagerie court depuis 2 h 30 pour 2 h prévues,
        // un CI d'un autre périmètre est en échec.
        List<ExerciseStep> steps =
        [
            Step(1, 3, "srv-ad-01", "Faite", 1, 0, 0.5), Step(2, 3, "srv-mail-01", "En cours", 2, 0.5), Step(3, 9, "baie-usine-02", "En échec", 1, 1, 2),
        ];
        steps[1].Prerequisites = [1];
        List<ExerciseLogEntry> log =
        [
            new() { Id = 1, At = T0, Kind = "Fait marquant", Text = "Départ de l'opération.", Author = "lova.rabe", AuthorDisplayName = "Lova Rabe", Automatic = true },
            new() { Id = 2, At = T0.AddHours(2), Kind = "Décision", Text = "Bascule sur le site de secours.", Author = "tiana.rakoto", AuthorDisplayName = "Tiana Rakoto" },
        ];
        var sources = ExerciseDrafts.Situation(e, steps, log, T0.AddHours(3), Paris);

        // 08:00 UTC le 10 mars : 09:00 à Paris.
        Assert.Contains("Départ de l'opération (T0) : 10/03/2027 09:00", sources.Text);
        Assert.Contains("Point établi le : 10/03/2027 12:00 · Temps écoulé depuis T0 : 3 h", sources.Text);
        Assert.Contains("Avancement : 1 étapes faites sur 3", sources.Text);
        Assert.Contains("- srv-mail-01, lancée le 10/03/2027 09:30, durée prévue 2 h, en retard", sources.Text);
        Assert.Contains("Étapes en échec : 1", sources.Text);
        Assert.Contains($"- {CmdbMap.Hidden}, en échec le 10/03/2027 11:00", sources.Text);
        Assert.DoesNotContain("baie-usine-02", sources.Text);
        Assert.Equal(["srv-ad-01", "srv-mail-01"], sources.Hosts);
        // L'étape en échec reste à refaire (1 h) : la reprise est projetée une heure plus tard, juste dans le RTO.
        Assert.Contains("RTO cible 4 h, soit une reprise attendue au plus tard le 10/03/2027 13:00 ; état : tenable, reprise projetée le 10/03/2027 13:00", sources.Text);
        Assert.Contains("- 10/03/2027 11:00 — [Décision] Bascule sur le site de secours.", sources.Text);
    }

    [Fact]
    public void SCM_50_retour_d_experience_mesures_ecarts_issue_des_etapes_et_constats()
    {
        var e = Exercise("Réalisé");
        (e.StartedAt, e.EndedAt, e.PerformedOn, e.DurationHours, e.Result) = (T0, T0.AddHours(6), new DateTime(2027, 3, 10), 6, "Partiellement atteint");
        (e.Description, e.Objectives) = ("Le site principal est perdu.", "Reprendre la messagerie en moins de 4 heures.");
        var aimed = e.Services[0];
        (aimed.RecoveredAt, aimed.RecoveryHours, aimed.DataLossHours, aimed.EstimatedHours) = (T0.AddHours(5.5), 5.5m, 0.5m, 5);
        List<ExerciseStep> steps = [Step(1, 3, "srv-ad-01", "Faite", 1, 0, 0.5), Step(2, 3, "srv-mail-01", "En échec", 2, 0.5, 3)];
        steps[1].Attempts = 2;
        (steps[0].MeasuredHours, steps[0].DurationReview) = (0.5m, ExerciseStep.ToReview);
        List<ExerciseFinding> findings =
        [
            new() { Id = 1, ExerciseId = 1, Text = "La procédure de la messagerie est périmée.", Severity = "Majeur", FollowUp = "Problème", LinkedType = "problem", LinkedId = 12, LinkedReference = "PRB-2027-0012" },
            new() { Id = 2, ExerciseId = 1, Text = "Badge d'accès oublié.", Severity = "Mineur" },
        ];
        var sources = ExerciseDrafts.Feedback(e, steps, [], findings, Paris);

        Assert.Contains("Réalisé le : 10/03/2027 · Durée : 6 h", sources.Text);
        Assert.Contains("Résultat au regard des objectifs : Partiellement atteint", sources.Text);
        Assert.Contains("Participants désignés : 2, dont présents : 1", sources.Text);
        Assert.Contains("temps de reprise mesuré 5,5 h, perte de données constatée 0,5 h, durée estimée 5 h", sources.Text);
        Assert.Contains("Écart : Temps de reprise mesuré de 5,5 h, au-delà du RTO cible (4 h).", sources.Text);
        Assert.Contains("Plan d'exécution : 2 étapes, 1 faites, 1 en échec, 0 non réalisées", sources.Text);
        Assert.Contains("- srv-mail-01 (2 tentatives)", sources.Text);
        Assert.Contains("- srv-ad-01 : durée mesurée 0,5 h, durée prévue 1 h", sources.Text);
        Assert.Contains("- [Majeur] La procédure de la messagerie est périmée. (suite : Problème PRB-2027-0012)", sources.Text);
        Assert.Contains("- [Mineur] Badge d'accès oublié. (sans suite)", sources.Text);
        Assert.Contains(sources.Records, r => r is { Reference: "PRB-2027-0012", Type: "problem", Id: 12 });
    }

    [Fact]
    public async Task SCM_51_un_brouillon_de_scenario_se_garde_rogne_et_se_compare_a_l_exercice()
    {
        Assert.Equal("Brouillon de scénario illisible : JSON attendu.", await ScenarioDraft.ValidateAsync(null!, null!, "pas du JSON"));
        Assert.Equal("Objectifs vides.", await ScenarioDraft.ValidateAsync(null!, null!, """{"scenario":"Le site est perdu.","objectives":" "}"""));
        Assert.Null(await ScenarioDraft.ValidateAsync(null!, null!, """{"scenario":"Le site est perdu.","objectives":"Reprendre."}"""));
        var e = Exercise("Planifié");
        (e.Description, e.Objectives) = ("  Le site est perdu.\n", "Reprendre. ");
        Assert.Equal(ScenarioDraft.Parse("""{"scenario":" Le site est perdu. ","objectives":"Reprendre."}""")!.Normalized().Json(), ScenarioDraft.Of(e).Json());
    }
}

/// <summary>
/// Gestion de la continuité des services, étape 7a (F20), côté API : les trois tâches se demandent par l'organisateur ou un
/// gestionnaire, dans l'état voulu (SCM-50) ; leurs sources se lisent par le conteneur ; le brouillon, vu de son seul
/// demandeur, s'accepte par les routes de la pratique, sous son nom et avec son origine (SCM-51).
/// </summary>
[Collection("api-fonctionnalites")]
public class ExerciseDraftingTests(ApiFixture api) : IAsyncLifetime
{
    private const string Requests = "/api/assisted-drafting/requests", Url = "/api/continuity-exercises";

    public async Task InitializeAsync()
    {
        await api.Client().GetAsync("/health/live");
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
        .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
        .UseSetting("Jwt:Key", ApiFixture.JwtKey).UseSetting("Jwt:Issuer", "Tafarina")
        .UseSetting("Discovery:IntervalMinutes", "0").UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
        .UseSetting("Features:Token", FakeFeaturesContainer.Token).UseSetting("Features:InternalPort", "8081"));

    private static HttpClient As(WebApplicationFactory<Program> factory, string username, string role = "User")
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token(username, role));
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement;
    }

    private static async Task<string> Message(HttpResponseMessage res, HttpStatusCode expected)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == expected, $"HTTP {(int)res.StatusCode} au lieu de {(int)expected} : {body}");
        return body.Length == 0 ? "" : JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Str(JsonElement e, string p) => e.GetProperty(p).GetString()!;

    private static async Task<(int Status, JsonElement Body)> Internal(WebApplicationFactory<Program> host, string method, string path, object? body = null)
    {
        var context = await host.Server.SendAsync(c =>
        {
            c.Request.Method = method; c.Request.Path = path; c.Connection.LocalPort = 8081;
            c.Request.Headers.Authorization = $"Bearer {FakeFeaturesContainer.Token}";
            if (body is not null)
            {
                c.Request.ContentType = "application/json";
                c.Request.Body = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(body));
            }
        });
        var text = await new StreamReader(context.Response.Body).ReadToEndAsync();
        return (context.Response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement);
    }

    private static Task<(int Status, JsonElement Body)> Deposit(WebApplicationFactory<Program> host, int request, int exercise, string field, string after) =>
        Internal(host, "POST", "/internal/proposals", new
        {
            feature = FeatureCatalog.AssistedDrafting, targetType = "exercise", targetId = exercise, field, after, reasons = "",
            cited = Array.Empty<object>(), confidence = (double?)null, requestId = request,
        });

    private static Task<HttpResponseMessage> Ask(HttpClient client, string task, int exercise) =>
        client.PostAsJsonAsync(Requests, new { task, targetType = "exercise", targetId = exercise });

    private static HttpRequestMessage Accepting(HttpMethod method, string url, object body, int proposal)
    {
        var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-Tafarina-Proposal", proposal.ToString());
        return request;
    }

    /// <summary>
    /// Un site, son gestionnaire <c>gest.&lt;tag&gt;</c>, un second gestionnaire <c>chef.&lt;tag&gt;</c> et un membre
    /// <c>membre.&lt;tag&gt;</c> ; un service En service ; la rédaction assistée activée, ses trois tâches de la continuité proposées.
    /// </summary>
    private async Task<(int Site, int Service, string ServiceReference)> SiteAsync(string tag)
    {
        var admin = api.Client();
        var site = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" })));
        await using (var db = api.Database())
        {
            foreach (var (who, role) in new[] { ($"gest.{tag}", "Manager"), ($"chef.{tag}", "Manager"), ($"membre.{tag}", "User") })
                db.PerimeterAssignments.Add(new PerimeterAssignment { PerimeterId = site, PrincipalType = "User", PrincipalId = who, PrincipalDisplayName = who, Role = role });
            if (!await db.OptionalFeatures.AnyAsync(f => f.Key == FeatureCatalog.AssistedDrafting))
                db.OptionalFeatures.Add(new OptionalFeature { Key = FeatureCatalog.AssistedDrafting, Enabled = true, UpdatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        var service = await Json(await admin.PostAsJsonAsync("/api/services", new
        {
            title = $"Messagerie {tag}", status = "En service", criticality = "Élevée", serviceHours = "24/7", perimeterId = site,
            ownerType = "User", ownerId = "svc.owner", ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
        }));
        return (site, Id(service), Str(service, "reference"));
    }

    private static async Task ProposeTasksAsync(HttpClient admin, params string[] tasks) =>
        await Json(await admin.PutAsJsonAsync("/api/admin/features/assisted-drafting/settings", new { tasks }));

    private static object Exercise(string title, int site, int service, string? scenario = null, string? objectives = null, string? status = null,
        object? participants = null, string type = "Reprise") => new
        {
            title, type, format = "Sur table", scenarioKind = "Perte d'un site", plannedOn = DateTime.UtcNow.Date.AddDays(30), perimeterId = site,
            serviceIds = new[] { service }, scenario, objectives, status, participants,
        };

    [Fact]
    public async Task SCM_50_SCM_51_scenario_demande_par_qui_mene_l_exercice_lu_par_le_conteneur_accepte_par_la_modification()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var (site, service, serviceRef) = await SiteAsync(tag);
        using var factory = Factory();
        var (manager, second, member) = (As(factory, $"gest.{tag}"), As(factory, $"chef.{tag}"), As(factory, $"membre.{tag}"));
        var title = $"Reprise {tag}";
        var exercise = await Json(await manager.PostAsJsonAsync(Url, Exercise(title, site, service)));

        // SCM-51 : une tâche non calibrée n'est pas proposée par défaut ; l'Admin la propose.
        Assert.Contains("non proposée", await Message(await Ask(manager, "exercise-scenario", Id(exercise)), HttpStatusCode.BadRequest));
        await ProposeTasksAsync(api.Client(), "exercise-scenario", "situation-report", "exercise-feedback");

        // SCM-50 : l'organisateur ou un gestionnaire du périmètre, sur un exercice dans l'état voulu.
        Assert.Equal(HttpStatusCode.Forbidden, (await Ask(member, "exercise-scenario", Id(exercise))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Ask(As(factory, $"ailleurs.{tag}"), "exercise-scenario", Id(exercise))).StatusCode);
        Assert.Contains("En cours", await Message(await Ask(manager, "situation-report", Id(exercise)), HttpStatusCode.BadRequest));
        Assert.Contains("Réalisé", await Message(await Ask(manager, "exercise-feedback", Id(exercise)), HttpStatusCode.BadRequest));
        var request = await Json(await Ask(manager, "exercise-scenario", Id(exercise)));
        Assert.Equal(("exercise-scenario", "exercise", "Demandée"), (Str(request, "task"), Str(request, "targetType"), Str(request, "status")));

        // Le conteneur lit les sources de la demande ; celles d'une demande d'une autre pratique n'existent pas ici.
        var (status, sources) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/exercise");
        Assert.Equal(200, status);
        Assert.Contains($"Exercice {Str(exercise, "reference")} : {title}", Str(sources, "text"));
        Assert.Contains($"{serviceRef} Messagerie {tag} — criticité Élevée, RTO cible 4 h, RPO cible 1 h, niveau de préparation 0", Str(sources, "text"));
        Assert.Contains(sources.GetProperty("records").EnumerateArray(), r => Str(r, "reference") == serviceRef && Str(r, "type") == "service");
        Assert.Contains($"gest.{tag}", sources.GetProperty("people").EnumerateArray().Select(p => p.GetString()));

        // Le brouillon : JSON contrôlé, gardé rogné, vu de son seul demandeur.
        Assert.Equal(400, (await Deposit(factory, Id(request), Id(exercise), "scenario", """{"scenario":"Le site est perdu.","objectives":""}""")).Status);
        var (_, created) = await Deposit(factory, Id(request), Id(exercise), "scenario",
            JsonSerializer.Serialize(new { scenario = " Le site principal est perdu à 9 h.\n\n### Chronologie des événements\n\n- Perte du site. ", objectives = "Reprendre la messagerie." }));
        var draft = Assert.Single((await Json(await manager.GetAsync($"{Url}/{Id(exercise)}/proposals"))).EnumerateArray());
        Assert.Equal("scenario", Str(draft, "field"));
        var proposed = ScenarioDraft.Parse(Str(draft, "after"))!;
        Assert.StartsWith("Le site principal est perdu", proposed.Scenario);
        Assert.Empty((await Json(await second.GetAsync($"{Url}/{Id(exercise)}/proposals"))).EnumerateArray());
        Assert.Equal("Terminée", Str(await Json(await manager.GetAsync($"{Requests}/{Id(request)}")), "status"));

        // Accepté par la modification de l'exercice : sous le nom de qui accepte, origine « Rédaction assistée ».
        Assert.Equal(HttpStatusCode.NotFound, (await second.SendAsync(Accepting(HttpMethod.Put, $"{Url}/{Id(exercise)}",
            Exercise(title, site, service, proposed.Scenario, proposed.Objectives), Id(created)))).StatusCode);
        var updated = await Json(await manager.SendAsync(Accepting(HttpMethod.Put, $"{Url}/{Id(exercise)}",
            Exercise(title, site, service, proposed.Scenario, proposed.Objectives), Id(created))));
        Assert.Equal((proposed.Scenario, "Reprendre la messagerie."), (Str(updated, "scenario"), Str(updated, "objectives")));
        await using (var db = api.Database())
        {
            Assert.Equal("Acceptée", (await db.Proposals.AsNoTracking().SingleAsync(p => p.Id == Id(created))).Status);
            Assert.True(await db.AuditEntries.AnyAsync(a => a.EntityType == "exercise" && a.EntityId == Id(exercise)
                && a.Origin == "Rédaction assistée" && a.Author == $"gest.{tag}"));
        }

        // Un second brouillon, retouché à la relecture : corrigé.
        var again = await Json(await Ask(second, "exercise-scenario", Id(exercise)));
        var (_, other) = await Deposit(factory, Id(again), Id(exercise), "scenario", """{"scenario":"Panne du site.","objectives":"Tenir le RTO."}""");
        await Json(await second.SendAsync(Accepting(HttpMethod.Put, $"{Url}/{Id(exercise)}",
            Exercise(title, site, service, "Panne du site, un lundi.", "Tenir le RTO."), Id(other))));
        await using (var db = api.Database())
            Assert.Equal("Corrigée", (await db.Proposals.AsNoTracking().SingleAsync(p => p.Id == Id(other))).Status);
    }

    [Fact]
    public async Task SCM_51_point_de_situation_accepte_par_une_entree_du_journal_et_retour_d_experience_par_sa_route()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var (site, service, _) = await SiteAsync(tag);
        await ProposeTasksAsync(api.Client(), "exercise-scenario", "situation-report", "exercise-feedback");
        using var factory = Factory();
        var (manager, second) = (As(factory, $"gest.{tag}"), As(factory, $"chef.{tag}"));
        var participants = new[] { new { principalType = "User", principalId = $"membre.{tag}", principalDisplayName = "Membre" } };
        var exercise = await Json(await manager.PostAsJsonAsync(Url, Exercise($"Crise {tag}", site, service, "Le site est perdu.", "Décider vite.", participants: participants, type: "Crise")));
        var id = Id(exercise);
        await Json(await manager.PutAsJsonAsync($"{Url}/{id}", Exercise($"Crise {tag}", site, service, "Le site est perdu.", "Décider vite.", "Préparé", participants, "Crise")));
        await Json(await manager.PostAsync($"{Url}/{id}/start", null));

        // Point de situation : sur l'opération En cours.
        var request = await Json(await Ask(manager, "situation-report", id));
        var (status, sources) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/exercise");
        Assert.Equal(200, status);
        Assert.Contains("Départ de l'opération (T0) : ", Str(sources, "text"));
        Assert.Contains("Opération conduite sans plan d'exécution", Str(sources, "text"));
        const string point = "Opération lancée ; aucune reprise prononcée à ce stade.";
        var (_, created) = await Deposit(factory, Id(request), id, "situationReport", point);

        // Il ne s'accepte ni par la modification de l'exercice, ni sous une autre nature, ni par un autre que son demandeur.
        Assert.Contains("POST /api/continuity-exercises/{id}/log", await Message(await manager.SendAsync(Accepting(HttpMethod.Put, $"{Url}/{id}",
            Exercise($"Crise {tag}", site, service, "Le site est perdu.", "Décider vite.", participants: participants, type: "Crise"), Id(created))), HttpStatusCode.BadRequest));
        Assert.Contains("Point de situation", await Message(await manager.SendAsync(Accepting(HttpMethod.Post, $"{Url}/{id}/log",
            new { kind = "Décision", text = point }, Id(created))), HttpStatusCode.BadRequest));
        Assert.Equal(HttpStatusCode.NotFound, (await second.SendAsync(Accepting(HttpMethod.Post, $"{Url}/{id}/log",
            new { kind = "Point de situation", text = point }, Id(created)))).StatusCode);
        var entry = await Json(await manager.SendAsync(Accepting(HttpMethod.Post, $"{Url}/{id}/log", new { kind = "Point de situation", text = point }, Id(created))));
        Assert.Equal(("Point de situation", point, $"gest.{tag}", false), (Str(entry, "kind"), Str(entry, "text"), Str(entry, "author"), entry.GetProperty("automatic").GetBoolean()));
        await using (var db = api.Database())
        {
            Assert.Equal("Acceptée", (await db.Proposals.AsNoTracking().SingleAsync(p => p.Id == Id(created))).Status);
            Assert.True(await db.AuditEntries.AnyAsync(a => a.EntityType == "exercise" && a.EntityId == id && a.Field == "journal de l'opération"
                && a.Origin == "Rédaction assistée" && a.Author == $"gest.{tag}"));
        }

        // L'opération finie, la demande d'un point de situation encore ouverte ne lit plus ses sources (409).
        var late = await Json(await Ask(second, "situation-report", id));
        await Json(await manager.PostAsJsonAsync($"{Url}/{id}/finish",
            new { result = "Atteint", presences = new[] { new { principalType = "User", principalId = $"membre.{tag}", present = true } } }));
        Assert.Equal(409, (await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(late)}/exercise")).Status);

        // Retour d'expérience : sur l'exercice Réalisé, accepté par sa route, retouché ; la clôture le reprend.
        var asked = await Json(await Ask(manager, "exercise-feedback", id));
        var (feedbackStatus, feedbackSources) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(asked)}/exercise");
        Assert.Equal(200, feedbackStatus);
        Assert.Contains("Résultat au regard des objectifs : Atteint", Str(feedbackSources, "text"));
        Assert.Contains($"[Point de situation] {point}", Str(feedbackSources, "text"));
        const string feedback = "### Ce qui a marché\n\nLa décision a été rapide.\n\n### Ce qui a manqué\n\nRien.\n\n### Ce qui change\n\nRien.";
        var (_, proposal) = await Deposit(factory, Id(asked), id, "feedback", feedback);
        Assert.Equal(HttpStatusCode.Forbidden, (await As(factory, $"membre.{tag}").PutAsJsonAsync($"{Url}/{id}/feedback", new { feedback })).StatusCode);
        var kept = await Json(await manager.SendAsync(Accepting(HttpMethod.Put, $"{Url}/{id}/feedback", new { feedback = feedback + "\n\nRelu." }, Id(proposal))));
        Assert.Equal(("Réalisé", feedback + "\n\nRelu."), (Str(kept, "status"), Str(kept, "feedback")));
        await using (var db = api.Database())
        {
            Assert.Equal("Corrigée", (await db.Proposals.AsNoTracking().SingleAsync(p => p.Id == Id(proposal))).Status);
            Assert.True(await db.AuditEntries.AnyAsync(a => a.EntityType == "exercise" && a.EntityId == id && a.Field == "feedback"
                && a.Origin == "Rédaction assistée" && a.Author == $"gest.{tag}"));
        }
        var closed = await Json(await manager.PostAsJsonAsync($"{Url}/{id}/closure", new { }));
        Assert.Equal(("Clos", feedback + "\n\nRelu."), (Str(closed, "status"), Str(closed, "feedback")));
    }
}

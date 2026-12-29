using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Features;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;
using Tafarina.Api.Modules.ChangeEnablement;
using Tafarina.Api.Modules.ContinualImprovement;
using Tafarina.Api.Modules.IncidentManagement;
using Tafarina.Api.Modules.KnowledgeManagement;
using Tafarina.Api.Modules.ProblemManagement;
using Tafarina.Api.Modules.ProjectManagement;
using Tafarina.Api.Modules.ServiceConfigurationManagement;
using Tafarina.Api.Modules.ServiceLevelManagement;
using Tafarina.Api.Modules.ServiceRequestManagement;

namespace Tafarina.Api.Core.Pilotage;

/// <summary>Console personnalisée par rôle.</summary>
[ApiController]
[Route("api/console")]
[Authorize(Policy = "User")]
public class ConsoleController(AppDbContext db, PerimeterAccess access, Tafarina.Api.Core.Organisation.OrganisationClock clock) : ControllerBase
{
    /// <summary>
    /// Console adaptée au rôle : User = mon activité, Manager/Admin = pilotage du processus.
    /// PER-09 : mon activité se limite à mes périmètres, le pilotage aux périmètres dont je
    /// suis gestionnaire ; l'Admin voit tout et peut filtrer par périmètre (<c>perimeter</c>).
    /// F15, constat 2 : <c>limit</c> (1 à 50) réduit chaque liste à ses premières lignes et rend leur
    /// total dans <c>totals</c>. #823 (option B) : sans lui (« Voir les N », serveur MCP, application
    /// mobile), chaque liste s'arrête à <see cref="WholeCap"/> lignes, son total toujours dans <c>totals</c>.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? perimeter, [FromQuery] int? limit, [FromServices] IFeatureGate features)
    {
        var scope = await access.GetAsync();
        var all = scope.Global && perimeter is null;
        var seen = (perimeter is { } only ? (scope.Sees(only) ? [only] : []) : scope.Ids).ToList();
        var managed = (perimeter is { } one ? (scope.ManagerOn(one) ? [one] : []) : scope.ManagedIds).ToList();
        var me = User.Identity?.Name ?? "";
        // L'AD ignore la casse des identifiants : la comparaison aussi (M2,
        // revue du 2026-10-06). Couvre les données enregistrées avant que le
        // jeton ne porte le sAMAccountName de l'annuaire.
        var meKey = me.ToLowerInvariant();
        // SOC-10 : ce qui est confié à l'un de mes groupes AD est aussi à moi.
        var groups = User.GroupKeys();
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "User";
        // L'échéance est une date (stockée à minuit UTC) : une action n'est en
        // retard qu'à partir du LENDEMAIN de son échéance, pas dès le matin
        // du jour même (M6, revue du 2026-10-06).
        var today = clock.Today;   // ORG-12 : le jour de l'organisation (dates du calendrier, rangées à minuit UTC)
        var startOfToday = clock.StartOfDayUtc(today);   // le même jour, pour comparer un instant (échéance d'une demande)

        // #823 (option B) : les listes les plus longues se comptent et se coupent en base, au lieu d'être lues entières
        // puis coupées après coup : sur une grande base (8 500 CI à vérifier, 4 400 décisions), chaque ouverture de la
        // console durait de 0,7 à 2,2 s. Une liste lue en plusieurs fois (décisions, revues) additionne ses comptes.
        var cap = limit is > 0 ? Math.Min(limit.Value, 50) : WholeCap;
        var counted = new Dictionary<string, int>();
        async Task<List<T>> Page<T>(string name, IQueryable<T> query)
        {
            counted[name] = counted.GetValueOrDefault(name) + await query.CountAsync();
            return await query.Take(cap).ToListAsync();
        }

        // --- Bloc personnel (tous les rôles) ---
        var myProblems = await db.Problems.AsNoTracking()
            .Where(p => p.CreatedBy.ToLower() == meKey && p.Status != "Clos" && (all || seen.Contains(p.PerimeterId)))
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new { p.Id, p.Reference, p.Title, p.Status, p.Priority, p.CreatedAt })
            .Take(10).ToListAsync();

        var myActions = await db.Actions.AsNoTracking()
            .Include(a => a.Raci).Include(a => a.Problem)
            .Where(a => a.Status != "Terminée" && a.Status != "Annulée" && (all || seen.Contains(a.Problem!.PerimeterId))
                        && a.Raci.Any(r => r.AssigneeType == "Group"
                            ? groups.Contains(r.AssigneeId.ToLower()) : r.AssigneeId.ToLower() == meKey))
            .OrderBy(a => a.DueDate)
            .Select(a => new
            {
                a.Id, a.Title, a.Status, a.DueDate,
                MyRoles = a.Raci.Where(r => r.AssigneeType == "Group"
                    ? groups.Contains(r.AssigneeId.ToLower()) : r.AssigneeId.ToLower() == meKey).Select(r => r.Role).Distinct(),
                Problem = new { a.Problem!.Id, a.Problem.Reference, a.Problem.Title },
                Overdue = a.DueDate != null && a.DueDate < today
            }).ToListAsync();

        // Continuité (SCM-21, SCM-22, SCM-37) : mes étapes d'une opération en cours, mes exercices à préparer ou en retard, mes
        // services à exercer ou à la preuve à confirmer, mes durées à revoir — à qui elles reviennent, où qu'il soit affecté.
        var continuity = await Modules.ServiceContinuityManagement.ContinuityFollowUps.ComputeAsync(db, today, DateTime.UtcNow, clock.Zone);
        static List<Item> ContinuityItems(IEnumerable<Modules.ServiceContinuityManagement.ContinuityFollowUp> rows) =>
            Modules.ServiceContinuityManagement.ContinuityFollowUps.Merged(rows).Select(x => new Item(x.Type, x.Id, x.Reference, x.Title, x.Status)).ToList();
        var myContinuity = ContinuityItems(continuity.Steps.Concat(continuity.Preparing).Concat(continuity.LateExercises).Concat(continuity.Services).Concat(continuity.Durations)
            .Where(x => Principals.Designates(meKey, groups, x.OwnerType, x.OwnerId)));

        // Enregistrements des autres processus dont je suis responsable (assigné, propriétaire).
        var myAssignments = new List<Item>();
        // PRB-21 : les problèmes dont je suis le gestionnaire.
        myAssignments.AddRange(await Mine(db.Problems, "problem", meKey, groups, ["Résolu", "Clos"], all, seen));
        myAssignments.AddRange(await Mine(db.Incidents, "incident", meKey, groups, Incident.Done, all, seen));
        myAssignments.AddRange(await Mine(db.ServiceRequests, "request", meKey, groups, ServiceRequest.Done, all, seen));
        myAssignments.AddRange(await Mine(db.Changes, "change", meKey, groups, Change.Done, all, seen));
        myAssignments.AddRange(await Mine(db.Improvements, "improvement", meKey, groups, Improvement.Done, all, seen));
        // PRJ-34 : mes projets (chef de projet) dans Mon travail.
        myAssignments.AddRange(await Mine(db.Projects, "project", meKey, groups, Project.Done, all, seen));
        // Conformité NIS 2 : mes évaluations ouvertes (pilote), jusqu'à leur validation.
        myAssignments.AddRange(await Mine(db.Assessments, "assessment", meKey, groups, ["Validée"], all, seen));

        // PRJ-34 : projets hors tolérance (délai, coût, prévision de fin) ou à jalons en retard.
        var todayDate = clock.Today;
        var openProjects = await db.Projects.AsNoTracking()
            .Where(p => !Project.Done.Contains(p.Status) && (all || seen.Contains(p.PerimeterId))).ToListAsync();
        var projectIds = openProjects.Select(p => p.Id).ToList();
        var lateMilestones = (await db.Milestones.AsNoTracking()
                .Where(m => projectIds.Contains(m.ProjectId) && m.AchievedAt == null && m.DueDate != null && m.DueDate < todayDate)
                .Select(m => m.ProjectId).ToListAsync())
            .GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        var projectItems = (await db.WorkItems.AsNoTracking().Where(w => projectIds.Contains(w.ProjectId)).ToListAsync()).ToLookup(w => w.ProjectId);
        var projectSprints = (await db.Sprints.AsNoTracking().Where(x => projectIds.Contains(x.ProjectId)).ToListAsync()).ToLookup(x => x.ProjectId);
        var projectPhases = (await db.ProjectPhases.AsNoTracking().Where(x => projectIds.Contains(x.ProjectId)).ToListAsync()).ToLookup(x => x.ProjectId);
        var projectAlerts = openProjects.Select(p =>
        {
            var reasons = new List<string>();
            if (ProjectHealth.TimeTolerance(p, todayDate) == ProjectHealth.Out) reasons.Add("délai hors tolérance");
            if (ProjectHealth.CostTolerance(p) == ProjectHealth.Out) reasons.Add("coût hors tolérance");
            if (ProjectHealth.ForecastEnd(p, projectItems[p.Id].ToList(), projectSprints[p.Id].ToList(), projectPhases[p.Id].ToList(), todayDate).Tolerance == ProjectHealth.Out)
                reasons.Add("fin prévue hors tolérance");
            if (lateMilestones.GetValueOrDefault(p.Id) is var late and > 0) reasons.Add($"{late} jalon(s) en retard");
            return (Project: p, Reasons: reasons);
        }).Where(x => x.Reasons.Count > 0).ToList();
        Item AlertItem((Project Project, List<string> Reasons) x) =>
            new("project", x.Project.Id, x.Project.Reference, x.Project.Title, string.Join(", ", x.Reasons));
        var myProjectAlerts = projectAlerts.Where(x => x.Project.OwnerId != null && (x.Project.OwnerType == "Group"
                ? groups.Contains(x.Project.OwnerId.ToLower()) : x.Project.OwnerId.ToLower() == meKey))
            .Select(AlertItem).ToList();

        // INC-24 : incidents ouverts en risque ou hors délai — les miens (Urgent du responsable).
        var now = DateTime.UtcNow;
        var slaOpen = (await db.Incidents.AsNoTracking()
                .Where(i => !Incident.Done.Contains(i.Status) && i.Status != "En attente" && i.ResolutionDueAt != null
                            && (all || seen.Contains(i.PerimeterId)))
                .ToListAsync())
            .Select(i => new { i, State = IncidentSla.State(i, now) })
            .Where(x => x.State is IncidentSla.AtRisk or IncidentSla.Breached)
            .OrderBy(x => x.i.ResolutionDueAt).ToList();
        var mySla = slaOpen.Where(x => x.i.OwnerId != null && (x.i.OwnerType == "Group"
                ? groups.Contains(x.i.OwnerId.ToLower()) : x.i.OwnerId.ToLower() == meKey))
            .Select(x => new Item("incident", x.i.Id, x.i.Reference, x.i.Title, x.State)).ToList();
        // F15, constat 4 : un incident déjà dans « mes incidents » n'est pas recompté dans ceux des périmètres gérés.
        var mySlaIds = mySla.Select(x => x.Id).ToHashSet();

        // CHG-30, CHG-31 : changements à relancer — les miens (responsable).
        var followUps = (await db.Changes.AsNoTracking()
                .Where(c => (c.Status == "Planifié" || c.Status == "Mis en œuvre") && (all || seen.Contains(c.PerimeterId)))
                .ToListAsync())
            .Select(c => (c, Reason: c.FollowUp(now))).Where(x => x.Reason is not null).ToList();
        var myFollowUps = followUps.Where(x => x.c.OwnerId != null && (x.c.OwnerType == "Group"
                ? groups.Contains(x.c.OwnerId.ToLower()) : x.c.OwnerId.ToLower() == meKey))
            .Select(x => new Item("change", x.c.Id, x.c.Reference, x.c.Title, x.Reason!)).ToList();

        // INC-26 : incidents En attente depuis plus de 5 jours ouvrés — les miens (responsable).
        var heldLong = (await db.Incidents.AsNoTracking()
                .Where(i => i.Status == "En attente" && (all || seen.Contains(i.PerimeterId))).OrderBy(i => i.OnHoldSince).ToListAsync())
            .Select(i => (i, Reason: i.HoldFollowUp(now))).Where(x => x.Reason is not null).ToList();
        var myHeldLong = heldLong.Where(x => x.i.OwnerId != null && (x.i.OwnerType == "Group"
                ? groups.Contains(x.i.OwnerId.ToLower()) : x.i.OwnerId.ToLower() == meKey))
            .Select(x => new Item("incident", x.i.Id, x.i.Reference, x.i.Title, x.Reason!)).ToList();

        // KB-13 : articles publiés jugés peu utiles (3 « pas utile » de plus que d'« utile ») — les miens.
        var margin = Modules.KnowledgeManagement.KnowledgeArticle.UnhelpfulMargin;
        var unhelpful = await db.KnowledgeArticles.AsNoTracking()
            .Where(a => a.Status == "Publié" && a.NotHelpfulCount - a.HelpfulCount >= margin && (all || seen.Contains(a.PerimeterId)))
            .OrderByDescending(a => a.NotHelpfulCount - a.HelpfulCount).ToListAsync();
        Item Unhelpful(Modules.KnowledgeManagement.KnowledgeArticle a) =>
            new("article", a.Id, a.Reference, a.Title, $"Peu utile : {a.NotHelpfulCount} « pas utile », {a.HelpfulCount} « utile »");
        var myUnhelpful = unhelpful.Where(a => a.OwnerId != null && (a.OwnerType == "Group"
                ? groups.Contains(a.OwnerId.ToLower()) : a.OwnerId.ToLower() == meKey)).Select(Unhelpful).ToList();

        // CSI-15 : mes contrôles de durabilité arrivés à leur date.
        var myFollowUpChecks = (await db.Improvements.AsNoTracking()
                .Where(x => x.Status == "Réalisée" && x.FollowUpDate != null && x.FollowUpDate <= today && x.FollowUpDoneAt == null
                            && (all || seen.Contains(x.PerimeterId))).OrderBy(x => x.FollowUpDate).ToListAsync())
            .Where(x => x.OwnerId != null && (x.OwnerType == "Group" ? groups.Contains(x.OwnerId.ToLower()) : x.OwnerId.ToLower() == meKey))
            .Select(x => new Item("improvement", x.Id, x.Reference, x.Title, $"Contrôle de durabilité du {x.FollowUpDate:dd/MM/yyyy}")).ToList();

        // CFG-15 : CI En service non vérifiés depuis 12 mois — les miens (propriétaire), puis ceux des
        // périmètres gérés. Même calcul que la relance par notification (DatedEvents) : les deux
        // doivent rester alignés.
        var verifyLimit = today.AddMonths(-12);
        IQueryable<ConfigurationItem> Stale() => db.ConfigurationItems.AsNoTracking()
            .Where(c => c.Status == "En service" && (c.LastVerifiedAt ?? c.CreatedAt) < verifyLimit)
            .OrderBy(c => c.LastVerifiedAt ?? c.CreatedAt).ThenBy(c => c.Id);
        static List<Item> ToVerify(IEnumerable<ConfigurationItem> cis) => cis.Select(c => new Item("ci", c.Id, c.Reference, c.Title,
            $"Dernière vérification : {c.LastVerifiedAt ?? c.CreatedAt:dd/MM/yyyy}")).ToList();
        var myToVerify = ToVerify(await Page("myCisToVerify", Stale()
            .Where(c => (all || seen.Contains(c.PerimeterId)) && c.OwnerId != null
                        && (c.OwnerType == "Group" ? groups.Contains(c.OwnerId.ToLower()) : c.OwnerId.ToLower() == meKey))));

        // CAR-17 : CI de la carte d'un service En service sans test de restauration réussi depuis 12 mois — les miens
        // (propriétaire), puis ceux des périmètres gérés.
        var restorationDue = (await Modules.ServiceConfigurationManagement.Resilience.DueAsync(db, today))
            .Where(c => all || seen.Contains(c.PerimeterId))
            .Select(c => (c, Item: new Item("ci", c.Id, c.Reference, c.Title,
                c.LastSuccess is { } last ? $"Dernier test réussi : {last:dd/MM/yyyy}" : "Jamais testé"))).ToList();
        var myRestorationDue = restorationDue.Where(x => x.c.OwnerId != null && (x.c.OwnerType == "Group"
                ? groups.Contains(x.c.OwnerId.ToLower()) : x.c.OwnerId.ToLower() == meKey))
            .Select(x => x.Item).ToList();

        object? management = null;
        // ADR-0014 D4 : le pilotage revient à qui est gestionnaire d'au moins un périmètre.
        if (all || managed.Count > 0)
        {
            // --- Bloc pilotage (Manager / Admin) ---
            var toQualify = await Page("toQualify", db.Problems.AsNoTracking()
                .Where(p => p.Status == "Nouveau" && (all || managed.Contains(p.PerimeterId))).OrderBy(p => p.CreatedAt).ThenBy(p => p.Id)
                .Select(p => new { p.Id, p.Reference, p.Title, p.Priority, p.CreatedAt, p.CreatedByDisplayName }));

            var inAnalysisNoRootCause = await Page("inAnalysisNoRootCause", db.Problems.AsNoTracking()
                .Where(p => p.Status == "En analyse" && (p.RootCause == null || p.RootCause == "") && (all || managed.Contains(p.PerimeterId)))
                .OrderBy(p => p.CreatedAt).ThenBy(p => p.Id)
                .Select(p => new { p.Id, p.Reference, p.Title, p.Priority, AnalysesCount = p.Analyses.Count }));

            var knownErrorsNoAction = await Page("knownErrorsNoAction", db.Problems.AsNoTracking()
                .Where(p => p.Status == "Erreur connue" && !p.Actions.Any(a => a.Status != "Annulée") && (all || managed.Contains(p.PerimeterId)))
                .OrderBy(p => p.CreatedAt).ThenBy(p => p.Id)
                .Select(p => new { p.Id, p.Reference, p.Title, p.Priority }));

            var overdue = await Page("overdueActions", db.Actions.AsNoTracking()
                .Where(a => a.Status != "Terminée" && a.Status != "Annulée"
                            && a.DueDate != null && a.DueDate < today && (all || managed.Contains(a.Problem!.PerimeterId)))
                .OrderBy(a => a.DueDate).ThenBy(a => a.Id)
                .Select(a => new
                {
                    a.Id, a.Title, a.DueDate,
                    Problem = new { a.Problem!.Id, a.Problem.Reference },
                    Responsibles = a.Raci.Where(r => r.Role == "R").Select(r => r.AssigneeDisplayName).ToList()
                }));

            var majorIncidents = await Page("majorIncidents", db.Incidents.AsNoTracking()
                .Where(i => i.IsMajor && !Incident.Done.Contains(i.Status) && (all || managed.Contains(i.PerimeterId)))
                .OrderBy(i => i.CreatedAt).ThenBy(i => i.Id)
                // INC-13 : un majeur sans responsable est signalé « Responsable à désigner ».
                .Select(i => new Item("incident", i.Id, i.Reference, i.Title,
                    i.OwnerId == null || i.OwnerId == "" ? "Responsable à désigner" : i.Status)));

            // Décisions de gestionnaire en attente : autoriser, approuver, valider.
            var decisions = new List<Item>();
            // PRB-22 : incident majeur résolu sans problème relié — un problème est à ouvrir.
            var withProblem = db.ItemLinks.Where(l => l.FromType == "incident" && l.ToType == "problem").Select(l => l.FromId)
                .Union(db.ItemLinks.Where(l => l.ToType == "incident" && l.FromType == "problem").Select(l => l.ToId));
            decisions.AddRange(await Page("decisions", db.Incidents.AsNoTracking()
                .Where(i => i.IsMajor && Incident.Done.Contains(i.Status) && !withProblem.Contains(i.Id) && (all || managed.Contains(i.PerimeterId)))
                .OrderBy(i => i.ResolvedAt).ThenBy(i => i.Id)
                .Select(i => new Item("incident", i.Id, i.Reference, i.Title, "Problème à ouvrir"))));
            decisions.AddRange(await Page("decisions", InStatus(db.Changes, "change", all, managed, "Demandé", "Évalué")));
            decisions.AddRange(await Page("decisions", InStatus(db.ServiceRequests, "request", all, managed, "Soumise")));
            // CSI-22 : revue du registre — une amélioration proposée depuis plus de 30 jours est signalée comme telle.
            decisions.AddRange((await Page("decisions", db.Improvements.AsNoTracking()
                    .Where(x => x.Status == "Proposée" && (all || managed.Contains(x.PerimeterId))).OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)))
                .Select(x => new Item("improvement", x.Id, x.Reference, x.Title, (now - x.CreatedAt).TotalDays > 30
                    ? $"Proposée depuis {(int)(now - x.CreatedAt).TotalDays} jours : revue du registre" : x.Status)));
            // Connaissances : brouillons soumis à publication (KB-21), archivages demandés à la revue (KB-17).
            decisions.AddRange(await Page("decisions", db.KnowledgeArticles.AsNoTracking()
                .Where(a => a.Status == "Brouillon" && a.SubmittedAt != null && (all || managed.Contains(a.PerimeterId))).OrderBy(a => a.SubmittedAt).ThenBy(a => a.Id)
                .Select(a => new Item("article", a.Id, a.Reference, a.Title, "À publier"))));
            decisions.AddRange(await Page("decisions", db.KnowledgeArticles.AsNoTracking()
                .Where(a => a.Status == "Publié" && a.ArchiveRequestedAt != null && (all || managed.Contains(a.PerimeterId))).OrderBy(a => a.ArchiveRequestedAt).ThenBy(a => a.Id)
                .Select(a => new Item("article", a.Id, a.Reference, a.Title, "Archivage demandé"))));

            // REQ-30 : demandes en retard (le lendemain de l'échéance).
            // Un jour saisi se compare à la date du jour, un instant calculé à minuit de l'organisation (ORG-11, ORG-12).
            var latest = startOfToday > today ? startOfToday : today;
            var overdueRequests = (await db.ServiceRequests.AsNoTracking()
                    .Where(r => r.DueDate != null && r.DueDate < latest && !ServiceRequest.Done.Contains(r.Status) && (all || managed.Contains(r.PerimeterId)))
                    .OrderBy(r => r.DueDate).ToListAsync())
                .Where(r => r.IsOverdue(today, startOfToday))
                .Select(r => new Item("request", r.Id, r.Reference, r.Title, r.Status)).ToList();

            // CHG-27 : modèles standard suspendus après un échec, à revoir (le changement en échec y mène).
            var suspended = await db.StandardChangeModels.AsNoTracking().Where(m => m.SuspendedAt != null && m.SuspendedByChangeId != null)
                .ToDictionaryAsync(m => m.SuspendedByChangeId!.Value, m => m.Name);
            var suspendedIds = suspended.Keys.ToList();
            decisions.AddRange((await Page("decisions", db.Changes.AsNoTracking()
                    .Where(c => suspendedIds.Contains(c.Id) && (all || managed.Contains(c.PerimeterId))).OrderBy(c => c.Id)))
                .Select(c => new Item("change", c.Id, c.Reference, c.Title, $"Modèle standard « {suspended[c.Id]} » suspendu : revue à faire")));

            // PRJ-34 : projets en cadrage, à valider par un gestionnaire.
            decisions.AddRange(await Page("decisions", db.Projects.AsNoTracking()
                .Where(p => p.Status == "Cadrage" && (all || managed.Contains(p.PerimeterId))).OrderBy(p => p.CreatedAt).ThenBy(p => p.Id)
                .Select(p => new Item("project", p.Id, p.Reference, p.Title, "À valider"))));

            // Revues échues : articles publiés et SLA en vigueur dont la date de revue est passée.
            var reviewsDue = new List<Item>();
            reviewsDue.AddRange(await Page("reviewsDue", db.KnowledgeArticles.AsNoTracking()
                .Where(a => a.Status == "Publié" && a.ReviewDate != null && a.ReviewDate < today && (all || managed.Contains(a.PerimeterId)))
                .OrderBy(a => a.ReviewDate).ThenBy(a => a.Id)
                .Select(a => new Item("article", a.Id, a.Reference, a.Title, a.Status))));
            // KB-12 : article d'erreur connue dont le problème est clos « Corrigé » : à archiver.
            var fixedProblems = db.Problems.Where(p => p.Status == "Clos" && p.ClosureCode == "Corrigé").Select(p => p.Id);
            reviewsDue.AddRange(await Page("reviewsDue", db.KnowledgeArticles.AsNoTracking()
                .Where(a => a.Status == "Publié" && a.ArticleType == "Erreur connue" && (all || managed.Contains(a.PerimeterId))
                            && db.ItemLinks.Any(l => (l.FromType == "article" && l.FromId == a.Id && l.ToType == "problem" && fixedProblems.Contains(l.ToId))
                                                  || (l.ToType == "article" && l.ToId == a.Id && l.FromType == "problem" && fixedProblems.Contains(l.FromId))))
                .OrderBy(a => a.Id)
                .Select(a => new Item("article", a.Id, a.Reference, a.Title, "À archiver : problème corrigé"))));
            reviewsDue.AddRange(await Page("reviewsDue", db.Agreements.AsNoTracking()
                .Where(a => a.Status == "En vigueur" && a.ReviewDate != null && a.ReviewDate < today && (all || managed.Contains(a.PerimeterId)))
                .OrderBy(a => a.ReviewDate).ThenBy(a => a.Id)
                .Select(a => new Item("agreement", a.Id, a.Reference, a.Title, a.Status))));
            // SLM-24 : SLA en vigueur expirant dans les 30 jours, à renouveler avant l'échéance (comme la notification).
            var expiringLimit = today.AddDays(30);
            var expiringAgreements = (await db.Agreements.AsNoTracking()
                    .Where(a => a.Status == "En vigueur" && a.ValidTo != null && a.ValidTo >= today && a.ValidTo <= expiringLimit
                                && (all || managed.Contains(a.PerimeterId)))
                    .OrderBy(a => a.ValidTo).ToListAsync())
                .Select(a => new Item("agreement", a.Id, a.Reference, a.Title, $"Expire le {a.ValidTo:dd/MM/yyyy}")).ToList();
            // NIS-16 : évaluation NIS 2 validée arrivée à la date de la prochaine évaluation.
            reviewsDue.AddRange(await Page("reviewsDue", db.Assessments.AsNoTracking()
                .Where(a => a.Status == "Validée" && a.NextAssessmentDate != null && a.NextAssessmentDate <= today && (all || managed.Contains(a.PerimeterId)))
                .OrderBy(a => a.NextAssessmentDate).ThenBy(a => a.Id)
                .Select(a => new Item("assessment", a.Id, a.Reference, a.Title, "À renouveler"))));

            // INC-41 : incidents cyber pas encore qualifiés ; DRG-11 : échéances légales proches (moins de 6 h) ou dépassées.
            var regulatory = (await db.Incidents.AsNoTracking()
                    .Where(i => i.IsSecurity && i.QualifiedAt == null && i.Status != "Clos" && (all || managed.Contains(i.PerimeterId)))
                    .OrderBy(i => i.CreatedAt).ToListAsync())
                .Select(i => new Item("incident", i.Id, i.Reference, i.Title, $"À qualifier ({Elapsed(now - i.CreatedAt)} depuis la déclaration)"))
                .ToList();
            regulatory.AddRange((await db.RegulatoryNotifications.AsNoTracking()
                    .Where(d => !Modules.RegulatoryNotifications.RegulatoryNotification.Done.Contains(d.Status) && (all || managed.Contains(d.PerimeterId)))
                    .ToListAsync())
                .Select(d => (d, Next: d.NextDue()))
                .Where(x => x.Next is { } n && n.Due - now < TimeSpan.FromHours(6))
                .OrderBy(x => x.Next!.Value.Due)
                .Select(x => new Item("notification", x.d.Id, x.d.Reference, x.d.Title, x.Next!.Value.Due < now
                    ? $"{x.Next.Value.Step} : échéance dépassée de {Elapsed(now - x.Next.Value.Due)}"
                    : $"{x.Next.Value.Step} : {Elapsed(x.Next.Value.Due - now)} restantes")));

            // CFG-40 : sas de staging des périmètres gérés — actifs à rapprocher, en conflit, inconnus (CFG-42).
            var staged = await db.DiscoveredAssets.AsNoTracking()
                .Where(a => Modules.ServiceConfigurationManagement.DiscoveredAsset.Open.Contains(a.Status) && (all || managed.Contains(a.PerimeterId)))
                .Select(a => new { a.Status, a.InDirectory, a.MatchedCiId }).ToListAsync();
            var staging = new
            {
                ToReconcile = staged.Count(a => a.Status == Modules.ServiceConfigurationManagement.DiscoveredAsset.ToReconcile),
                Conflicts = staged.Count(a => a.Status == Modules.ServiceConfigurationManagement.DiscoveredAsset.InConflict),
                Unknown = staged.Count(a => !a.InDirectory && a.MatchedCiId == null),
            };

            // CFG-53, F15 constat 75 : clés d'hôte et certificats changés des périmètres gérés (« Urgent ») : la
            // découverte refuse la connexion tant que l'Admin n'a pas vérifié l'empreinte.
            var hostKeyChanges = (await db.SshHostKeys.AsNoTracking()
                    .Where(k => k.PendingFingerprint != null && (all || managed.Contains(k.PerimeterId))).OrderBy(k => k.PendingSeenAt).ToListAsync())
                .Select(k => new Item(Modules.ServiceConfigurationManagement.HostKeyChange.Type, k.Id, Modules.ServiceConfigurationManagement.HostKeyChange.Reference(k),
                    Modules.ServiceConfigurationManagement.HostKeyChange.Title(k), $"Connexion refusée depuis {Elapsed(now - (k.PendingSeenAt ?? now))}")).ToList();

            // TRI-07, F15 constat 1 : pannes probables ouvertes des périmètres gérés, le tri assisté activé (« Urgent ») ;
            // une ligne mène au parent proposé (le plus ancien incident du groupe, ou son parent, INC-16).
            var outages = new List<Item>();
            if (await features.IsEnabledAsync(FeatureCatalog.AssistedTriage, HttpContext.RequestAborted))
            {
                var open = await db.ProbableOutages.AsNoTracking().Include(o => o.Members)
                    .Where(o => o.ClosedAt == null && (all || managed.Contains(o.PerimeterId))).OrderBy(o => o.CreatedAt).ToListAsync();
                var memberIds = open.SelectMany(o => o.Members.Select(m => m.IncidentId)).Distinct().ToList();
                var members = await db.Incidents.AsNoTracking()
                    .Where(i => memberIds.Contains(i.Id) && InternalOutagesController.Open.Contains(i.Status))
                    .Select(i => new { i.Id, i.Reference, i.CreatedAt, i.ParentId, i.PerimeterId }).ToListAsync();
                var parentIds = members.Where(i => i.ParentId != null).Select(i => i.ParentId!.Value).Distinct().ToList();
                var parents = await db.Incidents.AsNoTracking().Where(i => parentIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.Reference);
                var serviceIds = open.Where(o => o.ServiceId != null).Select(o => o.ServiceId!.Value).Distinct().ToList();
                var services = await db.Services.AsNoTracking().Where(x => serviceIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Title);
                foreach (var o in open)
                {
                    // TRI-11 : seuls comptent les incidents restés dans le périmètre de la panne (déplacés avant que l'API ne les en retire).
                    var group = members.Where(i => i.PerimeterId == o.PerimeterId && o.Members.Any(m => m.IncidentId == i.Id)).OrderBy(i => i.CreatedAt).ThenBy(i => i.Id).ToList();
                    if (group.Count < ProbableOutage.MinMembers) continue;
                    var first = group[0];
                    var parentId = first.ParentId ?? first.Id;
                    var parentRef = first.ParentId is int pid && parents.TryGetValue(pid, out var r) ? r : first.Reference;
                    var on = o.ServiceId is int sid && services.TryGetValue(sid, out var title) ? title : "un même service";
                    outages.Add(new Item("incident", parentId, parentRef, $"{group.Count} incidents ouverts sur {on}",
                        $"Panne probable depuis {Elapsed(now - first.CreatedAt)}"));
                }
            }

            // CMA-03, F15 constat 1 : propositions de la CMDB assistée à décider, par tâche (« Décisions »), la
            // fonctionnalité activée ; même file que GET /api/assisted-cmdb/proposals.
            object? assistedCmdb = null;
            if (await features.IsEnabledAsync(FeatureCatalog.AssistedCmdb, HttpContext.RequestAborted))
            {
                var byField = await db.Proposals.AsNoTracking()
                    .Where(x => x.Feature == FeatureCatalog.AssistedCmdb && x.TargetType == "ci" && x.Status == Proposal.Open
                                && (all || managed.Contains(x.PerimeterId)) && db.ConfigurationItems.Any(c => c.Id == x.TargetId))
                    .GroupBy(x => x.Field).Select(g => new { Field = g.Key, Count = g.Count() }).ToListAsync();
                var tasks = byField.GroupBy(f => AssistedCmdbProposalsController.TaskOfField.GetValueOrDefault(f.Field, ""))
                    .Where(g => g.Key != "")
                    .Select(g => new { Task = g.Key, Label = AssistedCmdbTasks.Labels.GetValueOrDefault(g.Key, g.Key), Count = g.Sum(x => x.Count) })
                    .OrderByDescending(t => t.Count).ToList();
                if (tasks.Count > 0) assistedCmdb = new { Total = tasks.Sum(t => t.Count), Tasks = tasks };
            }

            // CSI-21 : améliorations En cours dont l'échéance est passée, comme la notification au porteur (« Relances ») : en
            // retard à partir du lendemain de l'échéance (PRB-19), de la plus ancienne échéance à la plus récente.
            var overdueImprovements = (await Page("overdueImprovements", db.Improvements.AsNoTracking()
                    .Where(i => i.Status == "En cours" && i.DueDate != null && i.DueDate < today && (all || managed.Contains(i.PerimeterId)))
                    .OrderBy(i => i.DueDate).ThenBy(i => i.Id)
                    .Select(i => new { i.Id, i.Reference, i.Title, i.DueDate })))
                .Select(i => new Item("improvement", i.Id, i.Reference, i.Title, $"Échéance le {i.DueDate:dd/MM/yyyy}")).ToList();

            // CFG-62 : agents d'inventaire silencieux depuis plus de 30 jours ou en retard de version (« Relances »).
            var agentsToFollow = (await db.DiscoveryAgents.AsNoTracking()
                    .Where(a => a.RevokedAt == null && (all || managed.Contains(a.PerimeterId))).OrderBy(a => a.Hostname).ToListAsync())
                .Select(a => (Agent: a, Reason: Modules.ServiceConfigurationManagement.Discovery.AgentReports.FollowUp(a, now)))
                .Where(x => x.Reason is not null)
                .Select(x => new Item("agent", x.Agent.Id, x.Agent.Hostname, x.Reason!, x.Agent.AgentVersion ?? "")).ToList();

            management = new
            {
                Staging = staging, ProbableOutages = outages, HostKeyChanges = hostKeyChanges, AgentsToFollow = agentsToFollow, AssistedCmdb = assistedCmdb, ToQualify = toQualify, InAnalysisNoRootCause = inAnalysisNoRootCause,
                KnownErrorsNoAction = knownErrorsNoAction, OverdueActions = overdue,
                MajorIncidents = majorIncidents, Decisions = decisions, ReviewsDue = reviewsDue,
                OverdueRequests = overdueRequests, OverdueImprovements = overdueImprovements, Regulatory = regulatory, ExpiringAgreements = expiringAgreements,
                // NIS-23 : exigences du référentiel NIS 2 encore sans texte (Admin, qui l'importe).
                ReferentialWithoutText = User.IsInRole("Admin")
                                   ? await db.SecurityRequirements.CountAsync(r => !r.Retired && (r.Text == null || r.Text == "")) : 0,
                // CHG-30, CHG-31 : changements à relancer des périmètres gérés.
                ChangeFollowUps = followUps.Where(x => all || managed.Contains(x.c.PerimeterId))
                                   .Select(x => new Item("change", x.c.Id, x.c.Reference, x.c.Title, x.Reason!)).ToList(),
                // KB-13 : articles jugés peu utiles des périmètres gérés.
                UnhelpfulArticles = unhelpful.Where(a => all || managed.Contains(a.PerimeterId)).Select(Unhelpful).ToList(),
                // PRB-32 : problèmes ouverts sans activité depuis 30 jours.
                IdleProblems = (await ProblemRules.IdleAsync(db, now, id => all || managed.Contains(id)))
                                   .Select(x => new Item("problem", x.Problem.Id, x.Problem.Reference, x.Problem.Title,
                                       $"Sans activité depuis le {x.LastActivity:dd/MM/yyyy}")).ToList(),
                // INC-26 : incidents En attente prolongée des périmètres gérés.
                IncidentFollowUps = heldLong.Where(x => all || managed.Contains(x.i.PerimeterId))
                                   .Select(x => new Item("incident", x.i.Id, x.i.Reference, x.i.Title, x.Reason!)).ToList(),
                // PRJ-34 : projets des périmètres gérés hors tolérance ou à jalons en retard.
                ProjectAlerts = projectAlerts.Where(x => all || managed.Contains(x.Project.PerimeterId)).Select(AlertItem).ToList(),
                // CFG-15 : CI à vérifier des périmètres gérés.
                CisToVerify = ToVerify(await Page("cisToVerify", Stale().Where(c => all || managed.Contains(c.PerimeterId)))),
                // CAR-17 : tests de restauration à refaire des périmètres gérés.
                RestorationTestsDue = restorationDue.Where(x => all || managed.Contains(x.c.PerimeterId)).Select(x => x.Item).ToList(),
                // Continuité : activations réelles et opérations à risque (« Urgent ») ; services à exercer, périmètres sans exercice de
                // crise, exercices et retours d'expérience en retard, preuves à confirmer (« Relances »), des périmètres gérés.
                ContinuityUrgent = ContinuityItems(continuity.Urgent.Where(x => all || managed.Contains(x.PerimeterId))),
                // SCM-41 : points de préparation à revoir — qui gère un périmètre qui suit l'organisation, sans la gérer, les lit aussi.
                ContinuityFollowUps = ContinuityItems(continuity.Services.Concat(continuity.Perimeters).Concat(continuity.LateExercises).Concat(continuity.Preparation).Concat(continuity.OfflineKits)
                                   .Where(x => all || managed.Contains(x.PerimeterId))
                                   .Concat(continuity.PreparationFollowed.Where(x => !all && managed.Contains(x.PerimeterId) && !managed.Contains(Perimeter.DefaultId)))),
                // INC-24 : incidents en risque ou hors délai des périmètres gérés.
                SlaIncidents = slaOpen.Where(x => (all || managed.Contains(x.i.PerimeterId)) && !mySlaIds.Contains(x.i.Id))
                                   .Select(x => new Item("incident", x.i.Id, x.i.Reference, x.i.Title, x.State)).ToList()
            };
        }

        var body = new
        {
            Role = role, Username = me, MyProblems = myProblems, MyActions = myActions, MyContinuity = myContinuity,
            MyAssignments = myAssignments, MySlaIncidents = mySla, MyProjectAlerts = myProjectAlerts,
            MyChangeFollowUps = myFollowUps, MyIncidentFollowUps = myHeldLong, MyUnhelpfulArticles = myUnhelpful, MyFollowUpChecks = myFollowUpChecks,
            MyCisToVerify = myToVerify, MyRestorationTestsDue = myRestorationDue, Management = management
        };
        return Ok(Capped(body, cap, counted));
    }

    /// <summary>#823 (option B) : lignes rendues par liste quand la console est demandée entière (« Voir les N »).</summary>
    public const int WholeCap = 1000;

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// F15, constat 2 : chaque liste (bloc personnel et pilotage) réduite à ses <paramref name="limit"/>
    /// premières lignes, son total dans <c>totals</c> sous le même nom : celui compté en base quand la liste
    /// y a été coupée (<paramref name="counted"/>, #823), sinon sa longueur. « Mes actions » mêle les actions
    /// en retard (« Urgent ») et les autres (« Mon travail ») : chaque part garde ses premières lignes et
    /// son total (<c>myActionsOverdue</c>, <c>myActionsOpen</c>).
    /// </summary>
    public static JsonObject Capped(object body, int limit, IReadOnlyDictionary<string, int>? counted = null)
    {
        var root = JsonSerializer.SerializeToNode(body, Web)!.AsObject();
        var totals = new JsonObject();
        void Cap(JsonObject o)
        {
            foreach (var (name, value) in o.ToList())
            {
                if (value is not JsonArray list) continue;
                totals[name] = counted is not null && counted.TryGetValue(name, out var n) ? n : list.Count;
                if (name == "myActions")
                {
                    var late = list.Where(a => a?["overdue"]?.GetValue<bool>() == true).ToList();
                    var rest = list.Where(a => a?["overdue"]?.GetValue<bool>() != true).ToList();
                    totals["myActionsOverdue"] = late.Count;
                    totals["myActionsOpen"] = rest.Count;
                    var kept = late.Take(limit).Concat(rest.Take(limit)).Select(a => a?.DeepClone()).ToArray();
                    o[name] = new JsonArray(kept);
                    continue;
                }
                while (list.Count > limit) list.RemoveAt(list.Count - 1);
            }
        }
        Cap(root);
        if (root["management"] is JsonObject management) Cap(management);
        root["totals"] = totals;
        return root;
    }

    /// <summary>
    /// NAV-04 : compteurs des files de travail que la navigation affiche à côté de leur entrée —
    /// actifs du sas de staging à traiter (à rapprocher ou en conflit, CFG-40) et propositions
    /// ouvertes de la CMDB assistée (CMA-03, la fonctionnalité activée). Comme la console
    /// (ADR-0014 D4), ils ne portent que sur les périmètres dont l'utilisateur est gestionnaire ;
    /// zéro pour qui n'en gère aucun. Deux comptages, sans liste : l'interface les relit en
    /// changeant de page, au plus une fois par minute.
    /// </summary>
    [HttpGet("counters")]
    public async Task<IActionResult> Counters([FromServices] IFeatureGate features)
    {
        var scope = await access.GetAsync();
        var managed = scope.ManagedIds.ToList();
        if (!scope.Global && managed.Count == 0) return Ok(new { Staging = 0, AssistedCmdb = 0 });
        var all = scope.Global;
        var staging = await db.DiscoveredAssets.AsNoTracking()
            .CountAsync(a => Modules.ServiceConfigurationManagement.DiscoveredAsset.Open.Contains(a.Status) && (all || managed.Contains(a.PerimeterId)));
        // Même file que GET /api/assisted-cmdb/proposals : propositions ouvertes sur un CI qui existe encore.
        var assisted = await features.IsEnabledAsync(FeatureCatalog.AssistedCmdb, HttpContext.RequestAborted)
            ? await db.Proposals.AsNoTracking()
                .CountAsync(x => x.Feature == FeatureCatalog.AssistedCmdb && x.TargetType == "ci" && x.Status == Proposal.Open
                                 && (all || managed.Contains(x.PerimeterId)) && db.ConfigurationItems.Any(c => c.Id == x.TargetId))
            : 0;
        return Ok(new { Staging = staging, AssistedCmdb = assisted });
    }

    /// <summary>Ligne de console désignant un enregistrement d'un processus.</summary>
    public record Item(string Type, int Id, string Reference, string Title, string Status);

    /// <summary>Durée lisible : « 5 h 20 », « 2 j 3 h ».</summary>
    public static string Elapsed(TimeSpan t) => t.TotalHours >= 48 ? $"{(int)t.TotalDays} j {t.Hours} h"
        : t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes:00}" : $"{Math.Max(0, t.Minutes)} min";

    private static Task<List<Item>> Mine<T>(DbSet<T> set, string type, string meKey, List<string> groups, string[] done,
        bool all, List<int> seen) where T : Record =>
        set.AsNoTracking()
            .Where(x => x.OwnerId != null && !done.Contains(x.Status) && (all || seen.Contains(x.PerimeterId))
                        && (x.OwnerType == "Group" ? groups.Contains(x.OwnerId.ToLower()) : x.OwnerId.ToLower() == meKey))
            .OrderBy(x => x.CreatedAt)
            .Select(x => new Item(type, x.Id, x.Reference, x.Title, x.Status)).ToListAsync();

    private static IQueryable<Item> InStatus<T>(DbSet<T> set, string type, bool all, List<int> managed, params string[] statuses) where T : Record =>
        set.AsNoTracking().Where(x => statuses.Contains(x.Status) && (all || managed.Contains(x.PerimeterId))).OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => new Item(type, x.Id, x.Reference, x.Title, x.Status));
}

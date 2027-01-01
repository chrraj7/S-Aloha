using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Features;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ChangeEnablement;
using Tafarina.Api.Modules.ComplianceAssessment;
using Tafarina.Api.Modules.IncidentManagement;
using Tafarina.Api.Modules.ProjectManagement;
using Tafarina.Api.Modules.ServiceConfigurationManagement;
using Tafarina.Api.Modules.ServiceRequestManagement;

namespace Tafarina.Api.Core.Pilotage;

/// <summary>
/// Tableau de bord du reporting, un point d'entrée par onglet (règles REP-xx,
/// docs/reference/reporting.md). Filtres globaux, communs aux onglets :
/// période (<c>from</c>, <c>to</c> ; 30 derniers jours par défaut) et service
/// affecté (<c>service</c>, incidents et problèmes : les autres flux n'ont pas
/// de service).
/// </summary>
[ApiController]
[Route("api/reports/dashboard")]
[Authorize(Policy = "User")]
[DashboardPeriod]
public class DashboardController(AppDbContext db, PerimeterAccess access, IFeatureGate features, Tafarina.Api.Core.Organisation.OrganisationClock clock) : ControllerBase
{
    private ReportScope _scope = null!;
    private IQueryable<T> In<T>(IQueryable<T> q) where T : Records.Record => _scope.In(q);

    public record Filters(DateTime From, DateTime To, string? Service);

    /// <summary>Période du filtre : des jours du calendrier, bornés à minuit heure de l'organisation (ORG-12).</summary>
    private Filters Read(DateTime? from, DateTime? to, string? service)
    {
        var last = (to?.Date ?? clock.Today).AddDays(1);                       // borne exclusive
        var first = from?.Date ?? last.AddDays(-30);
        return new Filters(clock.StartOfDayUtc(first), clock.StartOfDayUtc(last),
            string.IsNullOrWhiteSpace(service) ? null : service.Trim().ToLower());
    }

    /// <summary>
    /// Jours de la période, dans le calendrier de l'organisation (ORG-12) : un jour de changement d'heure dure
    /// 23 h ou 25 h ; avancer de 24 h en 24 h depuis minuit perdait le dernier jour de la période (#939).
    /// </summary>
    private List<(DateTime Start, DateTime End)> Days(Filters f)
    {
        var days = new List<(DateTime, DateTime)>();
        for (var d = clock.Local(f.From).Date; clock.StartOfDayUtc(d) < f.To; d = d.AddDays(1))
            days.Add((clock.StartOfDayUtc(d), clock.StartOfDayUtc(d.AddDays(1))));
        return days;
    }

    private static bool InService(string affected, Filters f) => f.Service is null || affected.Trim().ToLower() == f.Service;
    private static double? Pct(int part, int total) => total == 0 ? null : Math.Round(100.0 * part / total, 1);
    private static double? Avg(IEnumerable<double> v) { var l = v.ToList(); return l.Count == 0 ? null : Math.Round(l.Average(), 1); }
    private static readonly string[] OpenProjects = ["En cours", "Suspendu"];

    // #938 : un incident du catalogue se range sous le nom courant de son service ; le libellé recopié dans
    // l'incident garde l'ancien nom après un renommage et ne sert que hors catalogue.
    private Dictionary<int, string> _serviceNames = [];
    private string ServiceOf(Incident i) =>
        i.ServiceId is { } id && _serviceNames.TryGetValue(id, out var name) ? name : i.AffectedService;

    /// <summary>
    /// Incidents de la portée retenus par <paramref name="needed"/>, puis ceux du service filtré (#938). #956 : chaque onglet
    /// ne lit, en une fois et dans la base, que les incidents dont ses indicateurs ont besoin (ouverts, ou de la période),
    /// et seulement les colonnes qu'ils lisent — jamais les textes (description, résolution, motifs). Charger toute la
    /// table faisait passer l'API de 1,1 à 3,8 Go pour dix ouvertures simultanées sur 50 000 incidents.
    /// </summary>
    private async Task<List<Incident>> Incidents(Filters f, Expression<Func<Incident, bool>> needed)
    {
        _serviceNames = await db.Services.AsNoTracking().ToDictionaryAsync(s => s.Id, s => s.Title);
        var rows = await In(db.Incidents.AsNoTracking()).Where(needed).Select(i => new Incident
        {
            Id = i.Id, PerimeterId = i.PerimeterId, Reference = i.Reference, Title = i.Title, Status = i.Status, Priority = i.Priority,
            IsMajor = i.IsMajor, OwnerDisplayName = i.OwnerDisplayName, Category = i.Category, ServiceId = i.ServiceId,
            AffectedService = i.AffectedService, CreatedAt = i.CreatedAt, OccurredAt = i.OccurredAt, FirstResponseAt = i.FirstResponseAt,
            ResolvedAt = i.ResolvedAt, ResolutionDueAt = i.ResolutionDueAt, FirstContactResolution = i.FirstContactResolution,
            ReopenCount = i.ReopenCount,
        }).ToListAsync();
        return rows.Where(i => InService(ServiceOf(i), f)).ToList();
    }

    /// <summary>REP-05 : état des tolérances d'un projet (même calcul que sa synthèse, PRJ-31/32).</summary>
    private (string Time, string Cost) Tolerance(Project p)
    {
        var today = clock.Today;
        string time = p.TargetEndDate is null ? "Sans objet"
            : today <= p.TargetEndDate.Value.Date ? "Dans la cible"
            : p.ToleranceDays is { } d && today <= p.TargetEndDate.Value.Date.AddDays(d) ? "À surveiller" : "Hors tolérance";
        string cost = p.Budget is not { } b || p.ActualCost is not { } c ? "Sans objet"
            : c <= b ? "Dans la cible"
            : p.ToleranceCostPercent is { } t && c <= b * (1 + t / 100) ? "À surveiller" : "Hors tolérance";
        return (time, cost);
    }

    /// <summary>Onglet Synthèse globale (REP-01 à REP-06) et badges des onglets (REP-07).</summary>
    [HttpGet("overview")]
    public async Task<IActionResult> Overview([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? service,
        [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, service);
        var now = DateTime.UtcNow;
        // Ouverts (priorités, SLA dépassés), créés (courbe par jour) ou résolus (respect des SLA) sur la période.
        var incidents = await Incidents(f, i => !Incident.Done.Contains(i.Status)
            || (i.CreatedAt >= f.From && i.CreatedAt < f.To) || (i.ResolvedAt >= f.From && i.ResolvedAt < f.To));
        var open = incidents.Where(i => !Incident.Done.Contains(i.Status)).ToList();
        var problems = (await In(db.Problems.AsNoTracking()).ToListAsync()).Where(p => InService(p.AffectedService, f)).ToList();
        var requestsOverdue = (await In(db.ServiceRequests.AsNoTracking()).ToListAsync()).Count(r => r.IsOverdue(clock.Today, clock.StartOfDayUtc(clock.Today)) && InService(r.AffectedService, f));
        var changes = await In(db.Changes.AsNoTracking()).ToListAsync();
        var requests = await In(db.ServiceRequests.AsNoTracking()).Where(r => r.CreatedAt >= f.From && r.CreatedAt < f.To).ToListAsync();
        var projects = await In(db.Projects.AsNoTracking()).Where(p => OpenProjects.Contains(p.Status)).ToListAsync();

        // REP-01 : score de santé composé, formule affichée.
        var majorOpen = open.Count(i => i.IsMajor);
        var p1Open = open.Count(i => i.Priority == "P1" && !i.IsMajor);
        // INC-22, INC-24 : un incident En attente est « SLA suspendu », pas hors SLA.
        var breached = open.Count(i => i.ResolutionDueAt < now && i.Status != "En attente");
        var failed = changes.Count(c => c.Outcome == "Échoué" && c.ClosedAt >= f.From && c.ClosedAt < f.To);
        var outOfTolerance = projects.Count(p => Tolerance(p) is var t && (t.Time == "Hors tolérance" || t.Cost == "Hors tolérance"));
        var factors = new[]
        {
            new { Label = "Incidents majeurs ouverts", Count = majorOpen, Penalty = Math.Min(50, majorOpen * 25), Rule = "−25 chacun, 50 au plus" },
            new { Label = "Incidents P1 ouverts (non majeurs)", Count = p1Open, Penalty = Math.Min(30, p1Open * 10), Rule = "−10 chacun, 30 au plus" },
            new { Label = "Incidents ouverts hors SLA", Count = breached, Penalty = Math.Min(25, breached * 5), Rule = "−5 chacun, 25 au plus" },
            new { Label = "Changements en échec sur la période", Count = failed, Penalty = Math.Min(20, failed * 5), Rule = "−5 chacun, 20 au plus" },
            new { Label = "Projets hors tolérance", Count = outOfTolerance, Penalty = Math.Min(20, outOfTolerance * 10), Rule = "−10 chacun, 20 au plus" },
        };
        var score = Math.Max(0, 100 - factors.Sum(x => x.Penalty));

        // REP-02 : taux de résolution dans le SLA (INC-21), sur la période.
        var resolvedWithDue = incidents.Where(i => i.ResolvedAt >= f.From && i.ResolvedAt < f.To && i.ResolutionDueAt != null).ToList();
        // Semaine calendaire courante de l'organisation, du lundi au dimanche (ORG-12).
        var monday = clock.Today.AddDays(-(((int)clock.Today.DayOfWeek + 6) % 7));
        var (weekStart, weekEnd) = (clock.StartOfDayUtc(monday), clock.StartOfDayUtc(monday.AddDays(7)));
        var thisWeek = changes.Count(c => c.PlannedStart >= weekStart && c.PlannedStart < weekEnd && c.Status != "Rejeté");
        var atRisk = projects.Select(p => new { p, t = Tolerance(p) })
            .Where(x => x.t.Time != "Dans la cible" && x.t.Time != "Sans objet" || x.t.Cost != "Dans la cible" && x.t.Cost != "Sans objet")
            .Select(x => new { x.p.Id, x.p.Reference, x.p.Title, x.t.Time, x.t.Cost }).ToList();

        // REP-03 : volumétrie croisée, par jour.
        var days = Days(f);
        var volume = days.Select(d => new
        {
            Date = d.Start,
            Incidents = incidents.Count(i => i.CreatedAt >= d.Start && i.CreatedAt < d.End),
            Requests = requests.Count(r => r.CreatedAt >= d.Start && r.CreatedAt < d.End),
            // Mise en œuvre (début planifié) des changements autorisés : c'est elle qui peut provoquer des incidents.
            Changes = changes.Count(c => c.PlannedStart >= d.Start && c.PlannedStart < d.End && c.Status is "Planifié" or "Mis en œuvre" or "Clos"),
        });

        // REP-04 : matrice des priorités des flux ouverts.
        string Level(string p) => p switch { "P1" => "Critique", "P2" => "Élevée", "P3" => "Moyenne", _ => "Basse" };
        var openProblems = problems.Where(p => p.Status is not ("Résolu" or "Clos")).ToList();
        var matrix = new[] { "Critique", "Élevée", "Moyenne", "Basse" }.Select(level => new
        {
            Level = level,
            Incidents = open.Count(i => Level(i.Priority) == level),
            Problems = openProblems.Count(p => Level(p.Priority) == level),
        });

        var rcaPending = await RcaPendingCount(problems);
        var slaToReview = await In(db.Agreements).CountAsync(a => a.Status == "En vigueur" && a.ReviewDate < clock.Today);
        var configuration = await ConfigurationBadgeAsync(perimeter);
        return Ok(new
        {
            Period = new { f.From, To = f.To.AddDays(-1) },
            Health = new { Score = score, Level = score >= 80 ? "Bon" : score >= 50 ? "Dégradé" : "Critique", Factors = factors },
            Kpis = new
            {
                MajorIncidentsOpen = majorOpen,
                SlaRate = Pct(resolvedWithDue.Count(i => i.ResolvedAt <= i.ResolutionDueAt), resolvedWithDue.Count),
                SlaMeasured = resolvedWithDue.Count,
                ChangesThisWeek = thisWeek,
                ProjectsAtRisk = atRisk.Count,
            },
            ProjectsAtRisk = atRisk,
            Volume = volume,
            PriorityMatrix = matrix,
            // REP-07 : alertes portées par les onglets.
            Badges = new
            {
                Incidents = new { Count = majorOpen + breached, Tone = majorOpen > 0 ? "bad" : "wait" },
                Problems = new { Count = rcaPending, Tone = "wait" },
                ChangesProjects = new { Count = outOfTolerance + failed, Tone = outOfTolerance > 0 ? "bad" : "wait" },
                Requests = new { Count = requestsOverdue, Tone = "wait" },
                Compliance = new { Count = slaToReview, Tone = "wait" },
                Configuration = new { Count = configuration.Obsolete + configuration.Staging, Tone = configuration.Obsolete > 0 ? "bad" : "wait" },
            }
        });
    }

    /// <summary>REP-22 : problèmes en analyse dont une analyse conclut, sans cause racine validée.</summary>
    private async Task<int> RcaPendingCount(List<Modules.ProblemManagement.Problem> problems)
    {
        var ids = problems.Where(p => p.Status == "En analyse" && string.IsNullOrWhiteSpace(p.RootCause)).Select(p => p.Id).ToList();
        return await db.Analyses.Where(a => ids.Contains(a.ProblemId) && a.Conclusion != null && a.Conclusion != "")
            .Select(a => a.ProblemId).Distinct().CountAsync();
    }

    /// <summary>Onglet Incidents (REP-10 à REP-15).</summary>
    [HttpGet("incidents")]
    public async Task<IActionResult> IncidentsTab([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? service,
        [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, service);
        var now = DateTime.UtcNow;
        // Créés, résolus ou pris en charge sur la période, et ouverts (ancienneté, incidents à suivre).
        var all = await Incidents(f, i => !Incident.Done.Contains(i.Status) || (i.CreatedAt >= f.From && i.CreatedAt < f.To)
            || (i.ResolvedAt >= f.From && i.ResolvedAt < f.To) || (i.FirstResponseAt >= f.From && i.FirstResponseAt < f.To));
        var created = all.Where(i => i.CreatedAt >= f.From && i.CreatedAt < f.To).ToList();
        var resolved = all.Where(i => i.ResolvedAt >= f.From && i.ResolvedAt < f.To).ToList();
        var open = all.Where(i => !Incident.Done.Contains(i.Status)).ToList();
        var days = Days(f);
        string Sla(Incident i) => IncidentSla.State(i, now);   // INC-24
        return Ok(new
        {
            Kpis = new
            {
                MttrHours = Avg(resolved.Select(i => (i.ResolvedAt!.Value - i.CreatedAt).TotalHours)),           // REP-10
                MttdHours = Avg(created.Where(i => i.OccurredAt != null).Select(i => (i.CreatedAt - i.OccurredAt!.Value).TotalHours)), // REP-11, INC-27
                MttdMeasured = created.Count(i => i.OccurredAt != null),
                Fcr = Pct(resolved.Count(i => i.FirstContactResolution == true), resolved.Count(i => i.FirstContactResolution != null)), // REP-12, INC-23
                Resolved = resolved.Count,
                Open = open.Count,
                // INC-31 : délai moyen de prise en charge des incidents pris en charge sur la période.
                ResponseHours = Avg(all.Where(i => i.FirstResponseAt >= f.From && i.FirstResponseAt < f.To)
                    .Select(i => (i.FirstResponseAt!.Value - i.CreatedAt).TotalHours)),
                // INC-33 : part des incidents résolus sur la période qui ont été rouverts au moins une fois.
                ReopenRate = Pct(resolved.Count(i => i.ReopenCount > 0), resolved.Count),
            },
            // REP-13 : ancienneté du backlog ouvert.
            Backlog = new[]
            {
                new { Bucket = "< 24 h", Count = open.Count(i => now - i.CreatedAt < TimeSpan.FromHours(24)) },
                new { Bucket = "1 à 7 j", Count = open.Count(i => now - i.CreatedAt >= TimeSpan.FromHours(24) && now - i.CreatedAt < TimeSpan.FromDays(7)) },
                new { Bucket = "> 7 j", Count = open.Count(i => now - i.CreatedAt >= TimeSpan.FromDays(7)) },
            },
            // REP-14 : burn-up — cumul des créés et des résolus depuis le début de la période.
            BurnUp = days.Select(d => new
            {
                Date = d.Start,
                Created = created.Count(i => i.CreatedAt < d.End),
                Resolved = resolved.Count(i => i.ResolvedAt < d.End),
            }),
            ByCategory = created.GroupBy(i => i.Category == "" ? "Non catégorisé" : i.Category)
                .Select(g => new { Label = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count),
            ByService = created.GroupBy(i => ServiceOf(i) is "" ? "Non renseigné" : ServiceOf(i))
                .Select(g => new { Label = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count),
            // REP-15 : incidents à suivre — majeurs, et SLA en risque ou dépassé.
            Watch = open.Select(i => new { i, sla = Sla(i) }).Where(x => x.i.IsMajor || x.sla is "SLA en risque" or "SLA dépassé")
                .OrderByDescending(x => x.i.IsMajor).ThenBy(x => x.i.ResolutionDueAt)
                .Select(x => new
                {
                    x.i.Id, x.i.Reference, x.i.Title, x.i.Priority, x.i.IsMajor, x.i.Status, x.i.OwnerDisplayName,
                    x.i.ResolutionDueAt, Sla = x.sla, AffectedService = ServiceOf(x.i)
                }),
        });
    }

    /// <summary>Onglet Demandes (REP-60 à REP-64, indicateurs REQ-40 à REQ-43).</summary>
    [HttpGet("requests")]
    public async Task<IActionResult> RequestsTab([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? service,
        [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, service);
        bool Period(DateTime? d) => d >= f.From && d < f.To;
        var all = (await In(db.ServiceRequests.AsNoTracking()).ToListAsync()).Where(r => InService(r.AffectedService, f)).ToList();
        var items = await db.RequestCatalogItems.AsNoTracking().ToDictionaryAsync(i => i.Id, i => i.Name);
        string Item(ServiceRequest r) => r.CatalogItemId is { } id && items.TryGetValue(id, out var n) ? n : "Hors catalogue";
        var fulfilled = all.Where(r => Period(r.FulfilledAt)).ToList();
        var dated = fulfilled.Where(r => r.DueDate != null).ToList();
        // REQ-41 : une échéance saisie est un jour (ORG-11), tenu jusqu'à la fin de ce jour pour l'organisation ;
        // une échéance calculée reste un instant (#528).
        bool OnTime(ServiceRequest r) => ServiceRequest.IsDay(r.DueDate!.Value)
            ? r.FulfilledAt < clock.StartOfDayUtc(r.DueDate.Value.Date.AddDays(1))
            : r.FulfilledAt <= r.DueDate;
        // REQ-42 : décisions de la période ; un modèle pré-approuvé ne compte pas. Rejetée est définitive : sa date est la dernière modification.
        var approved = all.Where(r => Period(r.ApprovedAt) && r.ApprovedBy != "Modèle pré-approuvé").ToList();
        var rejected = all.Where(r => r.Status == "Rejetée" && Period(r.UpdatedAt)).ToList();
        var rated = all.Where(r => Period(r.SatisfactionAt) && r.SatisfactionScore != null).ToList();
        var overdue = all.Where(r => r.IsOverdue(clock.Today, clock.StartOfDayUtc(clock.Today))).ToList();
        return Ok(new
        {
            Kpis = new
            {
                FulfillmentHours = Avg(fulfilled.Select(r => (r.FulfilledAt!.Value - r.CreatedAt).TotalHours)),   // REQ-40
                Fulfilled = fulfilled.Count,
                OnTime = Pct(dated.Count(OnTime), dated.Count),                                                 // REQ-41
                Dated = dated.Count,
                ApprovalRate = Pct(approved.Count, approved.Count + rejected.Count),                             // REQ-42
                Decisions = approved.Count + rejected.Count,
                Satisfaction = Avg(rated.Select(r => (double)r.SatisfactionScore!.Value)),                      // REQ-43
                Ratings = rated.Count,
                Open = all.Count(r => !ServiceRequest.Done.Contains(r.Status)),
                Overdue = overdue.Count,
            },
            // REP-61 : par modèle du catalogue.
            ByItem = all.Where(r => Period(r.CreatedAt) || Period(r.FulfilledAt) || approved.Contains(r) || rejected.Contains(r) || rated.Contains(r))
                .GroupBy(Item).OrderBy(g => g.Key).Select(g => new
                {
                    Item = g.Key,
                    Created = g.Count(r => Period(r.CreatedAt)),
                    FulfillmentHours = Avg(g.Where(fulfilled.Contains).Select(r => (r.FulfilledAt!.Value - r.CreatedAt).TotalHours)),
                    OnTime = Pct(g.Count(r => dated.Contains(r) && OnTime(r)), g.Count(dated.Contains)),
                    ApprovalRate = Pct(g.Count(approved.Contains), g.Count(r => approved.Contains(r) || rejected.Contains(r))),
                    Satisfaction = Avg(g.Where(rated.Contains).Select(r => (double)r.SatisfactionScore!.Value)),
                }),
            // REP-62 : répartition des notes.
            Scores = Enumerable.Range(1, 5).Select(n => new { Score = n, Count = rated.Count(r => r.SatisfactionScore == n) }),
            // REP-63 : demandes en retard (REQ-30), de la plus ancienne échéance à la plus récente.
            Watch = overdue.OrderBy(r => r.DueDate).Take(25)
                .Select(r => new { r.Id, r.Reference, r.Title, r.Status, r.OwnerDisplayName, r.DueDate, Item = Item(r) }),
        });
    }

    /// <summary>Onglet Problèmes (REP-20 à REP-25).</summary>
    [HttpGet("problems")]
    public async Task<IActionResult> ProblemsTab([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? service,
        [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, service);
        var today = clock.Today;
        var problems = (await In(db.Problems.AsNoTracking()).ToListAsync()).Where(p => InService(p.AffectedService, f)).ToList();
        var ids = problems.Select(p => p.Id).ToHashSet();
        var links = await db.ItemLinks.AsNoTracking()
            .Where(l => (l.FromType == "problem" && l.ToType == "incident") || (l.FromType == "incident" && l.ToType == "problem")).ToListAsync();
        int IncidentsOf(int pid) => links.Count(l => (l.FromType == "problem" && l.FromId == pid) || (l.ToType == "problem" && l.ToId == pid));
        var changeLinked = (await db.ItemLinks.AsNoTracking()
            .Where(l => (l.FromType == "problem" && l.ToType == "change") || (l.FromType == "change" && l.ToType == "problem")).ToListAsync())
            .Select(l => l.FromType == "problem" ? l.FromId : l.ToId).ToHashSet();
        var actions = (await db.Actions.AsNoTracking().Include(a => a.Raci).Include(a => a.Problem).ToListAsync())
            .Where(a => ids.Contains(a.ProblemId)).ToList();
        var openActions = actions.Where(a => a.Status is not ("Terminée" or "Annulée")).ToList();
        var open = problems.Where(p => p.Status is not ("Résolu" or "Clos")).ToList();
        bool FixPlanned(Modules.ProblemManagement.Problem p) => openActions.Any(a => a.ProblemId == p.Id) || changeLinked.Contains(p.Id);

        return Ok(new
        {
            Kpis = new
            {
                Open = open.Count,
                KnownErrors = problems.Count(p => p.Status == "Erreur connue"),                                     // REP-20
                IncidentsPerProblem = problems.Count == 0 ? (double?)null : Math.Round(problems.Average(p => (double)IncidentsOf(p.Id)), 1), // REP-21
                RcaPending = await RcaPendingCount(problems),                                                       // REP-22
                // PRB-33 : problèmes Résolu ou Clos dont la cause racine est renseignée.
                RootCauseRate = Pct(problems.Count(p => p.Status is "Résolu" or "Clos" && !string.IsNullOrWhiteSpace(p.RootCause)),
                    problems.Count(p => p.Status is "Résolu" or "Clos")),
                // PRB-35 : problèmes résolus ou clos qui ont reçu un nouvel incident sur la période (PRB-23).
                Recurrences = (await db.Notifications.AsNoTracking()
                        .Where(n => n.TargetType == "problem" && n.Event.StartsWith("Récurrence après correctif") && n.CreatedAt >= f.From && n.CreatedAt < f.To)
                        .Select(n => n.TargetId).Distinct().ToListAsync()).Count(ids.Contains),
            },
            // PRB-34 : problèmes qui regroupent le plus d'incidents.
            TopProblems = problems.Select(p => new { p.Id, p.Reference, p.Title, p.Status, Incidents = IncidentsOf(p.Id) })
                .Where(x => x.Incidents > 0).OrderByDescending(x => x.Incidents).Take(5),
            // REP-23 : services qui génèrent le plus de problèmes, et les incidents qui leur sont liés.
            TopServices = problems.Where(p => p.AffectedService != "").GroupBy(p => p.AffectedService)
                .Select(g => new { Label = g.Key, Count = g.Count(), Incidents = g.Sum(p => IncidentsOf(p.Id)) })
                .OrderByDescending(x => x.Count).ThenByDescending(x => x.Incidents).Take(5),
            // REP-24 : entonnoir — où en sont les problèmes (statut courant, correctif planifié = action ou changement).
            Funnel = new[]
            {
                new { Stage = "Identifié", Count = problems.Count(p => p.Status == "Nouveau") },
                new { Stage = "RCA en cours", Count = problems.Count(p => p.Status == "En analyse") },
                new { Stage = "Contournement trouvé", Count = problems.Count(p => p.Status == "Erreur connue" && !FixPlanned(p)) },
                new { Stage = "Correctif planifié", Count = open.Count(p => p.Status != "Nouveau" && FixPlanned(p)) },
                new { Stage = "Clôturé", Count = problems.Count(p => p.Status is "Résolu" or "Clos") },
            },
            // REP-25 : actions correctives.
            Actions = new
            {
                Open = openActions.Count,
                Overdue = openActions.Count(a => a.DueDate < today),
                Done = actions.Count(a => a.CompletedAt >= f.From && a.CompletedAt < f.To),
                OverdueList = openActions.Where(a => a.DueDate < today).OrderBy(a => a.DueDate).Select(a => new
                {
                    a.Id, a.Title, a.DueDate, Problem = new { a.Problem!.Id, a.Problem.Reference },
                    Responsibles = a.Raci.Where(r => r.Role == "R").Select(r => r.AssigneeDisplayName)
                }),
            }
        });
    }

    /// <summary>Onglet Changements & projets (REP-30 à REP-34).</summary>
    [HttpGet("changes-projects")]
    public async Task<IActionResult> ChangesProjects([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, null);
        var today = clock.Today;
        var changes = await In(db.Changes.AsNoTracking()).ToListAsync();
        var period = changes.Where(c => c.CreatedAt >= f.From && c.CreatedAt < f.To).ToList();
        var outcomes = changes.Where(c => c.Outcome != null && c.ClosedAt >= f.From && c.ClosedAt < f.To).ToList();
        // CHG-33 : changements mis en œuvre sur la période suivis, dans les 7 jours, d'un incident qui leur est relié.
        var implemented = changes.Where(c => c.ImplementedAt >= f.From && c.ImplementedAt < f.To).ToList();
        var implementedIds = implemented.Select(c => c.Id).ToList();
        var incidentLinks = await db.ItemLinks.AsNoTracking()
            .Where(l => (l.FromType == "change" && l.ToType == "incident" && implementedIds.Contains(l.FromId))
                        || (l.ToType == "change" && l.FromType == "incident" && implementedIds.Contains(l.ToId)))
            .Select(l => l.FromType == "change" ? new { Change = l.FromId, Incident = l.ToId } : new { Change = l.ToId, Incident = l.FromId }).ToListAsync();
        var incidentIds = incidentLinks.Select(l => l.Incident).Distinct().ToList();
        var incidentDates = await db.Incidents.AsNoTracking().Where(i => incidentIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.CreatedAt);
        var causedIncident = implemented.Where(c => incidentLinks.Any(l => l.Change == c.Id && incidentDates.TryGetValue(l.Incident, out var at)
            && at >= c.ImplementedAt && at < c.ImplementedAt!.Value.AddDays(7))).ToList();
        // CHG-35 : mis en œuvre dans le créneau planifié (dates réelles comprises entre les dates planifiées).
        var slotted = implemented.Where(c => c.PlannedStart != null && c.PlannedEnd != null && c.ActualStart != null && c.ActualEnd != null).ToList();
        var projects = await In(db.Projects.AsNoTracking()).Where(p => OpenProjects.Contains(p.Status)).ToListAsync();
        var pids = projects.Select(p => p.Id).ToList();
        var items = await db.WorkItems.AsNoTracking().Where(w => pids.Contains(w.ProjectId)).ToListAsync();
        var phases = await db.ProjectPhases.AsNoTracking().Where(w => pids.Contains(w.ProjectId)).ToListAsync();
        var deliverables = await db.Deliverables.AsNoTracking().Where(w => pids.Contains(w.ProjectId)).ToListAsync();
        var risks = await db.ProjectRisks.AsNoTracking().Where(r => pids.Contains(r.ProjectId) && r.Status == "Ouvert").ToListAsync();

        // REP-32 : avancement d'un projet, selon ses composants — points terminés,
        // sinon phases ou étapes terminées, sinon livrables validés.
        double? Progress(Project p)
        {
            var pts = items.Where(w => w.ProjectId == p.Id).Sum(w => w.Points ?? 0);
            if (pts > 0) return 100.0 * items.Where(w => w.ProjectId == p.Id && w.Status == "Terminé").Sum(w => w.Points ?? 0) / pts;
            var ph = phases.Where(x => x.ProjectId == p.Id).ToList();
            if (ph.Count > 0) return 100.0 * ph.Count(x => x.Status == "Terminée") / ph.Count;
            var dl = deliverables.Where(x => x.ProjectId == p.Id).ToList();
            return dl.Count > 0 ? 100.0 * dl.Count(x => x.Status == "Validé") / dl.Count : null;
        }
        var progress = projects.Select(p => new
        {
            p.Id, p.Reference, p.Title, p.Method, p.Status, Progress = Progress(p) is { } v ? Math.Round(v) : (double?)null,
            // Objet nommé : un tuple se sérialise vide en JSON.
            Tolerance = Tolerance(p) is var t ? new { t.Time, t.Cost } : null
        }).ToList();

        return Ok(new
        {
            Kpis = new
            {
                SuccessRate = Pct(outcomes.Count(c => c.Outcome == "Réussi"), outcomes.Count),                       // REP-30
                Implemented = outcomes.Count,
                ByType = Change.Types.Select(t => new { Type = t, Count = period.Count(c => c.ChangeType == t) }),     // REP-31
                // CHG-32 : part des changements urgents, sur la période et mois par mois.
                UrgentShare = Pct(period.Count(c => c.ChangeType == "Urgent"), period.Count),
                UrgentByMonth = period.GroupBy(c => clock.Local(c.CreatedAt) is var l ? new DateTime(l.Year, l.Month, 1) : default).OrderBy(g => g.Key)
                    .Select(g => new
                    {
                        Month = g.Key.ToString("yyyy-MM"), Urgent = g.Count(c => c.ChangeType == "Urgent"), Total = g.Count(),
                        Percent = Pct(g.Count(c => c.ChangeType == "Urgent"), g.Count())
                    }),
                IncidentAfterChange = Pct(causedIncident.Count, implemented.Count),                                   // CHG-33
                IncidentAfterChangeCount = causedIncident.Count,
                // CHG-34 : délai moyen d'autorisation des changements Normal et Urgent autorisés sur la période.
                AuthorizationHours = Avg(changes.Where(c => c.ChangeType != "Standard" && c.AuthorizedAt >= f.From && c.AuthorizedAt < f.To)
                    .Select(c => (c.AuthorizedAt!.Value - c.CreatedAt).TotalHours)),
                SlotRespect = Pct(slotted.Count(c => c.ActualStart >= c.PlannedStart && c.ActualEnd <= c.PlannedEnd), slotted.Count),  // CHG-35
                SlotMeasured = slotted.Count,
                ProjectsProgress = Avg(progress.Where(p => p.Progress != null).Select(p => p.Progress!.Value)),       // REP-32
                ActiveProjects = projects.Count,
            },
            Projects = progress,
            // REP-33 : calendrier des 30 prochains jours.
            Upcoming = changes.Where(c => c.PlannedStart >= today && c.PlannedStart < today.AddDays(30)
                                          && c.Status is not ("Rejeté" or "Clos"))
                .OrderBy(c => c.PlannedStart)
                .Select(c => new { c.Id, c.Reference, c.Title, c.ChangeType, c.Risk, c.Status, c.PlannedStart, c.PlannedEnd }),
            // REP-34 : matrice des risques projets ouverts (probabilité × impact).
            RiskMatrix = risks.GroupBy(r => new { r.Probability, r.Impact })
                .Select(g => new
                {
                    g.Key.Probability, g.Key.Impact, Count = g.Count(),
                    Risks = g.Select(r => new { r.Title, Project = projects.First(p => p.Id == r.ProjectId).Reference })
                }),
        });
    }

    /// <summary>Onglet Conformité & métriques (REP-40 à REP-43).</summary>
    [HttpGet("compliance")]
    public async Task<IActionResult> Compliance([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? service,
        [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, service);
        var today = clock.Today;

        // REP-40 : dernière évaluation NIS 2 validée — score, maturité, piliers (NIS-10 à NIS-12).
        var last = await In(db.Assessments.AsNoTracking()).Where(a => a.Status == "Validée")
            .OrderByDescending(a => a.ValidatedAt).FirstOrDefaultAsync();
        object? nis2 = null;
        if (last is not null)
        {
            // NIS-18 : les exigences figées à la validation, pas celles du référentiel en vigueur.
            var reqs = await AssessmentReferential.RequirementsAsync(db, last);
            var resp = await db.AssessmentResponses.AsNoTracking().Where(r => r.AssessmentId == last.Id).ToDictionaryAsync(r => r.RequirementId);
            int? ScoreOf(EvaluatedRequirement r) => resp.TryGetValue(r.Id, out var x) && !x.NotApplicable ? x.Score : null;
            var percent = Scoring.Percent(reqs.Select(ScoreOf));
            var maturity = Scoring.MaturityFor(percent, reqs.Select(r => (r.Level, ScoreOf(r), resp.TryGetValue(r.Id, out var x) && x.NotApplicable)));
            var linkedIds = await db.ItemLinks.Where(l => l.FromType == "assessment" && l.FromId == last.Id && l.ToType == "improvement").Select(l => l.ToId).ToListAsync();
            var improvements = linkedIds.Count;
            // NIS-31 : écarts traités — exigences en écart dotées d'une amélioration reliée (titre « NIS 2 code — », NIS-12).
            var titles = await db.Improvements.AsNoTracking().Where(i => linkedIds.Contains(i.Id)).Select(i => i.Title).ToListAsync();
            var gaps = reqs.Where(r => ScoreOf(r) is < Scoring.Max).ToList();
            var treated = gaps.Count(r => titles.Any(t => t.StartsWith($"NIS 2 {r.Code} — ")));
            // NIS-30 : évolution depuis l'évaluation validée précédente du même périmètre.
            var previous = await In(db.Assessments.AsNoTracking())
                .Where(a => a.Status == "Validée" && a.PerimeterId == last.PerimeterId && a.Id != last.Id && a.ValidatedAt < last.ValidatedAt)
                .OrderByDescending(a => a.ValidatedAt).FirstOrDefaultAsync();
            double? previousPercent = null;
            if (previous is not null)
            {
                var prevReqs = await AssessmentReferential.RequirementsAsync(db, previous);
                var prevResp = await db.AssessmentResponses.AsNoTracking().Where(r => r.AssessmentId == previous.Id).ToDictionaryAsync(r => r.RequirementId);
                previousPercent = Scoring.Percent(prevReqs.Select(r => prevResp.TryGetValue(r.Id, out var x) && !x.NotApplicable ? x.Score : null));
            }
            nis2 = new
            {
                last.Id, last.Reference, last.Title, last.ValidatedAt, Percent = percent,
                // NIS-28 : par niveaux si toutes les exigences évaluées en ont un (figés à la validation), sinon par seuils.
                maturity.Maturity, MaturityRule = maturity.Rule,
                Pillars = reqs.GroupBy(r => r.Pillar).Select(g => new { Pillar = g.Key, Percent = Scoring.Percent(g.Select(ScoreOf)) }),
                Gaps = gaps.Count,
                Improvements = improvements,
                GapsTreated = treated,
                GapsTreatedRate = Pct(treated, gaps.Count),
                Previous = previous is null ? null : new { previous.Id, previous.Reference, previous.ValidatedAt, Percent = previousPercent },
                Delta = percent is { } p && previousPercent is { } pp ? Math.Round(p - pp, 1) : (double?)null,
            };
        }

        // REP-41 : respect des SLA par service (incidents résolus sur la période, INC-21). Une seule lecture des résolus de
        // la période, reprise plus bas pour KB-32 (#956).
        var resolvedInPeriod = await Incidents(f, i => i.ResolvedAt >= f.From && i.ResolvedAt < f.To);
        var incidents = resolvedInPeriod.Where(i => i.ResolutionDueAt != null).ToList();
        var sla = incidents.GroupBy(ServiceOf).Select(g => new
        {
            Service = g.Key, Resolved = g.Count(), WithinSla = g.Count(i => i.ResolvedAt <= i.ResolutionDueAt),
            Rate = Pct(g.Count(i => i.ResolvedAt <= i.ResolutionDueAt), g.Count())
        }).OrderBy(x => x.Rate);
        var toReview = await In(db.Agreements.AsNoTracking()).Include(a => a.Service)
            .Where(a => a.Status == "En vigueur" && a.ReviewDate < today)
            .Select(a => new { a.Id, a.Reference, a.Title, Service = a.Service!.Title, a.ReviewDate }).ToListAsync();

        // REP-42 : amélioration continue ; REP-43 : connaissances.
        var improvementsAll = await In(db.Improvements.AsNoTracking()).ToListAsync();
        var articles = await In(db.KnowledgeArticles.AsNoTracking()).ToListAsync();
        // REP-44, DRG-20 : déclarations des incidents dont la prise de connaissance tombe dans la
        // période — en cours, et respect des délais : envois faits avant leur échéance / envois, par étape.
        var declarations = await In(db.RegulatoryNotifications.AsNoTracking()).Where(d => d.AwareAt >= f.From && d.AwareAt < f.To).ToListAsync();
        var regulatory = Modules.RegulatoryNotifications.RegulatoryNotification.Regimes.Select(regime =>
        {
            var list = declarations.Where(d => d.Regime == regime).ToList();
            var steps = new List<(string Step, DateTime? Due, DateTime? Sent)>();
            foreach (var d in list)
            {
                if (regime == Modules.RegulatoryNotifications.RegulatoryNotification.Nis2) steps.Add(("Alerte précoce", d.EarlyWarningDueAt, d.EarlyWarningSentAt));
                steps.Add(("Notification", d.NotificationDueAt, d.NotificationSentAt));
                if (regime == Modules.RegulatoryNotifications.RegulatoryNotification.Nis2) steps.Add(("Rapport final", d.FinalReportDueAt, d.FinalReportSentAt));
            }
            return new
            {
                Regime = regime,
                Total = list.Count,
                Declared = list.Count(d => d.NotificationSentAt != null),   // DRG-22
                InProgress = list.Count(d => !Modules.RegulatoryNotifications.RegulatoryNotification.Done.Contains(d.Status)),
                NotRequired = list.Count(d => d.Status == Modules.RegulatoryNotifications.RegulatoryNotification.NotRequired),
                Steps = steps.Where(s => s.Sent is not null).GroupBy(s => s.Step).Select(g => new
                {
                    Step = g.Key, Sent = g.Count(), OnTime = g.Count(s => s.Sent <= s.Due),
                    Percent = (int)Math.Round(100.0 * g.Count(s => s.Sent <= s.Due) / g.Count())
                }).ToList(),
            };
        }).ToList();

        // DRG-21 : délai moyen entre la prise de connaissance et la qualification de l'incident (INC-41).
        var declaredIncidents = declarations.Select(d => d.IncidentId).Distinct().ToList();
        var qualified = await db.Incidents.AsNoTracking().Where(i => declaredIncidents.Contains(i.Id) && i.QualifiedAt != null)
            .Select(i => new { i.Id, QualifiedAt = i.QualifiedAt!.Value }).ToDictionaryAsync(i => i.Id, i => i.QualifiedAt);
        var qualificationHours = Avg(declarations.GroupBy(d => d.IncidentId).Where(g => qualified.ContainsKey(g.Key))
            .Select(g => Math.Max(0, (qualified[g.Key] - g.Min(d => d.AwareAt)).TotalHours)));

        // SLM-31 : disponibilité mesurée de la période, SLA En vigueur dotés d'une cible (SLM-21).
        var now = DateTime.UtcNow;
        var availability = new List<object>();
        foreach (var a in await In(db.Agreements.AsNoTracking()).Include(x => x.Service)
                     .Where(x => x.Status == "En vigueur" && x.AvailabilityTarget != null).ToListAsync())
        {
            if (f.Service is not null && (a.Service?.Title ?? "").Trim().ToLower() != f.Service) continue;
            if (await Core.Itil.SlaCompliance.AvailabilityAsync(db, a, f.From, f.To < now ? f.To : now) is { } m)
                availability.Add(new { a.Id, a.Reference, a.Title, Service = a.Service?.Title, m.Percent, m.Target, m.Met, m.DowntimeHours, m.MajorIncidents });
        }

        // KB-30 à KB-32 : articles les plus utilisés, à jour, incidents résolus avec un article.
        var articleIds = articles.Select(a => a.Id).ToHashSet();
        var usage = (await db.ItemLinks.AsNoTracking()
                .Where(l => (l.FromType == "article" && (l.ToType == "incident" || l.ToType == "request")) || (l.ToType == "article" && (l.FromType == "incident" || l.FromType == "request")))
                .Select(l => l.FromType == "article" ? l.FromId : l.ToId).ToListAsync())
            .Where(articleIds.Contains).GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        var resolvedPeriod = resolvedInPeriod.Select(i => i.Id).ToList();
        var withArticle = (await db.ItemLinks.AsNoTracking()
                .Where(l => (l.FromType == "incident" && l.ToType == "article" && resolvedPeriod.Contains(l.FromId)) || (l.ToType == "incident" && l.FromType == "article" && resolvedPeriod.Contains(l.ToId)))
                .Select(l => l.FromType == "incident" ? l.FromId : l.ToId).ToListAsync()).Distinct().Count();

        return Ok(new
        {
            Nis2 = nis2,
            Regulatory = regulatory,
            QualificationHours = qualificationHours,
            Availability = availability,
            // Évaluations non validées : signalées, sans score (seul un score validé engage).
            Nis2Pending = await In(db.Assessments.AsNoTracking()).Where(a => a.Status != "Validée")
                .OrderByDescending(a => a.CreatedAt).Select(a => new { a.Id, a.Reference, a.Title, a.Status }).ToListAsync(),
            Sla = new { ByService = sla, ToReview = toReview },
            Improvements = new
            {
                ByStatus = Modules.ContinualImprovement.Improvement.Statuses.Select(s => new { Status = s, Count = improvementsAll.Count(i => i.Status == s) }),
                Completed = improvementsAll.Count(i => i.CompletedAt >= f.From && i.CompletedAt < f.To),
                // CSI-30 : réalisées sur la période, par source ; CSI-31 : délai moyen de réalisation (jours) ; CSI-32 : taux d'abandon.
                CompletedBySource = improvementsAll.Where(i => i.CompletedAt >= f.From && i.CompletedAt < f.To).GroupBy(i => i.Source)
                    .Select(g => new { Label = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count),
                CompletionDays = Avg(improvementsAll.Where(i => i.CompletedAt >= f.From && i.CompletedAt < f.To && i.ValidatedAt != null)
                    .Select(i => (i.CompletedAt!.Value - i.ValidatedAt!.Value).TotalDays)),
                AbandonRate = Pct(improvementsAll.Count(i => i.Status == "Abandonnée"), improvementsAll.Count(i => i.Status is "Réalisée" or "Abandonnée")),
            },
            Knowledge = new
            {
                Published = articles.Count(a => a.Status == "Publié"),
                Drafts = articles.Count(a => a.Status == "Brouillon"),
                ReviewOverdue = articles.Count(a => a.Status == "Publié" && a.ReviewDate < today),
                PublishedInPeriod = articles.Count(a => a.PublishedAt >= f.From && a.PublishedAt < f.To),
                UpToDate = Pct(articles.Count(a => a.Status == "Publié" && !(a.ReviewDate < today)), articles.Count(a => a.Status == "Publié")),   // KB-31
                IncidentsWithArticle = Pct(withArticle, resolvedPeriod.Count),                                                                   // KB-32
                TopUsed = articles.Where(a => usage.ContainsKey(a.Id)).OrderByDescending(a => usage[a.Id]).Take(10)                              // KB-30
                    .Select(a => new { a.Id, a.Reference, a.Title, a.Status, Uses = usage[a.Id] }),
            },
        });
    }

    /// <summary>
    /// REP-70 : onglet Fonctionnalités assistées, pour les gestionnaires (403 sinon) — la qualité des suggestions du tri
    /// assisté par champ (TRI-15), des propositions de la CMDB assistée par tâche (CMA-13) et des brouillons de la rédaction
    /// assistée par tâche (RED-11), créés sur la période,
    /// dans les périmètres gérés (tous pour l'Admin ; <c>perimeter</c> en retient un). Une fonctionnalité coupée : null.
    /// </summary>
    [HttpGet("assisted")]
    public async Task<IActionResult> AssistedTab([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? perimeter)
    {
        var managed = await ManagedAsync(perimeter);
        if (managed is { Count: 0 }) return Forbid();
        var f = Read(from, to, null);
        var ct = HttpContext.RequestAborted;
        var enabled = await features.EnabledAsync(ct);
        IQueryable<Proposal> Of(string feature) => db.Proposals.AsNoTracking()
            .Where(p => p.Feature == feature && p.CreatedAt >= f.From && p.CreatedAt < f.To && (managed == null || managed.Contains(p.PerimeterId)));

        object? triage = null, cmdb = null, drafting = null;
        if (enabled.Contains(FeatureCatalog.AssistedTriage))
        {
            var rows = await Of(FeatureCatalog.AssistedTriage).Where(p => p.TargetType == "incident")
                .Select(p => new TriageMeasure.Row(p.Field, p.Status, p.TargetId, p.CreatedAt)).ToListAsync(ct);
            triage = new { Fields = TriageMeasure.Fields(rows, await TriageMeasure.StillNewAsync(db, rows)) };
        }
        if (enabled.Contains(FeatureCatalog.AssistedCmdb))
        {
            var rows = await Of(FeatureCatalog.AssistedCmdb).Select(p => new { p.TargetType, p.Field, p.Status }).ToListAsync(ct);
            cmdb = new { Tasks = AssistedCmdbMetricsController.Tasks(rows.Select(p => (p.TargetType, p.Field, p.Status))) };
        }
        if (enabled.Contains(FeatureCatalog.AssistedDrafting))
        {
            // RED-11 : les décisions des brouillons de la période, dans les périmètres gérés (comme CMA-13).
            var rows = await Of(FeatureCatalog.AssistedDrafting).Select(p => new { p.TargetType, p.Field, p.Status }).ToListAsync(ct);
            drafting = new { Tasks = AssistedDraftingMeasure.Tasks(rows.Select(p => (p.TargetType, p.Field, p.Status))) };
        }
        return Ok(new { Triage = triage, Cmdb = cmdb, Drafting = drafting });
    }

    /// <summary>Périmètres dont l'utilisateur est gestionnaire (sas de staging, PER-06) : null = tous.</summary>
    /// <summary>
    /// Onglet Continuité (SCM-33), gestionnaires seulement (PER-09), sur leurs périmètres ou celui qu'ils nomment : les
    /// indicateurs de la gestion de la continuité des services. La période compte en jours du calendrier, par date de
    /// réalisation des exercices.
    /// </summary>
    [HttpGet("continuity")]
    public async Task<IActionResult> ContinuityTab([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? perimeter)
    {
        var managed = await ManagedAsync(perimeter);
        if (managed is { Count: 0 }) return Forbid();
        var last = (to?.Date ?? clock.Today).AddDays(1);
        var first = from?.Date ?? last.AddDays(-30);
        return Ok(await Modules.ServiceContinuityManagement.ContinuityIndicators.ComputeAsync(db, await access.GetAsync(), managed,
            DateTime.SpecifyKind(first, DateTimeKind.Utc), DateTime.SpecifyKind(last, DateTimeKind.Utc), clock.Today, clock.Zone));
    }

    private async Task<List<int>?> ManagedAsync(int? perimeter)
    {
        var scope = await access.GetAsync();
        if (scope.Global && perimeter is null) return null;
        return (perimeter is { } only ? (scope.ManagerOn(only) ? [only] : []) : scope.ManagedIds).ToList();
    }

    private IQueryable<DiscoveredAsset> Staged(List<int>? managed) =>
        managed is null ? db.DiscoveredAssets.AsNoTracking() : db.DiscoveredAssets.AsNoTracking().Where(a => managed.Contains(a.PerimeterId));

    /// <summary>REP-07 : badge de l'onglet Configuration — CI en fin de support dépassée, actifs du sas à traiter (gestionnaires).</summary>
    private async Task<(int Obsolete, int Staging)> ConfigurationBadgeAsync(int? perimeter)
    {
        var today = clock.Today;
        var rules = await db.EndOfLifeRules.AsNoTracking().ToListAsync();
        var types = ConfigurationItem.HardwareTypes;
        var hardware = await In(db.ConfigurationItems.AsNoTracking()).Where(c => c.Status != "Retiré" && types.Contains(c.CiType)).ToListAsync();
        var obsolete = hardware.Count(c => Obsolescence.Of(c, rules, today).State == Obsolescence.Passed);
        var managed = await ManagedAsync(perimeter);
        var staging = managed is { Count: 0 } ? 0 : await Staged(managed).CountAsync(a => DiscoveredAsset.Open.Contains(a.Status));
        return (obsolete, staging);
    }

    /// <summary>
    /// Onglet Configuration et inventaire (REP-50 à REP-53) : état de la CMDB à date ; les
    /// découvertes de la période et le sas de staging pour les gestionnaires.
    /// </summary>
    [HttpGet("configuration")]
    public async Task<IActionResult> ConfigurationTab([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? service,
        [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, service);
        var today = clock.Today;
        var cis = await In(db.ConfigurationItems.AsNoTracking()).Where(c => c.Status != "Retiré").ToListAsync();
        var rules = await db.EndOfLifeRules.AsNoTracking().ToListAsync();
        static IEnumerable<object> Bars(IEnumerable<string> keys, IEnumerable<string> order) =>
            keys.GroupBy(k => k).OrderBy(g => order.ToList().IndexOf(g.Key)).Select(g => new { Label = g.Key, Count = g.Count() });

        // REP-51 : couverture du portefeuille applicatif (CFG-35).
        var apps = cis.Where(c => c.CiType == "Application").ToList();
        var governed = apps.Count(a => a.AppCode != null && a.BusinessUnit != null && a.BusinessOwnerId != null && a.TechnicalOwnerId != null && a.Criticality != null);
        // REP-52 : obsolescence des actifs matériels (CFG-38, CFG-47).
        var hardware = cis.Where(c => ConfigurationItem.HardwareTypes.Contains(c.CiType))
            .Select(c => new { Ci = c, Support = Obsolescence.Of(c, rules, today) }).ToList();
        var obsolete = hardware.Where(h => h.Support.State is Obsolescence.Passed or Obsolescence.Near).OrderBy(h => h.Support.Date).Take(25)
            .Select(h => new { h.Ci.Id, h.Ci.Reference, h.Ci.Title, h.Ci.CiType, h.Support.State, h.Support.Date, h.Support.Source }).ToList();

        // REP-53 : sas de staging et découvertes de la période (CFG-36, CFG-37), gestionnaires seulement.
        object? staging = null;
        var managed = await ManagedAsync(perimeter);
        if (managed is not { Count: 0 })
        {
            var assets = await Staged(managed).ToListAsync();
            var days = Days(f);
            staging = new
            {
                ToReconcile = assets.Count(a => a.Status == DiscoveredAsset.ToReconcile),
                Conflicts = assets.Count(a => a.Status == DiscoveredAsset.InConflict),
                Unknown = assets.Count(a => a.Unknown),
                Reconciled = assets.Count(a => a.Status == DiscoveredAsset.Reconciled),
                Discovered = days.Select(d => new
                {
                    Date = d.Start,
                    Discovered = assets.Count(a => a.FirstSeenAt >= d.Start && a.FirstSeenAt < d.End),
                    Reconciled = assets.Count(a => a.ReconciledAt >= d.Start && a.ReconciledAt < d.End),
                }),
                BySource = assets.SelectMany(a => a.Sources.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    .GroupBy(s => s).OrderByDescending(g => g.Count()).Select(g => new { Label = g.Key, Count = g.Count() }),
                UnknownAssets = assets.Where(a => a.Unknown).OrderByDescending(a => a.FirstSeenAt).Take(25)
                    .Select(a => new { a.Id, a.IpAddress, a.Hostname, a.DetectedType, a.Sources, a.FirstSeenAt }),
            };
        }

        // CAR-20 : indicateurs de la résilience des périmètres gérés (gestionnaires seulement, comme la découverte).
        object? resilience = null;
        if (managed is not { Count: 0 })
        {
            var rscope = managed is null ? new PerimeterScope(true, new Dictionary<int, string>())
                : new PerimeterScope(false, managed.ToDictionary(id => id, _ => "Manager"));
            var r = await Resilience.IndicatorsAsync(db, rscope, today);
            resilience = new
            {
                r.Services, Mapped = Pct(r.Mapped, r.Services), WithTargets = Pct(r.WithTargets, r.Services), r.ExceedingRto,
                r.Critical, CriticalComplete = Pct(r.CriticalComplete, r.Critical), r.Components, TestsUpToDate = Pct(r.TestsUpToDate, r.Components),
            };
        }

        // CFG-32 : CI En service vérifiés depuis moins de 12 mois (CFG-15) ; CFG-34 : CI sans propriétaire ni relation.
        var inService = cis.Where(c => c.Status == "En service").ToList();
        var ciIds = cis.Select(c => c.Id).ToList();
        var related = (await db.CiRelationships.AsNoTracking().Where(r => ciIds.Contains(r.SourceId) || ciIds.Contains(r.TargetId))
            .Select(r => new { r.SourceId, r.TargetId }).ToListAsync()).SelectMany(r => new[] { r.SourceId, r.TargetId }).ToHashSet();
        var orphans = cis.Where(c => string.IsNullOrEmpty(c.OwnerId) && !related.Contains(c.Id)).ToList();
        // CFG-33 : CI reliés au plus d'incidents créés sur la période.
        var periodIncidents = await In(db.Incidents.AsNoTracking()).Where(i => i.CreatedAt >= f.From && i.CreatedAt < f.To).Select(i => i.Id).ToListAsync();
        var ciIncidents = (await db.ItemLinks.AsNoTracking()
                .Where(l => (l.FromType == "ci" && l.ToType == "incident" && periodIncidents.Contains(l.ToId)) || (l.ToType == "ci" && l.FromType == "incident" && periodIncidents.Contains(l.FromId)))
                .Select(l => l.FromType == "ci" ? l.FromId : l.ToId).ToListAsync())
            .GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());

        return Ok(new
        {
            Kpis = new
            {
                Cis = cis.Count,
                Accuracy = Pct(inService.Count(c => c.LastVerifiedAt >= today.AddMonths(-12)), inService.Count),   // CFG-32
                AccuracyMeasured = inService.Count,
                Orphans = orphans.Count,                                                                             // CFG-34
                Applications = apps.Count,
                PortfolioCoverage = Pct(governed, apps.Count),
                Hardware = hardware.Count,
                SupportPassed = hardware.Count(h => h.Support.State == Obsolescence.Passed),
                SupportNear = hardware.Count(h => h.Support.State == Obsolescence.Near),
            },
            // REP-50 : répartitions de la CMDB (CFG-31).
            ByType = Bars(cis.Select(c => c.CiType), ConfigurationItem.Types),
            ByEnvironment = Bars(cis.Select(c => c.Environment), ConfigurationItem.Environments),
            ByStatus = Bars(cis.Select(c => c.Status), ConfigurationItem.Statuses),
            ByCriticality = Bars(apps.Select(a => a.Criticality ?? "Non renseignée"), [.. ConfigurationItem.Criticalities, "Non renseignée"]),
            Support = Bars(hardware.Select(h => h.Support.State), [Obsolescence.Passed, Obsolescence.Near, Obsolescence.Supported, Obsolescence.Unknown]),
            Obsolete = obsolete,
            TopIncidentCis = cis.Where(c => ciIncidents.ContainsKey(c.Id)).OrderByDescending(c => ciIncidents[c.Id]).Take(10)
                .Select(c => new { c.Id, c.Reference, c.Title, c.CiType, Incidents = ciIncidents[c.Id] }),
            OrphanCis = orphans.OrderBy(c => c.CreatedAt).Take(25).Select(c => new { c.Id, c.Reference, c.Title, c.CiType, c.Status }),
            Staging = staging,
            Resilience = resilience,
        });
    }
}

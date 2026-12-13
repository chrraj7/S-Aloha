using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.ChangeEnablement;
using SAloha.Api.Modules.ComplianceAssessment;
using SAloha.Api.Modules.IncidentManagement;
using SAloha.Api.Modules.ProjectManagement;
using SAloha.Api.Modules.ServiceConfigurationManagement;
using SAloha.Api.Modules.ServiceRequestManagement;

namespace SAloha.Api.Core.Pilotage;

/// <summary>
/// Reporting dashboard, one entry point per tab (REP-xx rules, docs/reference/reporting.md). Global filters, common
/// to the tabs: period (<c>from</c>, <c>to</c>; last 30 days by default) and affected service (<c>service</c>,
/// incidents and problems: the other flows have no service).
/// </summary>
[ApiController]
[Route("api/reports/dashboard")]
[Authorize(Policy = "User")]
public class DashboardController(AppDbContext db, PerimeterAccess access, IFeatureGate features, SAloha.Api.Core.Organisation.OrganisationClock clock) : ControllerBase
{
    private ReportScope _scope = null!;
    private IQueryable<T> In<T>(IQueryable<T> q) where T : Records.Record => _scope.In(q);

    public record Filters(DateTime From, DateTime To, string? Service);

    /// <summary>Period of the filter: calendar days, bounded at midnight, organisation time (ORG-12).</summary>
    private Filters Read(DateTime? from, DateTime? to, string? service)
    {
        var last = (to?.Date ?? clock.Today).AddDays(1);                       // borne exclusive
        var first = from?.Date ?? last.AddDays(-30);
        return new Filters(clock.StartOfDayUtc(first), clock.StartOfDayUtc(last),
            string.IsNullOrWhiteSpace(service) ? null : service.Trim().ToLower());
    }

    private static bool InService(string affected, Filters f) => f.Service is null || affected.Trim().ToLower() == f.Service;
    private static double? Pct(int part, int total) => total == 0 ? null : Math.Round(100.0 * part / total, 1);
    private static double? Avg(IEnumerable<double> v) { var l = v.ToList(); return l.Count == 0 ? null : Math.Round(l.Average(), 1); }
    private static readonly string[] OpenProjects = ["In progress", "Suspended"];

    private async Task<List<Incident>> Incidents(Filters f) =>
        (await In(db.Incidents.AsNoTracking()).ToListAsync()).Where(i => InService(i.AffectedService, f)).ToList();

    /// <summary>REP-05: state of a project's tolerances (same computation as its summary, PRJ-31/32).</summary>
    private (string Time, string Cost) Tolerance(Project p)
    {
        var today = clock.Today;
        string time = p.TargetEndDate is null ? "Not applicable"
            : today <= p.TargetEndDate.Value.Date ? "On target"
            : p.ToleranceDays is { } d && today <= p.TargetEndDate.Value.Date.AddDays(d) ? "To watch" : "Out of tolerance";
        string cost = p.Budget is not { } b || p.ActualCost is not { } c ? "Not applicable"
            : c <= b ? "On target"
            : p.ToleranceCostPercent is { } t && c <= b * (1 + t / 100) ? "To watch" : "Out of tolerance";
        return (time, cost);
    }

    /// <summary>Overall Summary tab (REP-01 to REP-06) and badges of the tabs (REP-07).</summary>
    [HttpGet("overview")]
    public async Task<IActionResult> Overview([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? service,
        [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, service);
        var now = DateTime.UtcNow;
        var incidents = await Incidents(f);
        var open = incidents.Where(i => !Incident.Done.Contains(i.Status)).ToList();
        var problems = (await In(db.Problems.AsNoTracking()).ToListAsync()).Where(p => InService(p.AffectedService, f)).ToList();
        var requestsOverdue = (await In(db.ServiceRequests.AsNoTracking()).ToListAsync()).Count(r => r.IsOverdue(clock.Today, clock.StartOfDayUtc(clock.Today)) && InService(r.AffectedService, f));
        var changes = await In(db.Changes.AsNoTracking()).ToListAsync();
        var requests = await In(db.ServiceRequests.AsNoTracking()).Where(r => r.CreatedAt >= f.From && r.CreatedAt < f.To).ToListAsync();
        var projects = await In(db.Projects.AsNoTracking()).Where(p => OpenProjects.Contains(p.Status)).ToListAsync();

        // REP-01: composite health score, formula shown.
        var majorOpen = open.Count(i => i.IsMajor);
        var p1Open = open.Count(i => i.Priority == "P1" && !i.IsMajor);
        var breached = open.Count(i => i.ResolutionDueAt < now);
        var failed = changes.Count(c => c.Outcome == "Failed" && c.ClosedAt >= f.From && c.ClosedAt < f.To);
        var outOfTolerance = projects.Count(p => Tolerance(p) is var t && (t.Time == "Out of tolerance" || t.Cost == "Out of tolerance"));
        var factors = new[]
        {
            new { Label = "Open major incidents", Count = majorOpen, Penalty = Math.Min(50, majorOpen * 25), Rule = "−25 each, 50 at most" },
            new { Label = "Open P1 incidents (not major)", Count = p1Open, Penalty = Math.Min(30, p1Open * 10), Rule = "−10 each, 30 at most" },
            new { Label = "Open incidents outside SLA", Count = breached, Penalty = Math.Min(25, breached * 5), Rule = "−5 each, 25 at most" },
            new { Label = "Failed changes over the period", Count = failed, Penalty = Math.Min(20, failed * 5), Rule = "−5 each, 20 at most" },
            new { Label = "Projects out of tolerance", Count = outOfTolerance, Penalty = Math.Min(20, outOfTolerance * 10), Rule = "−10 each, 20 at most" },
        };
        var score = Math.Max(0, 100 - factors.Sum(x => x.Penalty));

        // REP-02: rate of resolution within the SLA (INC-21), over the period.
        var resolvedWithDue = incidents.Where(i => i.ResolvedAt >= f.From && i.ResolvedAt < f.To && i.ResolutionDueAt != null).ToList();
        // Current calendar week of the organisation, from Monday to Sunday (ORG-12).
        var monday = clock.Today.AddDays(-(((int)clock.Today.DayOfWeek + 6) % 7));
        var (weekStart, weekEnd) = (clock.StartOfDayUtc(monday), clock.StartOfDayUtc(monday.AddDays(7)));
        var thisWeek = changes.Count(c => c.PlannedStart >= weekStart && c.PlannedStart < weekEnd && c.Status != "Rejected");
        var atRisk = projects.Select(p => new { p, t = Tolerance(p) })
            .Where(x => x.t.Time != "On target" && x.t.Time != "Not applicable" || x.t.Cost != "On target" && x.t.Cost != "Not applicable")
            .Select(x => new { x.p.Id, x.p.Reference, x.p.Title, x.t.Time, x.t.Cost }).ToList();

        // REP-03: cross-flow volume, per day.
        var days = Enumerable.Range(0, (int)(f.To - f.From).TotalDays).Select(n => f.From.AddDays(n)).ToList();
        var volume = days.Select(d => new
        {
            Date = d,
            Incidents = incidents.Count(i => i.CreatedAt >= d && i.CreatedAt < d.AddDays(1)),
            Requests = requests.Count(r => r.CreatedAt >= d && r.CreatedAt < d.AddDays(1)),
            // Implementation (planned start) of the authorised changes: that is what can cause incidents.
            Changes = changes.Count(c => c.PlannedStart >= d && c.PlannedStart < d.AddDays(1) && c.Status is "Scheduled" or "Implemented" or "Closed"),
        });

        // REP-04: priority matrix of the open flows.
        string Level(string p) => p switch { "P1" => "Critical", "P2" => "High", "P3" => "Medium", _ => "Low" };
        var openProblems = problems.Where(p => p.Status is not ("Resolved" or "Closed")).ToList();
        var matrix = new[] { "Critical", "High", "Medium", "Low" }.Select(level => new
        {
            Level = level,
            Incidents = open.Count(i => Level(i.Priority) == level),
            Problems = openProblems.Count(p => Level(p.Priority) == level),
        });

        var rcaPending = await RcaPendingCount(problems);
        var slaToReview = await In(db.Agreements).CountAsync(a => a.Status == "Active" && a.ReviewDate < clock.Today);
        var configuration = await ConfigurationBadgeAsync(perimeter);
        return Ok(new
        {
            Period = new { f.From, To = f.To.AddDays(-1) },
            Health = new { Score = score, Level = score >= 80 ? "Good" : score >= 50 ? "Degraded" : "Critical", Factors = factors },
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
            // REP-07: alerts carried by the tabs.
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

    /// <summary>REP-22: problems under analysis with an analysis that concludes, without a validated root cause.</summary>
    private async Task<int> RcaPendingCount(List<Modules.ProblemManagement.Problem> problems)
    {
        var ids = problems.Where(p => p.Status == "Under analysis" && string.IsNullOrWhiteSpace(p.RootCause)).Select(p => p.Id).ToList();
        return await db.Analyses.Where(a => ids.Contains(a.ProblemId) && a.Conclusion != null && a.Conclusion != "")
            .Select(a => a.ProblemId).Distinct().CountAsync();
    }

    /// <summary>Incidents tab (REP-10 to REP-15).</summary>
    [HttpGet("incidents")]
    public async Task<IActionResult> IncidentsTab([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? service,
        [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, service);
        var now = DateTime.UtcNow;
        var all = await Incidents(f);
        var created = all.Where(i => i.CreatedAt >= f.From && i.CreatedAt < f.To).ToList();
        var resolved = all.Where(i => i.ResolvedAt >= f.From && i.ResolvedAt < f.To).ToList();
        var open = all.Where(i => !Incident.Done.Contains(i.Status)).ToList();
        var days = Enumerable.Range(0, (int)(f.To - f.From).TotalDays).Select(n => f.From.AddDays(n)).ToList();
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
                // INC-31: average response time of the incidents taken over the period.
                ResponseHours = Avg(all.Where(i => i.FirstResponseAt >= f.From && i.FirstResponseAt < f.To)
                    .Select(i => (i.FirstResponseAt!.Value - i.CreatedAt).TotalHours)),
                // INC-33: share of the incidents resolved over the period that were reopened at least once.
                ReopenRate = Pct(resolved.Count(i => i.ReopenCount > 0), resolved.Count),
            },
            // REP-13: age of the open backlog.
            Backlog = new[]
            {
                new { Bucket = "< 24 h", Count = open.Count(i => now - i.CreatedAt < TimeSpan.FromHours(24)) },
                new { Bucket = "1 to 7 d", Count = open.Count(i => now - i.CreatedAt >= TimeSpan.FromHours(24) && now - i.CreatedAt < TimeSpan.FromDays(7)) },
                new { Bucket = "> 7 j", Count = open.Count(i => now - i.CreatedAt >= TimeSpan.FromDays(7)) },
            },
            // REP-14: burn-up — cumulative created and resolved since the start of the period.
            BurnUp = days.Select(d => new
            {
                Date = d,
                Created = created.Count(i => i.CreatedAt < d.AddDays(1)),
                Resolved = resolved.Count(i => i.ResolvedAt < d.AddDays(1)),
            }),
            ByCategory = created.GroupBy(i => i.Category == "" ? "Uncategorised" : i.Category)
                .Select(g => new { Label = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count),
            ByService = created.GroupBy(i => i.AffectedService == "" ? "Not specified" : i.AffectedService)
                .Select(g => new { Label = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count),
            // REP-15: incidents to follow — major ones, and SLA at risk or breached.
            Watch = open.Select(i => new { i, sla = Sla(i) }).Where(x => x.i.IsMajor || x.sla is "SLA at risk" or "SLA breached")
                .OrderByDescending(x => x.i.IsMajor).ThenBy(x => x.i.ResolutionDueAt)
                .Select(x => new
                {
                    x.i.Id, x.i.Reference, x.i.Title, x.i.Priority, x.i.IsMajor, x.i.Status, x.i.OwnerDisplayName,
                    x.i.ResolutionDueAt, Sla = x.sla, x.i.AffectedService
                }),
        });
    }

    /// <summary>Requests tab (REP-60 to REP-64, indicators REQ-40 to REQ-43).</summary>
    [HttpGet("requests")]
    public async Task<IActionResult> RequestsTab([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? service,
        [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, service);
        bool Period(DateTime? d) => d >= f.From && d < f.To;
        var all = (await In(db.ServiceRequests.AsNoTracking()).ToListAsync()).Where(r => InService(r.AffectedService, f)).ToList();
        var items = await db.RequestCatalogItems.AsNoTracking().ToDictionaryAsync(i => i.Id, i => i.Name);
        string Item(ServiceRequest r) => r.CatalogItemId is { } id && items.TryGetValue(id, out var n) ? n : "Off catalogue";
        var fulfilled = all.Where(r => Period(r.FulfilledAt)).ToList();
        var dated = fulfilled.Where(r => r.DueDate != null).ToList();
        // REQ-41: a due date entered is a day (ORG-11), held until the end of that day for the organisation;
        // a computed due date stays an instant (#528).
        bool OnTime(ServiceRequest r) => ServiceRequest.IsDay(r.DueDate!.Value)
            ? r.FulfilledAt < clock.StartOfDayUtc(r.DueDate.Value.Date.AddDays(1))
            : r.FulfilledAt <= r.DueDate;
        // REQ-42: decisions of the period; a pre-approved model does not count. Rejected is final: its date is the last change.
        var approved = all.Where(r => Period(r.ApprovedAt) && r.ApprovedBy != "Pre-approved template").ToList();
        var rejected = all.Where(r => r.Status == "Rejected" && Period(r.UpdatedAt)).ToList();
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
            // REP-61: per catalogue model.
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
            // REP-62: distribution of the scores.
            Scores = Enumerable.Range(1, 5).Select(n => new { Score = n, Count = rated.Count(r => r.SatisfactionScore == n) }),
            // REP-63: overdue requests (REQ-30), from the oldest due date to the newest.
            Watch = overdue.OrderBy(r => r.DueDate).Take(25)
                .Select(r => new { r.Id, r.Reference, r.Title, r.Status, r.OwnerDisplayName, r.DueDate, Item = Item(r) }),
        });
    }

    /// <summary>Problems tab (REP-20 to REP-25).</summary>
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
        var openActions = actions.Where(a => a.Status is not ("Done" or "Cancelled")).ToList();
        var open = problems.Where(p => p.Status is not ("Resolved" or "Closed")).ToList();
        bool FixPlanned(Modules.ProblemManagement.Problem p) => openActions.Any(a => a.ProblemId == p.Id) || changeLinked.Contains(p.Id);

        return Ok(new
        {
            Kpis = new
            {
                Open = open.Count,
                KnownErrors = problems.Count(p => p.Status == "Known error"),                                     // REP-20
                IncidentsPerProblem = problems.Count == 0 ? (double?)null : Math.Round(problems.Average(p => (double)IncidentsOf(p.Id)), 1), // REP-21
                RcaPending = await RcaPendingCount(problems),                                                       // REP-22
                // PRB-33: Resolved or Closed problems whose root cause is filled in.
                RootCauseRate = Pct(problems.Count(p => p.Status is "Resolved" or "Closed" && !string.IsNullOrWhiteSpace(p.RootCause)),
                    problems.Count(p => p.Status is "Resolved" or "Closed")),
                // PRB-35: resolved or closed problems that received a new incident over the period (PRB-23).
                Recurrences = (await db.Notifications.AsNoTracking()
                        .Where(n => n.TargetType == "problem" && n.Event.StartsWith("Recurrence after fix") && n.CreatedAt >= f.From && n.CreatedAt < f.To)
                        .Select(n => n.TargetId).Distinct().ToListAsync()).Count(ids.Contains),
            },
            // PRB-34: problems that group the most incidents.
            TopProblems = problems.Select(p => new { p.Id, p.Reference, p.Title, p.Status, Incidents = IncidentsOf(p.Id) })
                .Where(x => x.Incidents > 0).OrderByDescending(x => x.Incidents).Take(5),
            // REP-23: services that generate the most problems, and the incidents linked to them.
            TopServices = problems.Where(p => p.AffectedService != "").GroupBy(p => p.AffectedService)
                .Select(g => new { Label = g.Key, Count = g.Count(), Incidents = g.Sum(p => IncidentsOf(p.Id)) })
                .OrderByDescending(x => x.Count).ThenByDescending(x => x.Incidents).Take(5),
            // REP-24: funnel — where the problems stand (current status, planned fix = action or change).
            Funnel = new[]
            {
                new { Stage = "Identified", Count = problems.Count(p => p.Status == "New") },
                new { Stage = "RCA in progress", Count = problems.Count(p => p.Status == "Under analysis") },
                new { Stage = "Workaround found", Count = problems.Count(p => p.Status == "Known error" && !FixPlanned(p)) },
                new { Stage = "Fix scheduled", Count = open.Count(p => p.Status != "New" && FixPlanned(p)) },
                new { Stage = "Closed", Count = problems.Count(p => p.Status is "Resolved" or "Closed") },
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

    /// <summary>Changes & projects tab (REP-30 to REP-34).</summary>
    [HttpGet("changes-projects")]
    public async Task<IActionResult> ChangesProjects([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, null);
        var today = clock.Today;
        var changes = await In(db.Changes.AsNoTracking()).ToListAsync();
        var period = changes.Where(c => c.CreatedAt >= f.From && c.CreatedAt < f.To).ToList();
        var outcomes = changes.Where(c => c.Outcome != null && c.ClosedAt >= f.From && c.ClosedAt < f.To).ToList();
        // CHG-33: changes implemented over the period followed, within 7 days, by an incident linked to them.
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
        // CHG-35: implemented within the planned slot (actual dates between the planned dates).
        var slotted = implemented.Where(c => c.PlannedStart != null && c.PlannedEnd != null && c.ActualStart != null && c.ActualEnd != null).ToList();
        var projects = await In(db.Projects.AsNoTracking()).Where(p => OpenProjects.Contains(p.Status)).ToListAsync();
        var pids = projects.Select(p => p.Id).ToList();
        var items = await db.WorkItems.AsNoTracking().Where(w => pids.Contains(w.ProjectId)).ToListAsync();
        var phases = await db.ProjectPhases.AsNoTracking().Where(w => pids.Contains(w.ProjectId)).ToListAsync();
        var deliverables = await db.Deliverables.AsNoTracking().Where(w => pids.Contains(w.ProjectId)).ToListAsync();
        var risks = await db.ProjectRisks.AsNoTracking().Where(r => pids.Contains(r.ProjectId) && r.Status == "Open").ToListAsync();

        // REP-32: progress of a project, according to its components — points done, otherwise phases or stages
        // finished, otherwise deliverables validated.
        double? Progress(Project p)
        {
            var pts = items.Where(w => w.ProjectId == p.Id).Sum(w => w.Points ?? 0);
            if (pts > 0) return 100.0 * items.Where(w => w.ProjectId == p.Id && w.Status == "Done").Sum(w => w.Points ?? 0) / pts;
            var ph = phases.Where(x => x.ProjectId == p.Id).ToList();
            if (ph.Count > 0) return 100.0 * ph.Count(x => x.Status == "Done") / ph.Count;
            var dl = deliverables.Where(x => x.ProjectId == p.Id).ToList();
            return dl.Count > 0 ? 100.0 * dl.Count(x => x.Status == "Validated") / dl.Count : null;
        }
        var progress = projects.Select(p => new
        {
            p.Id, p.Reference, p.Title, p.Method, p.Status, Progress = Progress(p) is { } v ? Math.Round(v) : (double?)null,
            // Named object: a tuple serialises empty in JSON.
            Tolerance = Tolerance(p) is var t ? new { t.Time, t.Cost } : null
        }).ToList();

        return Ok(new
        {
            Kpis = new
            {
                SuccessRate = Pct(outcomes.Count(c => c.Outcome == "Successful"), outcomes.Count),                       // REP-30
                Implemented = outcomes.Count,
                ByType = Change.Types.Select(t => new { Type = t, Count = period.Count(c => c.ChangeType == t) }),     // REP-31
                // CHG-32: share of emergency changes, over the period and month by month.
                UrgentShare = Pct(period.Count(c => c.ChangeType == "Emergency"), period.Count),
                UrgentByMonth = period.GroupBy(c => clock.Local(c.CreatedAt) is var l ? new DateTime(l.Year, l.Month, 1) : default).OrderBy(g => g.Key)
                    .Select(g => new
                    {
                        Month = g.Key.ToString("yyyy-MM"), Urgent = g.Count(c => c.ChangeType == "Emergency"), Total = g.Count(),
                        Percent = Pct(g.Count(c => c.ChangeType == "Emergency"), g.Count())
                    }),
                IncidentAfterChange = Pct(causedIncident.Count, implemented.Count),                                   // CHG-33
                IncidentAfterChangeCount = causedIncident.Count,
                // CHG-34: average authorisation time of the Normal and Emergency changes authorised over the period.
                AuthorizationHours = Avg(changes.Where(c => c.ChangeType != "Standard" && c.AuthorizedAt >= f.From && c.AuthorizedAt < f.To)
                    .Select(c => (c.AuthorizedAt!.Value - c.CreatedAt).TotalHours)),
                SlotRespect = Pct(slotted.Count(c => c.ActualStart >= c.PlannedStart && c.ActualEnd <= c.PlannedEnd), slotted.Count),  // CHG-35
                SlotMeasured = slotted.Count,
                ProjectsProgress = Avg(progress.Where(p => p.Progress != null).Select(p => p.Progress!.Value)),       // REP-32
                ActiveProjects = projects.Count,
            },
            Projects = progress,
            // REP-33: calendar of the next 30 days.
            Upcoming = changes.Where(c => c.PlannedStart >= today && c.PlannedStart < today.AddDays(30)
                                          && c.Status is not ("Rejected" or "Closed"))
                .OrderBy(c => c.PlannedStart)
                .Select(c => new { c.Id, c.Reference, c.Title, c.ChangeType, c.Risk, c.Status, c.PlannedStart, c.PlannedEnd }),
            // REP-34: risk matrix of the open projects (probability × impact).
            RiskMatrix = risks.GroupBy(r => new { r.Probability, r.Impact })
                .Select(g => new
                {
                    g.Key.Probability, g.Key.Impact, Count = g.Count(),
                    Risks = g.Select(r => new { r.Title, Project = projects.First(p => p.Id == r.ProjectId).Reference })
                }),
        });
    }

    /// <summary>Compliance & metrics tab (REP-40 to REP-43).</summary>
    [HttpGet("compliance")]
    public async Task<IActionResult> Compliance([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? service,
        [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, service);
        var today = clock.Today;

        // REP-40: last validated NIS 2 assessment — score, maturity, pillars (NIS-10 to NIS-12).
        var last = await In(db.Assessments.AsNoTracking()).Where(a => a.Status == "Validated")
            .OrderByDescending(a => a.ValidatedAt).FirstOrDefaultAsync();
        object? nis2 = null;
        if (last is not null)
        {
            // NIS-18: the requirements frozen on validation, not those of the framework in force.
            var reqs = await AssessmentReferential.RequirementsAsync(db, last);
            var resp = await db.AssessmentResponses.AsNoTracking().Where(r => r.AssessmentId == last.Id).ToDictionaryAsync(r => r.RequirementId);
            int? ScoreOf(EvaluatedRequirement r) => resp.TryGetValue(r.Id, out var x) && !x.NotApplicable ? x.Score : null;
            var percent = Scoring.Percent(reqs.Select(ScoreOf));
            var maturity = Scoring.MaturityFor(percent, reqs.Select(r => (r.Level, ScoreOf(r), resp.TryGetValue(r.Id, out var x) && x.NotApplicable)));
            var linkedIds = await db.ItemLinks.Where(l => l.FromType == "assessment" && l.FromId == last.Id && l.ToType == "improvement").Select(l => l.ToId).ToListAsync();
            var improvements = linkedIds.Count;
            // NIS-31: gaps handled — requirements in gap given a linked improvement (title "NIS 2 code —", NIS-12).
            var titles = await db.Improvements.AsNoTracking().Where(i => linkedIds.Contains(i.Id)).Select(i => i.Title).ToListAsync();
            var gaps = reqs.Where(r => ScoreOf(r) is < Scoring.Max).ToList();
            var treated = gaps.Count(r => titles.Any(t => t.StartsWith($"NIS 2 {r.Code} — ")));
            // NIS-30: change since the previous validated assessment of the same perimeter.
            var previous = await In(db.Assessments.AsNoTracking())
                .Where(a => a.Status == "Validated" && a.PerimeterId == last.PerimeterId && a.Id != last.Id && a.ValidatedAt < last.ValidatedAt)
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
                // NIS-28: by levels if every assessed requirement has one (frozen on validation), otherwise by thresholds.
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

        // REP-41: SLA compliance per service (incidents resolved over the period, INC-21).
        var incidents = (await Incidents(f)).Where(i => i.ResolvedAt >= f.From && i.ResolvedAt < f.To && i.ResolutionDueAt != null).ToList();
        var sla = incidents.GroupBy(i => i.AffectedService).Select(g => new
        {
            Service = g.Key, Resolved = g.Count(), WithinSla = g.Count(i => i.ResolvedAt <= i.ResolutionDueAt),
            Rate = Pct(g.Count(i => i.ResolvedAt <= i.ResolutionDueAt), g.Count())
        }).OrderBy(x => x.Rate);
        var toReview = await In(db.Agreements.AsNoTracking()).Include(a => a.Service)
            .Where(a => a.Status == "Active" && a.ReviewDate < today)
            .Select(a => new { a.Id, a.Reference, a.Title, Service = a.Service!.Title, a.ReviewDate }).ToListAsync();

        // REP-42: continual improvement; REP-43: knowledge.
        var improvementsAll = await In(db.Improvements.AsNoTracking()).ToListAsync();
        var articles = await In(db.KnowledgeArticles.AsNoTracking()).ToListAsync();
        // REP-44, DRG-20: notifications of the incidents whose awareness falls in the period — in progress, and
        // compliance with the deadlines: submissions made before their deadline / submissions, per step.
        var declarations = await In(db.RegulatoryNotifications.AsNoTracking()).Where(d => d.AwareAt >= f.From && d.AwareAt < f.To).ToListAsync();
        var regulatory = Modules.RegulatoryNotifications.RegulatoryNotification.Regimes.Select(regime =>
        {
            var list = declarations.Where(d => d.Regime == regime).ToList();
            var steps = new List<(string Step, DateTime? Due, DateTime? Sent)>();
            foreach (var d in list)
            {
                if (regime == Modules.RegulatoryNotifications.RegulatoryNotification.Nis2) steps.Add(("Early warning", d.EarlyWarningDueAt, d.EarlyWarningSentAt));
                steps.Add(("Notification", d.NotificationDueAt, d.NotificationSentAt));
                if (regime == Modules.RegulatoryNotifications.RegulatoryNotification.Nis2) steps.Add(("Final report", d.FinalReportDueAt, d.FinalReportSentAt));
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

        // DRG-21: average time between the awareness and the qualification of the incident (INC-41).
        var declaredIncidents = declarations.Select(d => d.IncidentId).Distinct().ToList();
        var qualified = await db.Incidents.AsNoTracking().Where(i => declaredIncidents.Contains(i.Id) && i.QualifiedAt != null)
            .ToDictionaryAsync(i => i.Id, i => i.QualifiedAt!.Value);
        var qualificationHours = Avg(declarations.GroupBy(d => d.IncidentId).Where(g => qualified.ContainsKey(g.Key))
            .Select(g => Math.Max(0, (qualified[g.Key] - g.Min(d => d.AwareAt)).TotalHours)));

        // SLM-31: measured availability of the period, Active SLAs given a target (SLM-21).
        var now = DateTime.UtcNow;
        var availability = new List<object>();
        foreach (var a in await In(db.Agreements.AsNoTracking()).Include(x => x.Service)
                     .Where(x => x.Status == "Active" && x.AvailabilityTarget != null).ToListAsync())
        {
            if (f.Service is not null && (a.Service?.Title ?? "").Trim().ToLower() != f.Service) continue;
            if (await Core.Itil.SlaCompliance.AvailabilityAsync(db, a, f.From, f.To < now ? f.To : now) is { } m)
                availability.Add(new { a.Id, a.Reference, a.Title, Service = a.Service?.Title, m.Percent, m.Target, m.Met, m.DowntimeHours, m.MajorIncidents });
        }

        // KB-30 to KB-32: most used articles, up to date, incidents resolved with an article.
        var articleIds = articles.Select(a => a.Id).ToHashSet();
        var usage = (await db.ItemLinks.AsNoTracking()
                .Where(l => (l.FromType == "article" && (l.ToType == "incident" || l.ToType == "request")) || (l.ToType == "article" && (l.FromType == "incident" || l.FromType == "request")))
                .Select(l => l.FromType == "article" ? l.FromId : l.ToId).ToListAsync())
            .Where(articleIds.Contains).GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        var resolvedPeriod = (await Incidents(f)).Where(i => i.ResolvedAt >= f.From && i.ResolvedAt < f.To).Select(i => i.Id).ToList();
        var withArticle = (await db.ItemLinks.AsNoTracking()
                .Where(l => (l.FromType == "incident" && l.ToType == "article" && resolvedPeriod.Contains(l.FromId)) || (l.ToType == "incident" && l.FromType == "article" && resolvedPeriod.Contains(l.ToId)))
                .Select(l => l.FromType == "incident" ? l.FromId : l.ToId).ToListAsync()).Distinct().Count();

        return Ok(new
        {
            Nis2 = nis2,
            Regulatory = regulatory,
            QualificationHours = qualificationHours,
            Availability = availability,
            // Assessments not validated: flagged, without a score (only a validated score commits).
            Nis2Pending = await In(db.Assessments.AsNoTracking()).Where(a => a.Status != "Validated")
                .OrderByDescending(a => a.CreatedAt).Select(a => new { a.Id, a.Reference, a.Title, a.Status }).ToListAsync(),
            Sla = new { ByService = sla, ToReview = toReview },
            Improvements = new
            {
                ByStatus = Modules.ContinualImprovement.Improvement.Statuses.Select(s => new { Status = s, Count = improvementsAll.Count(i => i.Status == s) }),
                Completed = improvementsAll.Count(i => i.CompletedAt >= f.From && i.CompletedAt < f.To),
                // CSI-30: completed over the period, per source; CSI-31: average completion time (days); CSI-32: abandonment rate.
                CompletedBySource = improvementsAll.Where(i => i.CompletedAt >= f.From && i.CompletedAt < f.To).GroupBy(i => i.Source)
                    .Select(g => new { Label = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count),
                CompletionDays = Avg(improvementsAll.Where(i => i.CompletedAt >= f.From && i.CompletedAt < f.To && i.ValidatedAt != null)
                    .Select(i => (i.CompletedAt!.Value - i.ValidatedAt!.Value).TotalDays)),
                AbandonRate = Pct(improvementsAll.Count(i => i.Status == "Abandoned"), improvementsAll.Count(i => i.Status is "Completed" or "Abandoned")),
            },
            Knowledge = new
            {
                Published = articles.Count(a => a.Status == "Published"),
                Drafts = articles.Count(a => a.Status == "Draft"),
                ReviewOverdue = articles.Count(a => a.Status == "Published" && a.ReviewDate < today),
                PublishedInPeriod = articles.Count(a => a.PublishedAt >= f.From && a.PublishedAt < f.To),
                UpToDate = Pct(articles.Count(a => a.Status == "Published" && !(a.ReviewDate < today)), articles.Count(a => a.Status == "Published")),   // KB-31
                IncidentsWithArticle = Pct(withArticle, resolvedPeriod.Count),                                                                   // KB-32
                TopUsed = articles.Where(a => usage.ContainsKey(a.Id)).OrderByDescending(a => usage[a.Id]).Take(10)                              // KB-30
                    .Select(a => new { a.Id, a.Reference, a.Title, a.Status, Uses = usage[a.Id] }),
            },
        });
    }

    /// <summary>
    /// REP-70: Assisted features tab, for managers (403 otherwise) — the quality of the assisted triage suggestions per
    /// field (TRI-15), of the assisted CMDB proposals per task (CMA-13) and of the assisted drafting drafts per task
    /// (RED-11), created over the period, in the managed perimeters (all for the Admin; <c>perimeter</c> keeps one). A
    /// feature switched off: null.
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
            // RED-11: the decisions on the drafts of the period, in the managed perimeters (like CMA-13).
            var rows = await Of(FeatureCatalog.AssistedDrafting).Select(p => new { p.TargetType, p.Field, p.Status }).ToListAsync(ct);
            drafting = new { Tasks = AssistedDraftingMeasure.Tasks(rows.Select(p => (p.TargetType, p.Field, p.Status))) };
        }
        return Ok(new { Triage = triage, Cmdb = cmdb, Drafting = drafting });
    }

    /// <summary>Perimeters the user manages (staging area, PER-06): null = all.</summary>
    private async Task<List<int>?> ManagedAsync(int? perimeter)
    {
        var scope = await access.GetAsync();
        if (scope.Global && perimeter is null) return null;
        return (perimeter is { } only ? (scope.ManagerOn(only) ? [only] : []) : scope.ManagedIds).ToList();
    }

    private IQueryable<DiscoveredAsset> Staged(List<int>? managed) =>
        managed is null ? db.DiscoveredAssets.AsNoTracking() : db.DiscoveredAssets.AsNoTracking().Where(a => managed.Contains(a.PerimeterId));

    /// <summary>REP-07: badge of the Configuration tab — CIs past their end of support, staging assets to handle (managers).</summary>
    private async Task<(int Obsolete, int Staging)> ConfigurationBadgeAsync(int? perimeter)
    {
        var today = clock.Today;
        var rules = await db.EndOfLifeRules.AsNoTracking().ToListAsync();
        var types = ConfigurationItem.HardwareTypes;
        var hardware = await In(db.ConfigurationItems.AsNoTracking()).Where(c => c.Status != "Retired" && types.Contains(c.CiType)).ToListAsync();
        var obsolete = hardware.Count(c => Obsolescence.Of(c, rules, today).State == Obsolescence.Passed);
        var managed = await ManagedAsync(perimeter);
        var staging = managed is { Count: 0 } ? 0 : await Staged(managed).CountAsync(a => DiscoveredAsset.Open.Contains(a.Status));
        return (obsolete, staging);
    }

    /// <summary>
    /// Configuration and inventory tab (REP-50 to REP-53): state of the CMDB to date; the discoveries of the period and
    /// the staging area for managers.
    /// </summary>
    [HttpGet("configuration")]
    public async Task<IActionResult> ConfigurationTab([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? service,
        [FromQuery] int? perimeter)
    {
        _scope = await ReportScope.ForAsync(access, perimeter);
        var f = Read(from, to, service);
        var today = clock.Today;
        var cis = await In(db.ConfigurationItems.AsNoTracking()).Where(c => c.Status != "Retired").ToListAsync();
        var rules = await db.EndOfLifeRules.AsNoTracking().ToListAsync();
        static IEnumerable<object> Bars(IEnumerable<string> keys, IEnumerable<string> order) =>
            keys.GroupBy(k => k).OrderBy(g => order.ToList().IndexOf(g.Key)).Select(g => new { Label = g.Key, Count = g.Count() });

        // REP-51: coverage of the application portfolio (CFG-35).
        var apps = cis.Where(c => c.CiType == "Application").ToList();
        var governed = apps.Count(a => a.AppCode != null && a.BusinessUnit != null && a.BusinessOwnerId != null && a.TechnicalOwnerId != null && a.Criticality != null);
        // REP-52: obsolescence of the hardware assets (CFG-38, CFG-47).
        var hardware = cis.Where(c => ConfigurationItem.HardwareTypes.Contains(c.CiType))
            .Select(c => new { Ci = c, Support = Obsolescence.Of(c, rules, today) }).ToList();
        var obsolete = hardware.Where(h => h.Support.State is Obsolescence.Passed or Obsolescence.Near).OrderBy(h => h.Support.Date).Take(25)
            .Select(h => new { h.Ci.Id, h.Ci.Reference, h.Ci.Title, h.Ci.CiType, h.Support.State, h.Support.Date, h.Support.Source }).ToList();

        // REP-53: staging area and discoveries of the period (CFG-36, CFG-37), managers only.
        object? staging = null;
        var managed = await ManagedAsync(perimeter);
        if (managed is not { Count: 0 })
        {
            var assets = await Staged(managed).ToListAsync();
            var days = Enumerable.Range(0, (int)(f.To - f.From).TotalDays).Select(n => f.From.AddDays(n)).ToList();
            staging = new
            {
                ToReconcile = assets.Count(a => a.Status == DiscoveredAsset.ToReconcile),
                Conflicts = assets.Count(a => a.Status == DiscoveredAsset.InConflict),
                Unknown = assets.Count(a => a.Unknown),
                Reconciled = assets.Count(a => a.Status == DiscoveredAsset.Reconciled),
                Discovered = days.Select(d => new
                {
                    Date = d,
                    Discovered = assets.Count(a => a.FirstSeenAt >= d && a.FirstSeenAt < d.AddDays(1)),
                    Reconciled = assets.Count(a => a.ReconciledAt >= d && a.ReconciledAt < d.AddDays(1)),
                }),
                BySource = assets.SelectMany(a => a.Sources.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    .GroupBy(s => s).OrderByDescending(g => g.Count()).Select(g => new { Label = g.Key, Count = g.Count() }),
                UnknownAssets = assets.Where(a => a.Unknown).OrderByDescending(a => a.FirstSeenAt).Take(25)
                    .Select(a => new { a.Id, a.IpAddress, a.Hostname, a.DetectedType, a.Sources, a.FirstSeenAt }),
            };
        }

        // CAR-20: resilience indicators of the managed perimeters (managers only, like discovery).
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

        // CFG-32: In service CIs checked less than 12 months ago (CFG-15); CFG-34: CIs without an owner or a relationship.
        var inService = cis.Where(c => c.Status == "In service").ToList();
        var ciIds = cis.Select(c => c.Id).ToList();
        var related = (await db.CiRelationships.AsNoTracking().Where(r => ciIds.Contains(r.SourceId) || ciIds.Contains(r.TargetId))
            .Select(r => new { r.SourceId, r.TargetId }).ToListAsync()).SelectMany(r => new[] { r.SourceId, r.TargetId }).ToHashSet();
        var orphans = cis.Where(c => string.IsNullOrEmpty(c.OwnerId) && !related.Contains(c.Id)).ToList();
        // CFG-33: CIs linked to the most incidents created over the period.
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
            // REP-50: distributions of the CMDB (CFG-31).
            ByType = Bars(cis.Select(c => c.CiType), ConfigurationItem.Types),
            ByEnvironment = Bars(cis.Select(c => c.Environment), ConfigurationItem.Environments),
            ByStatus = Bars(cis.Select(c => c.Status), ConfigurationItem.Statuses),
            ByCriticality = Bars(apps.Select(a => a.Criticality ?? "Not specified"), [.. ConfigurationItem.Criticalities, "Not specified"]),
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

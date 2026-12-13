using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>Rebuild procedure cited: a knowledge article, or "Article of another perimeter".</summary>
public record ProcedureRef(int Id, string Reference, string Title, bool Hidden);

/// <summary>A CI of a rebuild wave (CAR-16), with its earliest finish when the durations are known (CAR-18).</summary>
public record WaveItem(string Key, int Id, string Reference, string Title, string CiType, bool Hidden, decimal? RebuildHours,
    string? RecoverySite, ProcedureRef? Procedure, decimal? EarliestFinish, bool Critical);

public record Wave(int Number, IReadOnlyList<WaveItem> Items);

/// <summary>Continuity gap of a service (CAR-13): kind, CI involved (key on the map), message.</summary>
public record ContinuityIssue(string Kind, string? Key, string Message);

/// <summary>
/// Rebuild plan of a service (CAR-16, CAR-18): waves, duration estimated through the critical path (null if a duration
/// is missing), CIs without a duration, critical path, possible cycle (then no wave), target RTO and overrun.
/// </summary>
public record ReconstructionPlan(IReadOnlyList<Wave> Waves, decimal? EstimatedHours, IReadOnlyList<string> MissingDurations,
    IReadOnlyList<string> CriticalPath, IReadOnlyList<string> Cycle, int? RtoHours, bool ExceedsRto, int Count);

/// <summary>
/// Resilience (F19, step 3): rebuild order and duration of a service (CAR-16, CAR-18), consistency of its continuity
/// (CAR-13), critical components (CAR-14), restore tests to redo (CAR-17). Everything is computed on the CMDB.
/// </summary>
public static class Resilience
{
    public const string HiddenArticle = "Article in another perimeter";

    private record Ci(int Id, string Reference, string Title, string CiType, int PerimeterId, string? Criticality, int? RtoHours, int? RpoHours,
        decimal? RebuildHours, string? RecoverySite, int? ProcedureArticleId, string? OwnerType, string? OwnerId);

    /// <summary>CIs filtered then projected: the filter comes before the projection, so that the database translates it.</summary>
    private static IQueryable<Ci> Cis(AppDbContext db, Expression<Func<ConfigurationItem, bool>> where) => db.ConfigurationItems.AsNoTracking()
        .Where(where).Select(c => new Ci(c.Id, c.Reference, c.Title, c.CiType, c.PerimeterId, c.Criticality, c.RtoHours, c.RpoHours,
            c.RebuildHours, c.RecoverySite, c.ProcedureArticleId, c.OwnerType, c.OwnerId));

    /// <summary>Name of a CI for the user: its reference and title, or "CI of another perimeter" (CAR-08).</summary>
    private static string Name(Ci c, PerimeterScope scope) => scope.Sees(c.PerimeterId) ? $"{c.Reference} {c.Title}" : CmdbMap.Hidden;

    /// <summary>Keys of the nodes, numbered like those of the map (CmdbMap): by distance, then identifier.</summary>
    private static Dictionary<int, string> Keys(IEnumerable<ImpactGraph.Node> nodes, IReadOnlyDictionary<int, int> perimeters, PerimeterScope scope)
    {
        var keys = new Dictionary<int, string>();
        var hidden = 0;
        foreach (var n in nodes.OrderBy(n => n.Depth).ThenBy(n => n.Id))
            if (perimeters.TryGetValue(n.Id, out var p)) keys[n.Id] = scope.Sees(p) ? $"ci:{n.Id}" : $"hidden:{++hidden}";
        return keys;
    }

    /// <summary>Last successful restore test of each given CI.</summary>
    public static async Task<Dictionary<int, DateTime>> LastSuccessAsync(AppDbContext db, IEnumerable<int> ciIdList)
    {
        var ids = ciIdList.Distinct().ToList();
        return (await db.RestorationTests.AsNoTracking().Where(t => ids.Contains(t.ConfigurationItemId) && t.Result == "Successful")
                .GroupBy(t => t.ConfigurationItemId).Select(g => new { Id = g.Key, Last = g.Max(t => t.TestedOn) }).ToListAsync())
            .ToDictionary(x => x.Id, x => x.Last);
    }

    /// <summary>CAR-15: complete record — duration, procedure and a successful test less than 12 months old.</summary>
    public static bool Complete(decimal? rebuildHours, int? procedure, DateTime? lastSuccess, DateTime today) =>
        rebuildHours is not null && procedure is not null && lastSuccess is { } s && s > today.AddMonths(-12);

    private record Article(int Id, string Reference, string Title, string Status, int PerimeterId);

    /// <summary>
    /// The CMDB read once for one or more services: graph, map of each service, records of the CIs of these maps and the
    /// procedures they cite. Plan and consistency are then computed in memory: a fixed number of queries, whatever the
    /// number of services (#565: the continuity list read the map again for each service, ≈ 23 ms each).
    /// </summary>
    private sealed record Snapshot(ImpactGraph Graph, Dictionary<int, List<ImpactGraph.Node>> Maps, Dictionary<int, Ci> Cis,
        Dictionary<int, Article> Articles);

    private static async Task<Snapshot> LoadAsync(AppDbContext db, IReadOnlyCollection<int> serviceIds)
    {
        var graph = await ImpactGraph.LoadAsync(db);
        var retired = await CmdbMap.RetiredAsync(db);
        var supporting = (await CmdbMap.SupportsAsync(db, serviceIds)).ToLookup(s => s.ServiceId, s => s.CiId);
        var maps = serviceIds.Distinct().ToDictionary(id => id, id => CmdbMap.UpstreamOfService(supporting[id], retired, graph));
        var idList = maps.Values.SelectMany(m => m).Select(n => n.Id).Distinct().ToList();
        var cis = (await Cis(db, c => idList.Contains(c.Id)).ToListAsync()).ToDictionary(c => c.Id);
        var articleIds = cis.Values.Where(c => c.ProcedureArticleId is not null).Select(c => c.ProcedureArticleId!.Value).Distinct().ToList();
        var articles = await db.KnowledgeArticles.AsNoTracking().Where(a => articleIds.Contains(a.Id))
            .Select(a => new Article(a.Id, a.Reference, a.Title, a.Status, a.PerimeterId)).ToDictionaryAsync(a => a.Id);
        return new Snapshot(graph, maps, cis, articles);
    }

    /// <summary>CAR-13, CAR-16, CAR-18 for several services on a single read of the CMDB: plan and gaps of each.</summary>
    public static async Task<List<(ReconstructionPlan Plan, List<ContinuityIssue> Issues)>> ContinuityAsync(AppDbContext db,
        PerimeterScope scope, IReadOnlyList<ServiceLevelManagement.ItService> services)
    {
        var cmdb = await LoadAsync(db, services.Select(s => s.Id).ToList());
        return services.Select(s =>
        {
            var plan = Plan(cmdb, scope, s.Id, s.RtoHours);
            return (plan, Coherence(cmdb, scope, s.Id, s.RtoHours, s.RpoHours, plan));
        }).ToList();
    }

    /// <summary>
    /// CAR-16, CAR-18: the CIs of the service's map, in waves (a CI after everything it depends on, CFG-05); the estimated
    /// duration is the longest chain of durations, a wave being rebuilt in parallel. A cycle: no order.
    /// </summary>
    public static async Task<ReconstructionPlan> PlanAsync(AppDbContext db, PerimeterScope scope, int serviceId, DateTime today)
    {
        var service = await db.Services.AsNoTracking().FirstAsync(s => s.Id == serviceId);
        return Plan(await LoadAsync(db, [serviceId]), scope, serviceId, service.RtoHours);
    }

    private static ReconstructionPlan Plan(Snapshot cmdb, PerimeterScope scope, int serviceId, int? rto)
    {
        var graph = cmdb.Graph;
        var nodes = cmdb.Maps[serviceId];
        var ids = nodes.Select(n => n.Id).ToHashSet();
        var cis = ids.Where(cmdb.Cis.ContainsKey).ToDictionary(id => id, id => cmdb.Cis[id]);
        // Prerequisite: the outage of "from" affects "to", so "from" is rebuilt before "to".
        var prereqs = ids.ToDictionary(id => id, _ => new HashSet<int>());
        foreach (var id in ids)
            foreach (var (next, _) in graph.Down[id])
                if (ids.Contains(next) && next != id) prereqs[next].Add(id);

        // Waves (Kahn): wave 1 has no prerequisite.
        var remaining = prereqs.ToDictionary(p => p.Key, p => new HashSet<int>(p.Value));
        var waves = new List<List<int>>();
        while (remaining.Count > 0)
        {
            var ready = remaining.Where(r => r.Value.Count == 0).Select(r => r.Key).OrderBy(id => cis[id].Reference).ToList();
            if (ready.Count == 0) break;
            waves.Add(ready);
            foreach (var id in ready) remaining.Remove(id);
            foreach (var pending in remaining.Values) pending.ExceptWith(ready);
        }
        var keys = Keys(nodes, cis.ToDictionary(c => c.Key, c => c.Value.PerimeterId), scope);
        if (remaining.Count > 0)
        {
            // Kahn also leaves the downstream of the cycle (what depends on it): CAR-16 only names the CIs that come back on themselves.
            var next = remaining.SelectMany(r => r.Value.Select(p => (From: p, To: r.Key))).ToLookup(e => e.From, e => e.To);
            bool OnCycle(int start)
            {
                var seen = new HashSet<int>();
                var queue = new Queue<int>(next[start]);
                while (queue.Count > 0)
                {
                    var id = queue.Dequeue();
                    if (id == start) return true;
                    if (seen.Add(id)) foreach (var n in next[id]) queue.Enqueue(n);
                }
                return false;
            }
            return new ReconstructionPlan([], null, [], [], remaining.Keys.Where(OnCycle).Select(id => Name(cis[id], scope)).OrderBy(x => x).ToList(),
                rto, false, ids.Count);
        }

        // CAR-18: earliest finish of each CI; without a duration, the estimate is incomplete.
        var missing = cis.Values.Where(c => c.RebuildHours is null).Select(c => Name(c, scope)).OrderBy(x => x).ToList();
        var finish = new Dictionary<int, decimal>();
        if (missing.Count == 0)
            foreach (var id in waves.SelectMany(w => w))
                finish[id] = cis[id].RebuildHours!.Value + prereqs[id].Select(p => finish[p]).DefaultIfEmpty(0).Max();
        decimal? estimated = missing.Count == 0 && finish.Count > 0 ? finish.Values.Max() : missing.Count == 0 ? 0 : null;
        var critical = new List<int>();
        if (estimated is > 0)
        {
            var current = finish.OrderByDescending(f => f.Value).ThenBy(f => cis[f.Key].Reference).First().Key;
            while (true)
            {
                critical.Add(current);
                var before = prereqs[current].OrderByDescending(p => finish[p]).ThenBy(p => cis[p].Reference).ToList();
                if (before.Count == 0) break;
                current = before[0];
            }
            critical.Reverse();
        }
        var articles = cmdb.Articles;
        ProcedureRef? Procedure(Ci c)
        {
            if (!scope.Sees(c.PerimeterId) || c.ProcedureArticleId is not { } id || !articles.TryGetValue(id, out var a)) return null;
            return a.Status == "Published" || scope.Sees(a.PerimeterId) ? new(a.Id, a.Reference, a.Title, false) : new(0, "", HiddenArticle, true);
        }
        WaveItem Item(int id)
        {
            var c = cis[id];
            var seen = scope.Sees(c.PerimeterId);
            return new WaveItem(keys[id], seen ? c.Id : 0, seen ? c.Reference : "", seen ? c.Title : CmdbMap.Hidden, c.CiType, !seen,
                c.RebuildHours, seen ? c.RecoverySite : null, Procedure(c), finish.TryGetValue(id, out var f) ? f : null, critical.Contains(id));
        }
        return new ReconstructionPlan(waves.Select((w, i) => new Wave(i + 1, w.Select(Item).ToList())).ToList(), estimated, missing,
            critical.Select(id => keys[id]).ToList(), [], rto, estimated is { } total && rto is { } target && total > target, ids.Count);
    }

    /// <summary>
    /// CAR-13: continuity gaps of a service, without blocking — an application or data of its map with an RTO longer than
    /// the target RTO, or without an RTO; data with an RPO longer than the target RPO; an estimated duration beyond the target RTO.
    /// </summary>
    public static async Task<List<ContinuityIssue>> CoherenceAsync(AppDbContext db, PerimeterScope scope, int serviceId, DateTime today,
        ReconstructionPlan? plan = null)
    {
        var service = await db.Services.AsNoTracking().FirstAsync(s => s.Id == serviceId);
        var cmdb = await LoadAsync(db, [serviceId]);
        return Coherence(cmdb, scope, serviceId, service.RtoHours, service.RpoHours, plan ?? Plan(cmdb, scope, serviceId, service.RtoHours));
    }

    private static List<ContinuityIssue> Coherence(Snapshot cmdb, PerimeterScope scope, int serviceId, int? serviceRto, int? serviceRpo,
        ReconstructionPlan plan)
    {
        var nodes = cmdb.Maps[serviceId];
        var onMap = nodes.Where(n => cmdb.Cis.ContainsKey(n.Id)).Select(n => cmdb.Cis[n.Id]).ToList();
        var types = ConfigurationItem.ContinuityTypes;
        var cis = onMap.Where(c => types.Contains(c.CiType)).OrderBy(c => c.Reference).ToList();
        var keyOf = Keys(nodes, onMap.ToDictionary(c => c.Id, c => c.PerimeterId), scope);
        var issues = new List<ContinuityIssue>();
        foreach (var c in cis)
        {
            var name = Name(c, scope);
            if (serviceRto is { } rto)
            {
                if (c.RtoHours is null)
                    issues.Add(new("rto-missing", keyOf[c.Id], $"{name}: no RTO, while the service targets {rto} h."));
                else if (c.RtoHours > rto)
                    issues.Add(new("rto", keyOf[c.Id], $"{name}: RTO of {c.RtoHours} h, beyond the service's target RTO ({rto} h)."));
            }
            if (c.CiType == "Data" && serviceRpo is { } rpo && c.RpoHours > rpo)
                issues.Add(new("rpo", keyOf[c.Id], $"{name}: RPO of {c.RpoHours} h, beyond the service's target RPO ({rpo} h)."));
        }
        if (plan.ExceedsRto)
            issues.Add(new("reconstruction", null,
                $"Estimated rebuild duration of {plan.EstimatedHours:0.#} h, beyond the service's target RTO ({plan.RtoHours} h)."));
        return issues;
    }

    /// <summary>For each CI, the (non-retired) services whose map it is on (CAR-05): what it affects if it goes down.</summary>
    private static async Task<Dictionary<int, List<int>>> ServicesByCiAsync(AppDbContext db, ImpactGraph graph, IEnumerable<int> serviceIdList)
    {
        var result = new Dictionary<int, List<int>>();
        foreach (var serviceId in serviceIdList)
            foreach (var n in await CmdbMap.UpstreamOfServiceAsync(db, serviceId, graph))
                (result.TryGetValue(n.Id, out var l) ? l : result[n.Id] = []).Add(serviceId);
        return result;
    }

    public record CriticalComponent(int Id, string Reference, string Title, string CiType, int Services, string HighestCriticality,
        int? ShortestRtoHours, IReadOnlyList<string> Touches, bool Complete, IReadOnlyList<string> Missing);

    private static readonly string[] Ranks = ["Low", "Medium", "High", "Vital"];

    /// <summary>
    /// CAR-14: critical CIs of the user's perimeters — those whose loss affects a service of High criticality or a Vital
    /// application; by number of services affected, highest criticality, shortest target RTO.
    /// </summary>
    public static async Task<List<CriticalComponent>> CriticalAsync(AppDbContext db, PerimeterScope scope, DateTime today)
    {
        var graph = await ImpactGraph.LoadAsync(db);
        var services = await db.Services.AsNoTracking().Where(s => s.Status != "Retired")
            .Select(s => new { s.Id, s.Reference, s.Title, s.Criticality, s.RtoHours }).ToDictionaryAsync(s => s.Id);
        var byCi = await ServicesByCiAsync(db, graph, services.Keys);
        var retired = (await db.ConfigurationItems.AsNoTracking().Where(c => c.Status == "Retired").Select(c => c.Id).ToListAsync()).ToHashSet();
        var vital = await db.ConfigurationItems.AsNoTracking().Where(c => c.CiType == "Application" && c.Criticality == "Vital" && c.Status != "Retired")
            .Select(c => new { c.Id, c.Reference, c.Title, c.PerimeterId }).ToListAsync();
        // All the Vital applications count (CAR-08); those of a perimeter the user does not see stay anonymous.
        var vitalByCi = new Dictionary<int, List<string>>();
        foreach (var app in vital)
            foreach (var id in ImpactGraph.Traverse([app.Id], graph.Up, include: id => !retired.Contains(id)).Select(n => n.Id).Append(app.Id))
                (vitalByCi.TryGetValue(id, out var l) ? l : vitalByCi[id] = [])
                    .Add(scope.Sees(app.PerimeterId) ? $"{app.Reference} {app.Title}" : CmdbMap.Hidden);

        var candidates = byCi.Keys.Concat(vitalByCi.Keys).Distinct().ToList();
        var cis = await Cis(db, c => candidates.Contains(c.Id)).ToListAsync();
        var lastSuccess = await LastSuccessAsync(db, candidates);
        var result = new List<CriticalComponent>();
        foreach (var c in cis.Where(c => scope.Sees(c.PerimeterId) && !retired.Contains(c.Id)))
        {
            var touched = byCi.GetValueOrDefault(c.Id, []).Select(id => services[id]).ToList();
            var apps = vitalByCi.GetValueOrDefault(c.Id, []);
            if (!touched.Any(s => s.Criticality == "High") && apps.Count == 0) continue;
            var highest = apps.Count > 0 ? "Vital" : touched.Select(s => s.Criticality).MaxBy(x => Array.IndexOf(Ranks, x))!;
            var missing = new List<string>();
            if (c.RebuildHours is null) missing.Add("rebuild duration");
            if (c.ProcedureArticleId is null) missing.Add("procedure");
            var last = lastSuccess.TryGetValue(c.Id, out var d) ? d : (DateTime?)null;
            if (!(last is { } s2 && s2 > today.AddMonths(-12))) missing.Add("restoration test successful within the last 12 months");
            result.Add(new CriticalComponent(c.Id, c.Reference, c.Title, c.CiType, touched.Count, highest,
                touched.Where(s => s.RtoHours is not null).Select(s => s.RtoHours).Min(),
                touched.Select(s => $"{s.Reference} {s.Title}").Distinct().Concat(apps).ToList(), missing.Count == 0, missing));
        }
        return result.OrderByDescending(r => r.Services).ThenByDescending(r => Array.IndexOf(Ranks, r.HighestCriticality))
            .ThenBy(r => r.ShortestRtoHours ?? int.MaxValue).ThenBy(r => r.Reference).ToList();
    }

    public record RestorationDue(int Id, string Reference, string Title, int PerimeterId, string? OwnerType, string? OwnerId, DateTime? LastSuccess);

    /// <summary>
    /// CAR-17: non-retired CIs of the map of an In service service, without a successful restore test for 12 months (never
    /// tested included), oldest first; all perimeters, the console filters.
    /// </summary>
    public static async Task<List<RestorationDue>> DueAsync(AppDbContext db, DateTime today)
    {
        var graph = await ImpactGraph.LoadAsync(db);
        var serviceIds = await db.Services.AsNoTracking().Where(s => s.Status == "In service").Select(s => s.Id).ToListAsync();
        var ids = new HashSet<int>();
        foreach (var serviceId in serviceIds)
            foreach (var n in await CmdbMap.UpstreamOfServiceAsync(db, serviceId, graph)) ids.Add(n.Id);
        var lastSuccess = await LastSuccessAsync(db, ids);
        var limit = today.AddMonths(-12);
        var cis = await db.ConfigurationItems.AsNoTracking().Where(c => ids.Contains(c.Id) && c.Status != "Retired")
            .Select(c => new { c.Id, c.Reference, c.Title, c.PerimeterId, c.OwnerType, c.OwnerId }).ToListAsync();
        return cis.Select(c => new RestorationDue(c.Id, c.Reference, c.Title, c.PerimeterId, c.OwnerType, c.OwnerId,
                lastSuccess.TryGetValue(c.Id, out var d) ? d : null))
            .Where(c => c.LastSuccess is null || c.LastSuccess <= limit)
            .OrderBy(c => c.LastSuccess ?? DateTime.MinValue).ThenBy(c => c.Reference).ToList();
    }

    /// <summary>Resilience indicators (CAR-20), on perimeters: services, critical components, restore tests.</summary>
    public record Indicators(int Services, int Mapped, int WithTargets, int ExceedingRto, int Critical, int CriticalComplete,
        int Components, int TestsUpToDate);

    /// <summary>
    /// CAR-20: In service services of the perimeters (their own, or one of their CIs on the map) — mapped, with target RTO and
    /// RPO, whose estimated duration exceeds the RTO; critical components with a complete record; CIs of the perimeters on the
    /// map of one of these services, and those whose last successful test is less than 12 months old.
    /// </summary>
    public static async Task<Indicators> IndicatorsAsync(AppDbContext db, PerimeterScope scope, DateTime today)
    {
        var graph = await ImpactGraph.LoadAsync(db);
        var perimeters = await db.ConfigurationItems.AsNoTracking().Where(c => c.Status != "Retired")
            .ToDictionaryAsync(c => c.Id, c => c.PerimeterId);
        var services = await db.Services.AsNoTracking().Where(s => s.Status == "In service").ToListAsync();
        int considered = 0, mapped = 0, targets = 0, exceeding = 0;
        var components = new HashSet<int>();
        foreach (var s in services)
        {
            var map = await CmdbMap.UpstreamOfServiceAsync(db, s.Id, graph);
            var mine = map.Where(n => perimeters.TryGetValue(n.Id, out var p) && scope.Sees(p)).Select(n => n.Id).ToList();
            if (!scope.Global && !scope.Sees(s.PerimeterId) && mine.Count == 0) continue;
            considered++;
            if (map.Count > 0) mapped++;
            if (s.RtoHours is not null && s.RpoHours is not null) targets++;
            if ((await PlanAsync(db, scope, s.Id, today)).ExceedsRto) exceeding++;
            components.UnionWith(mine);
        }
        var critical = await CriticalAsync(db, scope, today);
        var last = await LastSuccessAsync(db, components);
        return new Indicators(considered, mapped, targets, exceeding, critical.Count, critical.Count(c => c.Complete),
            components.Count, components.Count(id => last.TryGetValue(id, out var d) && d > today.AddMonths(-12)));
    }
}

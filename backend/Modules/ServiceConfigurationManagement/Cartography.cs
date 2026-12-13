using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// Outage propagation graph (CFG-05, CAR-03): an edge "From → To" says that the outage of From
/// affects To. <see cref="Down"/> leads to what a CI affects (downstream), <see cref="Up"/> to what it depends on
/// (upstream). Shared by the impact view (CFG-04), service mapping (CAR-05 to CAR-07) and the degradation
/// of a service (CAR-09).
/// </summary>
public record ImpactGraph(ILookup<int, (int Next, string Type)> Down, ILookup<int, (int Next, string Type)> Up)
{
    /// <summary>Node reached: at its shortest distance, through the <c>Via</c> node and the relationship that links them.</summary>
    public record Node(int Id, int Depth, int Via, string Relation);

    public static async Task<ImpactGraph> LoadAsync(AppDbContext db)
    {
        var relations = await db.CiRelationships.AsNoTracking().Select(r => new { r.SourceId, r.TargetId, r.Type }).ToListAsync();
        var impacts = relations.Select(r => CiRelationship.FailureFlowsFromTarget(r.Type)
            ? (From: r.TargetId, To: r.SourceId, r.Type)
            : (From: r.SourceId, To: r.TargetId, r.Type)).ToList();
        return new ImpactGraph(impacts.ToLookup(a => a.From, a => (Next: a.To, a.Type)), impacts.ToLookup(a => a.To, a => (Next: a.From, a.Type)));
    }

    /// <summary>
    /// Breadth-first walk from one or more starts (distance 0, not returned): each node once, at its shortest
    /// distance, which also stops a cycle (CFG-06). <paramref name="include"/> sets nodes aside, without going
    /// through them (CIs removed from the map); <paramref name="maxDepth"/> bounds the distance.
    /// </summary>
    public static List<Node> Traverse(IEnumerable<int> starts, ILookup<int, (int Next, string Type)> edges,
        int maxDepth = int.MaxValue, Func<int, bool>? include = null)
    {
        var queue = new Queue<(int Id, int Depth)>();
        var seen = new HashSet<int>();
        foreach (var s in starts) if (seen.Add(s)) queue.Enqueue((s, 0));
        var result = new List<Node>();
        while (queue.Count > 0)
        {
            var (current, depth) = queue.Dequeue();
            if (depth >= maxDepth) continue;
            foreach (var (next, type) in edges[current])
            {
                if (include is not null && !include(next)) continue;
                if (!seen.Add(next)) continue;
                result.Add(new Node(next, depth + 1, current, type));
                queue.Enqueue((next, depth + 1));
            }
        }
        return result;
    }

    public static List<Node> Traverse(int start, ILookup<int, (int Next, string Type)> edges) => Traverse([start], edges);
}

/// <summary>CAR-01: the three tiers of the map, deduced from the CI type; the service catalogue forms Tier 2.</summary>
public static class Tiers
{
    public const int Business = 2, ApplicationsAndData = 1, Infrastructure = 0;
    public static readonly string[] Tier1Types = ["Application", "Data"];
    public static int Of(string ciType) => Tier1Types.Contains(ciType) ? ApplicationsAndData : Infrastructure;
    public static string Label(int tier) => tier switch
    {
        Business => "Tier 2 — Business",
        ApplicationsAndData => "Tier 1 — Applications and data",
        _ => "Tier 0 — Infrastructure and technical components",
    };
}

/// <summary>Node of a map: a CI or a service. A CI of another perimeter is not described (CAR-08): opaque key, identifier 0.</summary>
public record MapNode(string Key, string Kind, int Id, int Tier, string Reference, string Title, string? CiType, string Status,
    string? Criticality, bool Hidden, int Distance);

/// <summary>Edge of a map, in the direction of the relationship (source → target); "Supports" goes from a CI to a service.</summary>
public record MapEdge(string Source, string Target, string Relation);

/// <summary>
/// A map (CAR-05 to CAR-07). <c>Truncated</c>: bounded to <see cref="CmdbMap.MaxNodes"/> nodes, <c>Omitted</c> left out;
/// <c>TooMany</c> (CMDB map only): too many nodes to draw, <c>Count</c> gives them, the page asks for a filter.
/// </summary>
public record CmdbMapView(IReadOnlyList<MapNode> Nodes, IReadOnlyList<MapEdge> Edges, bool Truncated, int Omitted, bool TooMany, int Count,
    IReadOnlyList<ContinuityIssue>? Coherence = null);

/// <summary>Filters of the CMDB map (CAR-07).</summary>
public record CmdbMapFilter(int? Perimeter, string? Environment, int? Tier, string? Type, string? Criticality, int? Service);

/// <summary>CMDB maps: of a service (CAR-05), of a CI (CAR-06), of the filtered CMDB (CAR-07), with perimeters applied (CAR-08).</summary>
public static class CmdbMap
{
    public const int MaxNodes = 500;
    public const string Hidden = "CI in another perimeter";

    private record Ci(int Id, string Reference, string Title, string CiType, string Status, string? Criticality, int PerimeterId);

    /// <summary>Non-retired CIs linked directly to these services (CFG-21), per service.</summary>
    public static async Task<List<(int ServiceId, int CiId)>> SupportsAsync(AppDbContext db, IEnumerable<int> serviceIdList)
    {
        var serviceIds = serviceIdList.Distinct().ToList();
        var links = await db.ItemLinks.AsNoTracking()
            .Where(l => (l.FromType == "service" && serviceIds.Contains(l.FromId) && l.ToType == "ci")
                        || (l.ToType == "service" && serviceIds.Contains(l.ToId) && l.FromType == "ci"))
            .Select(l => l.FromType == "service" ? new { Service = l.FromId, Ci = l.ToId } : new { Service = l.ToId, Ci = l.FromId })
            .ToListAsync();
        return links.Select(l => (l.Service, l.Ci)).Distinct().ToList();
    }

    internal static async Task<HashSet<int>> RetiredAsync(AppDbContext db) =>
        (await db.ConfigurationItems.AsNoTracking().Where(c => c.Status == "Retired").Select(c => c.Id).ToListAsync()).ToHashSet();

    /// <summary>
    /// What a service depends on (CAR-05): its direct CIs (distance 1, <c>Via</c> = 0), then their upstream in the sense
    /// of CFG-05, retired CIs excluded and not gone through. Also serves the step-by-step degradation (CAR-09).
    /// </summary>
    public static async Task<List<ImpactGraph.Node>> UpstreamOfServiceAsync(AppDbContext db, int serviceId, ImpactGraph? graph = null)
    {
        var retired = await RetiredAsync(db);
        var supporting = (await SupportsAsync(db, [serviceId])).Select(s => s.CiId);
        return UpstreamOfService(supporting, retired, graph ?? await ImpactGraph.LoadAsync(db));
    }

    /// <summary>
    /// <see cref="UpstreamOfServiceAsync"/> without reading: from the CIs linked to the service, the retired CIs and the
    /// graph already read, to compute the map of several services on a single read of the CMDB (#565).
    /// </summary>
    public static List<ImpactGraph.Node> UpstreamOfService(IEnumerable<int> supporting, IReadOnlySet<int> retired, ImpactGraph graph)
    {
        var direct = supporting.Where(id => !retired.Contains(id)).Distinct().OrderBy(id => id).ToList();
        var further = ImpactGraph.Traverse(direct, graph.Up, include: id => !retired.Contains(id));
        return direct.Select(id => new ImpactGraph.Node(id, 1, 0, "Supports"))
            .Concat(further.Select(n => n with { Depth = n.Depth + 1 })).ToList();
    }

    /// <summary>CAR-05: map of a service.</summary>
    public static async Task<CmdbMapView> OfServiceAsync(AppDbContext db, PerimeterScope scope, int serviceId)
    {
        var nodes = await UpstreamOfServiceAsync(db, serviceId);
        var distances = nodes.ToDictionary(n => n.Id, n => n.Depth);
        return await BuildAsync(db, scope, distances, [serviceId], limit: true);
    }

    /// <summary>CAR-06: map of a CI, its upstream and downstream down to <paramref name="depth"/>, and the services affected (CFG-21).</summary>
    public static async Task<CmdbMapView> OfCiAsync(AppDbContext db, PerimeterScope scope, int ciId, int depth)
    {
        var retired = await RetiredAsync(db);
        var graph = await ImpactGraph.LoadAsync(db);
        var up = ImpactGraph.Traverse([ciId], graph.Up, depth, id => !retired.Contains(id));
        var down = ImpactGraph.Traverse([ciId], graph.Down, depth, id => !retired.Contains(id));
        var distances = new Dictionary<int, int> { [ciId] = 0 };
        foreach (var n in up.Concat(down).OrderBy(n => n.Depth)) distances.TryAdd(n.Id, n.Depth);
        // CFG-21: the services affected if this CI goes down, its own and those of its downstream on the map.
        var touching = down.Select(n => n.Id).Append(ciId).ToHashSet();
        var serviceIds = (await ServicesOfAsync(db, touching)).Select(s => s.ServiceId).Distinct().ToList();
        return await BuildAsync(db, scope, distances, serviceIds, limit: true, serviceEdgesFrom: touching);
    }

    /// <summary>CAR-07: the CMDB of the user's perimeters, filtered; beyond the bound, the number only.</summary>
    public static async Task<CmdbMapView> OfCmdbAsync(AppDbContext db, PerimeterScope scope, CmdbMapFilter f)
    {
        var q = db.ConfigurationItems.AsNoTracking().Where(c => c.Status != "Retired");
        if (!scope.Global) { var ids = scope.Ids.ToList(); q = q.Where(c => ids.Contains(c.PerimeterId)); }
        if (f.Perimeter is { } p) q = q.Where(c => c.PerimeterId == p);
        if (!string.IsNullOrWhiteSpace(f.Environment)) q = q.Where(c => c.Environment == f.Environment);
        if (!string.IsNullOrWhiteSpace(f.Type)) q = q.Where(c => c.CiType == f.Type);
        if (!string.IsNullOrWhiteSpace(f.Criticality)) q = q.Where(c => c.Criticality == f.Criticality);
        var cis = await q.Select(c => new { c.Id, c.CiType }).ToListAsync();
        if (f.Service is { } serviceId)
        {
            var inService = (await UpstreamOfServiceAsync(db, serviceId)).Select(n => n.Id).ToHashSet();
            cis = cis.Where(c => inService.Contains(c.Id)).ToList();
        }
        var withCis = f.Tier is null or Tiers.ApplicationsAndData or Tiers.Infrastructure;
        if (f.Tier is { } tier) cis = cis.Where(c => tier != Tiers.Business && Tiers.Of(c.CiType) == tier).ToList();
        var allIds = cis.Select(c => c.Id).ToHashSet();
        // Tier 2: the services linked to these CIs; with the Tier 2 filter alone, those linked to a CI of the perimeters.
        var withServices = f.Tier is null or Tiers.Business;
        var serviceIds = new List<int>();
        if (withServices)
        {
            var anchor = withCis ? allIds : (await ScopedCiIdsAsync(db, scope)).ToHashSet();
            serviceIds = (await ServicesOfAsync(db, anchor)).Select(s => s.ServiceId).Distinct().ToList();
            if (f.Service is { } only) serviceIds = serviceIds.Where(s => s == only).ToList();
        }
        var count = allIds.Count + serviceIds.Count;
        if (count > MaxNodes) return new CmdbMapView([], [], false, 0, true, count);
        return await BuildAsync(db, scope, allIds.ToDictionary(id => id, _ => 0), serviceIds, limit: false,
            serviceEdgesFrom: withCis ? allIds : null);
    }

    private static async Task<List<int>> ScopedCiIdsAsync(AppDbContext db, PerimeterScope scope)
    {
        var q = db.ConfigurationItems.AsNoTracking().Where(c => c.Status != "Retired");
        if (!scope.Global) { var ids = scope.Ids.ToList(); q = q.Where(c => ids.Contains(c.PerimeterId)); }
        return await q.Select(c => c.Id).ToListAsync();
    }

    private static async Task<List<(int ServiceId, int CiId)>> ServicesOfAsync(AppDbContext db, IEnumerable<int> ciIdList)
    {
        var ciIds = ciIdList.Distinct().ToList();
        var links = await db.ItemLinks.AsNoTracking()
            .Where(l => (l.FromType == "ci" && ciIds.Contains(l.FromId) && l.ToType == "service")
                        || (l.ToType == "ci" && ciIds.Contains(l.ToId) && l.FromType == "service"))
            .Select(l => l.FromType == "service" ? new { Service = l.FromId, Ci = l.ToId } : new { Service = l.ToId, Ci = l.FromId })
            .ToListAsync();
        return links.Select(l => (l.Service, l.Ci)).Distinct().ToList();
    }

    /// <summary>
    /// Nodes and edges: the given CIs (with their distance), the given services, the relationships between these CIs and
    /// the "Supports" links from a CI of the map to a service of the map (from <paramref name="serviceEdgesFrom"/> only,
    /// if given). <paramref name="limit"/>: at most <see cref="MaxNodes"/> nodes, the closest first.
    /// </summary>
    private static async Task<CmdbMapView> BuildAsync(AppDbContext db, PerimeterScope scope, Dictionary<int, int> distances,
        List<int> serviceIds, bool limit, HashSet<int>? serviceEdgesFrom = null)
    {
        var total = distances.Count + serviceIds.Count;
        var kept = distances.OrderBy(d => d.Value).ThenBy(d => d.Key).Select(d => d.Key).ToList();
        var omitted = 0;
        if (limit && total > MaxNodes)
        {
            var room = Math.Max(0, MaxNodes - serviceIds.Count);
            omitted = kept.Count - room;
            kept = kept.Take(room).ToList();
        }
        var keptSet = kept.ToHashSet();
        var cis = (await db.ConfigurationItems.AsNoTracking().Where(c => keptSet.Contains(c.Id))
                .Select(c => new Ci(c.Id, c.Reference, c.Title, c.CiType, c.Status, c.Criticality, c.PerimeterId)).ToListAsync())
            .ToDictionary(c => c.Id);
        var services = await db.Services.AsNoTracking().Where(s => serviceIds.Contains(s.Id))
            .Select(s => new { s.Id, s.Reference, s.Title, s.Status, s.Criticality }).ToListAsync();

        var keys = new Dictionary<int, string>();
        var hiddenCount = 0;
        var nodes = new List<MapNode>();
        foreach (var s in services.OrderBy(s => s.Title))
            nodes.Add(new MapNode($"service:{s.Id}", "service", s.Id, Tiers.Business, s.Reference, s.Title, null, s.Status, s.Criticality, false, 0));
        foreach (var id in kept)
        {
            if (!cis.TryGetValue(id, out var c)) continue;
            var seen = scope.Sees(c.PerimeterId);
            var key = seen ? $"ci:{c.Id}" : $"hidden:{++hiddenCount}";
            keys[c.Id] = key;
            nodes.Add(seen
                ? new MapNode(key, "ci", c.Id, Tiers.Of(c.CiType), c.Reference, c.Title, c.CiType, c.Status, c.Criticality, false, distances[id])
                : new MapNode(key, "ci", 0, Tiers.Of(c.CiType), "", Hidden, c.CiType, c.Status, null, true, distances[id]));
        }

        var relations = await db.CiRelationships.AsNoTracking()
            .Where(r => keptSet.Contains(r.SourceId) && keptSet.Contains(r.TargetId))
            .Select(r => new { r.SourceId, r.TargetId, r.Type }).ToListAsync();
        var edges = relations.Where(r => keys.ContainsKey(r.SourceId) && keys.ContainsKey(r.TargetId))
            .OrderBy(r => r.SourceId).ThenBy(r => r.TargetId).ThenBy(r => r.Type)
            .Select(r => new MapEdge(keys[r.SourceId], keys[r.TargetId], r.Type)).ToList();
        var shown = services.Select(s => s.Id).ToHashSet();
        var supports = await ServicesOfAsync(db, keptSet);
        edges.AddRange(supports.Where(s => shown.Contains(s.ServiceId) && keys.ContainsKey(s.CiId)
                                           && (serviceEdgesFrom is null || serviceEdgesFrom.Contains(s.CiId)))
            .OrderBy(s => s.CiId).ThenBy(s => s.ServiceId)
            .Select(s => new MapEdge(keys[s.CiId], $"service:{s.ServiceId}", "Supports")));
        return new CmdbMapView(nodes, edges, omitted > 0, omitted, false, nodes.Count);
    }
}

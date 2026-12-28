using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Perimeters;

namespace Tafarina.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// Graphe de propagation des pannes (CFG-05, CAR-03) : un arc « From → To » dit que la panne de From
/// touche To. <see cref="Down"/> mène à ce qu'un CI touche (aval), <see cref="Up"/> à ce dont il dépend
/// (amont). Partagé par la vue d'impact (CFG-04), la cartographie (CAR-05 à CAR-07) et la dégradation
/// d'un service (CAR-09).
/// </summary>
public record ImpactGraph(ILookup<int, (int Next, string Type)> Down, ILookup<int, (int Next, string Type)> Up)
{
    /// <summary>Nœud atteint : à sa plus courte distance, par le nœud <c>Via</c> et la relation qui les lie.</summary>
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
    /// Parcours en largeur depuis un ou plusieurs départs (distance 0, non rendus) : chaque nœud une fois, à sa plus
    /// courte distance, ce qui arrête aussi un cycle (CFG-06). <paramref name="include"/> écarte des nœuds, sans les
    /// traverser (CI retirés de la cartographie) ; <paramref name="maxDepth"/> borne la distance.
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

/// <summary>CAR-01 : les trois tiers de la carte, déduits du type du CI ; le catalogue des services forme le Tier 2.</summary>
public static class Tiers
{
    public const int Business = 2, ApplicationsAndData = 1, Infrastructure = 0;
    public static readonly string[] Tier1Types = ["Application", "Données"];
    public static int Of(string ciType) => Tier1Types.Contains(ciType) ? ApplicationsAndData : Infrastructure;
    public static string Label(int tier) => tier switch
    {
        Business => "Tier 2 — Métier",
        ApplicationsAndData => "Tier 1 — Applications et données",
        _ => "Tier 0 — Infrastructure et composants techniques",
    };
}

/// <summary>Nœud d'une carte : un CI ou un service. Un CI d'un autre périmètre n'est pas décrit (CAR-08) : clé opaque, identifiant 0.</summary>
public record MapNode(string Key, string Kind, int Id, int Tier, string Reference, string Title, string? CiType, string Status,
    string? Criticality, bool Hidden, int Distance);

/// <summary>Arête d'une carte, dans le sens de la relation (source → cible) ; « Supporte » va d'un CI à un service.</summary>
public record MapEdge(string Source, string Target, string Relation);

/// <summary>
/// Une carte (CAR-05 à CAR-07). <c>Truncated</c> : bornée à <see cref="CmdbMap.MaxNodes"/> nœuds, <c>Omitted</c> en moins ;
/// <c>TooMany</c> (carte de la CMDB seulement) : trop de nœuds pour dessiner, <c>Count</c> les donne, la page demande un filtre.
/// </summary>
public record CmdbMapView(IReadOnlyList<MapNode> Nodes, IReadOnlyList<MapEdge> Edges, bool Truncated, int Omitted, bool TooMany, int Count,
    IReadOnlyList<ContinuityIssue>? Coherence = null);

/// <summary>Filtres de la carte de la CMDB (CAR-07).</summary>
public record CmdbMapFilter(int? Perimeter, string? Environment, int? Tier, string? Type, string? Criticality, int? Service);

/// <summary>Cartes de la CMDB : d'un service (CAR-05), d'un CI (CAR-06), de la CMDB filtrée (CAR-07), aux périmètres appliqués (CAR-08).</summary>
public static class CmdbMap
{
    public const int MaxNodes = 500;
    public const string Hidden = "CI d'un autre périmètre";

    /// <summary>
    /// CAR-05 : la carte d'un service qui repose sur <paramref name="ciCount"/> CI est-elle tronquée ? Le service compte parmi
    /// ses nœuds : à <see cref="MaxNodes"/> CI, elle l'est déjà (#744).
    /// </summary>
    public static bool ServiceMapTruncated(int ciCount) => ciCount + 1 > MaxNodes;

    private record Ci(int Id, string Reference, string Title, string CiType, string Status, string? Criticality, int PerimeterId);

    /// <summary>CI non retirés reliés directement à ces services (CFG-21), par service.</summary>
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
        (await db.ConfigurationItems.AsNoTracking().Where(c => c.Status == "Retiré").Select(c => c.Id).ToListAsync()).ToHashSet();

    /// <summary>
    /// Ce dont un service dépend (CAR-05) : ses CI directs (distance 1, <c>Via</c> = 0), puis leur amont au sens de
    /// CFG-05, CI retirés exclus et non traversés. Sert aussi la dégradation de proche en proche (CAR-09).
    /// </summary>
    public static async Task<List<ImpactGraph.Node>> UpstreamOfServiceAsync(AppDbContext db, int serviceId, ImpactGraph? graph = null)
    {
        var retired = await RetiredAsync(db);
        var supporting = (await SupportsAsync(db, [serviceId])).Select(s => s.CiId);
        return UpstreamOfService(supporting, retired, graph ?? await ImpactGraph.LoadAsync(db));
    }

    /// <summary>
    /// <see cref="UpstreamOfServiceAsync"/> sans lecture : à partir des CI reliés au service, des CI retirés et du graphe
    /// déjà lus, pour calculer la carte de plusieurs services sur une seule lecture de la CMDB (#565).
    /// </summary>
    public static List<ImpactGraph.Node> UpstreamOfService(IEnumerable<int> supporting, IReadOnlySet<int> retired, ImpactGraph graph)
    {
        var direct = supporting.Where(id => !retired.Contains(id)).Distinct().OrderBy(id => id).ToList();
        var further = ImpactGraph.Traverse(direct, graph.Up, include: id => !retired.Contains(id));
        return direct.Select(id => new ImpactGraph.Node(id, 1, 0, "Supporte"))
            .Concat(further.Select(n => n with { Depth = n.Depth + 1 })).ToList();
    }

    /// <summary>CAR-05 : carte d'un service.</summary>
    public static async Task<CmdbMapView> OfServiceAsync(AppDbContext db, PerimeterScope scope, int serviceId)
    {
        var nodes = await UpstreamOfServiceAsync(db, serviceId);
        var distances = nodes.ToDictionary(n => n.Id, n => n.Depth);
        return await BuildAsync(db, scope, distances, [serviceId], limit: true);
    }

    /// <summary>CAR-06 : carte d'un CI, son amont et son aval jusqu'à <paramref name="depth"/>, et les services touchés (CFG-21).</summary>
    public static async Task<CmdbMapView> OfCiAsync(AppDbContext db, PerimeterScope scope, int ciId, int depth)
    {
        var retired = await RetiredAsync(db);
        var graph = await ImpactGraph.LoadAsync(db);
        var up = ImpactGraph.Traverse([ciId], graph.Up, depth, id => !retired.Contains(id));
        var down = ImpactGraph.Traverse([ciId], graph.Down, depth, id => !retired.Contains(id));
        var distances = new Dictionary<int, int> { [ciId] = 0 };
        foreach (var n in up.Concat(down).OrderBy(n => n.Depth)) distances.TryAdd(n.Id, n.Depth);
        // CFG-21 : les services touchés si ce CI tombe, les siens et ceux de son aval sur la carte.
        var touching = down.Select(n => n.Id).Append(ciId).ToHashSet();
        var serviceIds = (await ServicesOfAsync(db, touching)).Select(s => s.ServiceId).Distinct().ToList();
        return await BuildAsync(db, scope, distances, serviceIds, limit: true, serviceEdgesFrom: touching);
    }

    /// <summary>CAR-07 : la CMDB des périmètres de l'utilisateur, filtrée ; au-delà de la borne, le nombre seul.</summary>
    public static async Task<CmdbMapView> OfCmdbAsync(AppDbContext db, PerimeterScope scope, CmdbMapFilter f)
    {
        var q = db.ConfigurationItems.AsNoTracking().Where(c => c.Status != "Retiré");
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
        // Le Tier 2 : les services reliés à ces CI ; avec le filtre Tier 2 seul, ceux reliés à un CI des périmètres.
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
        var q = db.ConfigurationItems.AsNoTracking().Where(c => c.Status != "Retiré");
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
    /// Nœuds et arêtes : les CI donnés (avec leur distance), les services donnés, les relations entre ces CI et les liens
    /// « Supporte » d'un CI de la carte vers un service de la carte (depuis <paramref name="serviceEdgesFrom"/> seulement,
    /// s'il est donné). <paramref name="limit"/> : au plus <see cref="MaxNodes"/> nœuds, les plus proches d'abord.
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
            .Select(s => new MapEdge(keys[s.CiId], $"service:{s.ServiceId}", "Supporte")));
        return new CmdbMapView(nodes, edges, omitted > 0, omitted, false, nodes.Count);
    }
}

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Perimeters;

namespace Tafarina.Api.Modules.ServiceConfigurationManagement;

/// <summary>Procédure de reconstruction citée : un article de connaissance, ou « Article d'un autre périmètre ».</summary>
public record ProcedureRef(int Id, string Reference, string Title, bool Hidden);

/// <summary>
/// Un CI d'une vague de reconstruction (CAR-16), avec sa fin au plus tôt quand les durées sont connues (CAR-18) ; dans le
/// dossier hors ligne seulement (SCM-42), un CI d'un cycle partage sa vague avec les autres CI du cycle (<c>InCycle</c>).
/// </summary>
public record WaveItem(string Key, int Id, string Reference, string Title, string CiType, bool Hidden, decimal? RebuildHours,
    string? RecoverySite, ProcedureRef? Procedure, decimal? EarliestFinish, bool Critical, bool InCycle = false);

public record Wave(int Number, IReadOnlyList<WaveItem> Items);

/// <summary>
/// Un CI du plan d'exécution d'un exercice (SCM-12) : sa vague dans l'ordre de reconstruction de l'ensemble des cartes des
/// services visés, son appartenance à un cycle, ce que sa fiche de reconstruction donne (CAR-15), les services visés qu'il
/// sert et les CI à reconstruire avant lui. Rien n'y est masqué : la lecture du plan applique CAR-08.
/// </summary>
public record ExecutionItem(int CiId, int PerimeterId, string Reference, string Title, int Wave, bool InCycle, decimal? RebuildHours,
    string? RecoverySite, int? ProcedureArticleId, string? ProcedureTitle, IReadOnlyList<int> ServiceIds, IReadOnlyList<int> Prerequisites);

/// <summary>Écart de continuité d'un service (CAR-13) : nature, CI en cause (clé de la carte), message.</summary>
public record ContinuityIssue(string Kind, string? Key, string Message);

/// <summary>
/// Plan de reconstruction d'un service (CAR-16, CAR-18) : vagues, durée estimée par le chemin critique (null si une durée
/// manque), CI sans durée, chemin critique, cycle éventuel (alors aucune vague), RTO cible et dépassement.
/// </summary>
public record ReconstructionPlan(IReadOnlyList<Wave> Waves, decimal? EstimatedHours, IReadOnlyList<string> MissingDurations,
    IReadOnlyList<string> CriticalPath, IReadOnlyList<string> Cycle, int? RtoHours, bool ExceedsRto, int Count);

/// <summary>
/// Résilience (F19, étape 3) : ordre et durée de reconstruction d'un service (CAR-16, CAR-18), cohérence de sa continuité
/// (CAR-13), composants critiques (CAR-14), tests de restauration à refaire (CAR-17). Tout se calcule sur la CMDB.
/// </summary>
public static class Resilience
{
    public const string HiddenArticle = "Article d'un autre périmètre";

    private record Ci(int Id, string Reference, string Title, string CiType, int PerimeterId, string? Criticality, int? RtoHours, int? RpoHours,
        decimal? RebuildHours, string? RecoverySite, int? ProcedureArticleId, string? OwnerType, string? OwnerId);

    /// <summary>CI filtrés puis projetés : le filtre passe avant la projection, pour que la base le traduise.</summary>
    private static IQueryable<Ci> Cis(AppDbContext db, Expression<Func<ConfigurationItem, bool>> where) => db.ConfigurationItems.AsNoTracking()
        .Where(where).Select(c => new Ci(c.Id, c.Reference, c.Title, c.CiType, c.PerimeterId, c.Criticality, c.RtoHours, c.RpoHours,
            c.RebuildHours, c.RecoverySite, c.ProcedureArticleId, c.OwnerType, c.OwnerId));

    /// <summary>Nom d'un CI pour l'utilisateur : sa référence et son titre, ou « CI d'un autre périmètre » (CAR-08).</summary>
    private static string Name(Ci c, PerimeterScope scope) => scope.Sees(c.PerimeterId) ? $"{c.Reference} {c.Title}" : CmdbMap.Hidden;

    /// <summary>Clés des nœuds, numérotées comme celles de la carte (CmdbMap) : par distance, puis identifiant.</summary>
    private static Dictionary<int, string> Keys(IEnumerable<ImpactGraph.Node> nodes, IReadOnlyDictionary<int, int> perimeters, PerimeterScope scope)
    {
        var keys = new Dictionary<int, string>();
        var hidden = 0;
        foreach (var n in nodes.OrderBy(n => n.Depth).ThenBy(n => n.Id))
            if (perimeters.TryGetValue(n.Id, out var p)) keys[n.Id] = scope.Sees(p) ? $"ci:{n.Id}" : $"hidden:{++hidden}";
        return keys;
    }

    /// <summary>Dernier test de restauration réussi de chaque CI donné.</summary>
    public static async Task<Dictionary<int, DateTime>> LastSuccessAsync(AppDbContext db, IEnumerable<int> ciIdList)
    {
        var ids = ciIdList.Distinct().ToList();
        return (await db.RestorationTests.AsNoTracking().Where(t => ids.Contains(t.ConfigurationItemId) && t.Result == "Réussi")
                .GroupBy(t => t.ConfigurationItemId).Select(g => new { Id = g.Key, Last = g.Max(t => t.TestedOn) }).ToListAsync())
            .ToDictionary(x => x.Id, x => x.Last);
    }

    /// <summary>CAR-15 : fiche complète — durée, procédure et test réussi depuis moins de 12 mois.</summary>
    public static bool Complete(decimal? rebuildHours, int? procedure, DateTime? lastSuccess, DateTime today) =>
        rebuildHours is not null && procedure is not null && lastSuccess is { } s && s > today.AddMonths(-12);

    /// <summary>
    /// Les CI de <paramref name="remaining"/> qui font partie d'un cycle (CAR-16, SCM-12), en temps linéaire par les
    /// composantes fortement connexes (Tarjan itératif). Un CI revient sur lui-même si et seulement si sa composante
    /// compte au moins deux nœuds ou s'il porte une boucle directe.
    /// </summary>
    public static HashSet<int> CycleNodes(IReadOnlyDictionary<int, HashSet<int>> remaining)
    {
        var nodes = remaining.Keys.ToArray();
        var count = nodes.Length;
        var indexOf = new Dictionary<int, int>(count);
        for (var i = 0; i < count; i++) indexOf[nodes[i]] = i;

        var adj = new int[count][];
        var selfLoops = new bool[count];
        for (var i = 0; i < count; i++)
        {
            var prereqs = remaining[nodes[i]];
            var list = new List<int>(prereqs.Count);
            foreach (var p in prereqs)
            {
                if (p == nodes[i]) { selfLoops[i] = true; continue; }
                if (indexOf.TryGetValue(p, out var j)) list.Add(j);
            }
            adj[i] = [.. list];
        }

        var index = new int[count];
        Array.Fill(index, -1);
        var lowlink = new int[count];
        var onStack = new bool[count];
        var tarjan = new Stack<int>();
        var frames = new Stack<(int Node, int Next)>();
        var result = new HashSet<int>();
        var nextIndex = 0;

        for (var start = 0; start < count; start++)
        {
            if (index[start] != -1) continue;
            index[start] = lowlink[start] = nextIndex++;
            tarjan.Push(start);
            onStack[start] = true;
            frames.Push((start, 0));

            while (frames.Count > 0)
            {
                var (v, next) = frames.Pop();
                if (next < adj[v].Length)
                {
                    frames.Push((v, next + 1));
                    var w = adj[v][next];
                    if (index[w] == -1)
                    {
                        index[w] = lowlink[w] = nextIndex++;
                        tarjan.Push(w);
                        onStack[w] = true;
                        frames.Push((w, 0));
                    }
                    else if (onStack[w] && index[w] < lowlink[v])
                    {
                        lowlink[v] = index[w];
                    }
                }
                else
                {
                    if (lowlink[v] == index[v])
                    {
                        var component = new List<int>();
                        int w;
                        do
                        {
                            w = tarjan.Pop();
                            onStack[w] = false;
                            component.Add(w);
                        } while (w != v);
                        if (component.Count >= 2 || (component.Count == 1 && selfLoops[v]))
                            foreach (var member in component) result.Add(nodes[member]);
                    }
                    if (frames.Count > 0)
                    {
                        var parent = frames.Peek().Node;
                        if (lowlink[v] < lowlink[parent]) lowlink[parent] = lowlink[v];
                    }
                }
            }
        }
        return result;
    }

    private record Article(int Id, string Reference, string Title, string Status, int PerimeterId);

    /// <summary>
    /// La CMDB lue une fois pour un ou plusieurs services : graphe, carte de chaque service, fiches des CI de ces cartes et
    /// procédures qu'elles citent. Plan et cohérence se calculent ensuite en mémoire : un nombre de requêtes fixe, quel que
    /// soit le nombre de services (#565 : la liste de continuité relisait la carte par service, ≈ 23 ms chacun).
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

    /// <summary>
    /// CAR-13, CAR-16, CAR-18 pour plusieurs services, service par service : la CMDB et les fiches lues une fois (#565), puis la carte, le plan et les
    /// écarts d'un service calculés, remis à <paramref name="keep"/>, et abandonnés avant le service suivant. Garder les cartes
    /// et les plans de tous les services à la fois tenait, sur une grande CMDB, une copie de presque toute la CMDB par service
    /// (liste de continuité des services) ; <paramref name="keep"/> ne garde que ce dont l'appelant a besoin.
    /// </summary>
    public static async Task<List<T>> ContinuityAsync<T>(AppDbContext db, PerimeterScope scope,
        IReadOnlyList<ServiceLevelManagement.ItService> services,
        Func<ServiceLevelManagement.ItService, ReconstructionPlan, List<ContinuityIssue>, T> keep)
    {
        var shared = await LoadSharedAsync(db, services.Select(s => s.Id));
        var result = new List<T>(services.Count);
        foreach (var s in services)
        {
            var cmdb = shared.For(s.Id);
            var plan = Plan(cmdb, scope, s.Id, s.RtoHours);
            result.Add(keep(s, plan, Coherence(cmdb, scope, s.Id, s.RtoHours, s.RpoHours, plan)));
        }
        return result;
    }

    /// <summary>
    /// Ce que plusieurs services partagent : graphe, CI retirés, appuis, fiches des CI de leurs cartes et procédures citées,
    /// lus une fois. Un premier parcours de chaque carte ne garde que les identifiants ; <see cref="For"/> recalcule la carte
    /// d'un seul service, que l'appelant abandonne avant le suivant.
    /// </summary>
    private sealed record Shared(ImpactGraph Graph, HashSet<int> Retired, ILookup<int, int> Supporting, Dictionary<int, Ci> Cis,
        Dictionary<int, Article> Articles)
    {
        public Snapshot For(int serviceId) =>
            new(Graph, new() { [serviceId] = CmdbMap.UpstreamOfService(Supporting[serviceId], Retired, Graph) }, Cis, Articles);
    }

    private static async Task<Shared> LoadSharedAsync(AppDbContext db, IEnumerable<int> serviceIdList)
    {
        var serviceIds = serviceIdList.Distinct().ToList();
        var graph = await ImpactGraph.LoadAsync(db);
        var retired = await CmdbMap.RetiredAsync(db);
        var supporting = (await CmdbMap.SupportsAsync(db, serviceIds)).ToLookup(s => s.ServiceId, s => s.CiId);
        var idList = new HashSet<int>();
        foreach (var id in serviceIds)
            foreach (var n in CmdbMap.UpstreamOfService(supporting[id], retired, graph)) idList.Add(n.Id);
        var ids = idList.ToList();
        var cis = (await Cis(db, c => ids.Contains(c.Id)).ToListAsync()).ToDictionary(c => c.Id);
        var articleIds = cis.Values.Where(c => c.ProcedureArticleId is not null).Select(c => c.ProcedureArticleId!.Value).Distinct().ToList();
        var articles = await db.KnowledgeArticles.AsNoTracking().Where(a => articleIds.Contains(a.Id))
            .Select(a => new Article(a.Id, a.Reference, a.Title, a.Status, a.PerimeterId)).ToDictionaryAsync(a => a.Id);
        return new Shared(graph, retired, supporting, cis, articles);
    }

    /// <summary>
    /// Ce que la carte d'un service dit de sa préparation (SCM-34) : nombre de CI, carte tronquée (CAR-05), plan (CAR-16,
    /// CAR-18), CI sans procédure et CI sans test de restauration réussi depuis moins de 12 mois (CAR-17), nommés selon CAR-08 ;
    /// périmètres des CI de la carte, qui rattachent le service à un périmètre comme pour CAR-19.
    /// </summary>
    public record Preparation(int Count, bool Truncated, ReconstructionPlan Plan, IReadOnlyList<string> MissingProcedures,
        IReadOnlyList<string> Untested, IReadOnlySet<int> Perimeters);

    /// <summary>SCM-34 pour plusieurs services sur une seule lecture de la CMDB et des tests de restauration (#565).</summary>
    public static Task<List<Preparation>> PreparationAsync(AppDbContext db, PerimeterScope scope,
        IReadOnlyList<ServiceLevelManagement.ItService> services, DateTime today) => PreparationAsync(db, scope, services, today, (_, p) => p);

    /// <summary>
    /// SCM-34 service par service : la CMDB, les fiches et les tests de restauration lus une fois (#565), puis la carte, le plan
    /// et les listes de noms d'un service calculés, remis à <paramref name="keep"/>, et abandonnés avant le service suivant. Sur
    /// une grande CMDB, la carte d'un service compte des milliers de CI : garder celles de tous les services à la fois, leurs
    /// plans et leurs noms épuisait la mémoire de l'API (onglet Continuité du reporting). <paramref name="keep"/> ne garde que
    /// ce dont l'appelant a besoin.
    /// </summary>
    public static async Task<List<T>> PreparationAsync<T>(AppDbContext db, PerimeterScope scope,
        IReadOnlyList<ServiceLevelManagement.ItService> services, DateTime today, Func<ServiceLevelManagement.ItService, Preparation, T> keep)
    {
        var shared = await LoadSharedAsync(db, services.Select(s => s.Id));
        var lastSuccess = await LastSuccessAsync(db, shared.Cis.Keys);
        var limit = today.AddMonths(-12);
        var result = new List<T>(services.Count);
        foreach (var s in services)
            result.Add(keep(s, Prepare(shared.For(s.Id), scope, s, lastSuccess, limit)));
        return result;
    }

    private static Preparation Prepare(Snapshot cmdb, PerimeterScope scope, ServiceLevelManagement.ItService s, Dictionary<int, DateTime> lastSuccess,
        DateTime limit)
    {
        var cis = cmdb.Maps[s.Id].Where(n => cmdb.Cis.ContainsKey(n.Id)).Select(n => cmdb.Cis[n.Id]).ToList();
        List<string> Names(Func<Ci, bool> where) => cis.Where(where).Select(c => Name(c, scope)).OrderBy(x => x).ToList();
        return new Preparation(cis.Count, CmdbMap.ServiceMapTruncated(cis.Count), Plan(cmdb, scope, s.Id, s.RtoHours),
            Names(c => c.ProcedureArticleId is null), Names(c => !(lastSuccess.TryGetValue(c.Id, out var d) && d > limit)),
            cis.Select(c => c.PerimeterId).ToHashSet());
    }

    /// <summary>
    /// CAR-16, CAR-18 : les CI de la carte du service, en vagues (un CI après tout ce dont il dépend, CFG-05) ; la durée
    /// estimée est la plus longue chaîne de durées, une vague se reconstruisant en parallèle. Un cycle : aucun ordre. Avec
    /// <paramref name="groupCycles"/> (dossier hors ligne, SCM-42), les CI du cycle partagent une vague, signalée, comme au plan
    /// d'exécution d'un exercice (SCM-12), et le calcul reprend après eux ; la durée estimée reste alors inconnue.
    /// </summary>
    public static async Task<ReconstructionPlan> PlanAsync(AppDbContext db, PerimeterScope scope, int serviceId, DateTime today, bool groupCycles = false)
    {
        var service = await db.Services.AsNoTracking().FirstAsync(s => s.Id == serviceId);
        return Plan(await LoadAsync(db, [serviceId]), scope, serviceId, service.RtoHours, groupCycles);
    }

    /// <summary>
    /// CAR-16, CAR-18 pour plusieurs services sur une seule lecture de la CMDB (#1014 : le dossier hors ligne relisait la
    /// CMDB service par service) ; <paramref name="groupCycles"/> comme pour <see cref="PlanAsync"/>. Un plan par service,
    /// dans l'ordre de <paramref name="services"/>.
    /// </summary>
    public static async Task<List<ReconstructionPlan>> PlansAsync(AppDbContext db, PerimeterScope scope,
        IReadOnlyList<ServiceLevelManagement.ItService> services, bool groupCycles = false)
    {
        var shared = await LoadSharedAsync(db, services.Select(s => s.Id));
        return services.Select(s => Plan(shared.For(s.Id), scope, s.Id, s.RtoHours, groupCycles)).ToList();
    }

    private static ReconstructionPlan Plan(Snapshot cmdb, PerimeterScope scope, int serviceId, int? rto, bool groupCycles = false)
    {
        var graph = cmdb.Graph;
        var nodes = cmdb.Maps[serviceId];
        var ids = nodes.Select(n => n.Id).ToHashSet();
        var cis = ids.Where(cmdb.Cis.ContainsKey).ToDictionary(id => id, id => cmdb.Cis[id]);
        // Prérequis : la panne de « from » touche « to », donc « from » se reconstruit avant « to ».
        var prereqs = ids.ToDictionary(id => id, _ => new HashSet<int>());
        foreach (var id in ids)
            foreach (var (next, _) in graph.Down[id])
                if (ids.Contains(next) && next != id) prereqs[next].Add(id);

        // Vagues (Kahn) : la vague 1 n'a pas de prérequis.
        var remaining = prereqs.ToDictionary(p => p.Key, p => new HashSet<int>(p.Value));
        var waves = new List<List<int>>();
        var inCycle = new HashSet<int>();
        while (remaining.Count > 0)
        {
            var ready = remaining.Where(r => r.Value.Count == 0).Select(r => r.Key).OrderBy(id => cis[id].Reference).ToList();
            if (ready.Count == 0)
            {
                if (!groupCycles) break;
                // Les CI qui reviennent sur eux-mêmes ; à défaut (ne devrait pas arriver), tout ce qui reste.
                ready = CycleNodes(remaining).OrderBy(id => cis[id].Reference).ToList();
                if (ready.Count == 0) ready = remaining.Keys.OrderBy(id => cis[id].Reference).ToList();
                inCycle.UnionWith(ready);
            }
            waves.Add(ready);
            foreach (var id in ready) remaining.Remove(id);
            foreach (var pending in remaining.Values) pending.ExceptWith(ready);
        }
        var keys = Keys(nodes, cis.ToDictionary(c => c.Key, c => c.Value.PerimeterId), scope);
        if (remaining.Count > 0)
            // Kahn laisse aussi l'aval du cycle (ce qui en dépend) : CAR-16 ne nomme que les CI qui reviennent sur eux-mêmes.
            return new ReconstructionPlan([], null, [], [], CycleNodes(remaining).Select(id => Name(cis[id], scope)).OrderBy(x => x).ToList(),
                rto, false, ids.Count);

        // CAR-18 : fin au plus tôt de chaque CI ; sans durée, l'estimation est incomplète.
        var missing = cis.Values.Where(c => c.RebuildHours is null).Select(c => Name(c, scope)).OrderBy(x => x).ToList();
        var finish = new Dictionary<int, decimal>();
        // Un cycle regroupé n'a pas d'ordre : ni fin au plus tôt, ni durée estimée.
        var ordered = inCycle.Count == 0;
        if (missing.Count == 0 && ordered)
            foreach (var id in waves.SelectMany(w => w))
                finish[id] = cis[id].RebuildHours!.Value + prereqs[id].Select(p => finish[p]).DefaultIfEmpty(0).Max();
        decimal? estimated = !ordered ? null : missing.Count == 0 && finish.Count > 0 ? finish.Values.Max() : missing.Count == 0 ? 0 : null;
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
            return a.Status == "Publié" || scope.Sees(a.PerimeterId) ? new(a.Id, a.Reference, a.Title, false) : new(0, "", HiddenArticle, true);
        }
        WaveItem Item(int id)
        {
            var c = cis[id];
            var seen = scope.Sees(c.PerimeterId);
            return new WaveItem(keys[id], seen ? c.Id : 0, seen ? c.Reference : "", seen ? c.Title : CmdbMap.Hidden, c.CiType, !seen,
                c.RebuildHours, seen ? c.RecoverySite : null, Procedure(c), finish.TryGetValue(id, out var f) ? f : null, critical.Contains(id), inCycle.Contains(id));
        }
        return new ReconstructionPlan(waves.Select((w, i) => new Wave(i + 1, w.Select(Item).ToList())).ToList(), estimated, missing,
            critical.Select(id => keys[id]).ToList(), inCycle.Select(id => Name(cis[id], scope)).OrderBy(x => x).ToList(), rto,
            estimated is { } total && rto is { } target && total > target, ids.Count);
    }

    /// <summary>
    /// SCM-12 : les CI des cartes de plusieurs services, chacun une fois, rangés en vagues par le calcul de CAR-16 appliqué à
    /// l'ensemble de ces cartes. Quand plus rien n'est prêt, les CI d'un cycle de dépendances partagent une vague, signalée,
    /// et le calcul reprend après eux.
    /// </summary>
    public static async Task<List<ExecutionItem>> ExecutionPlanAsync(AppDbContext db, IReadOnlyCollection<int> serviceIds)
    {
        var cmdb = await LoadAsync(db, serviceIds);
        var serves = cmdb.Maps.SelectMany(m => m.Value.Select(n => (Ci: n.Id, Service: m.Key))).Where(x => cmdb.Cis.ContainsKey(x.Ci))
            .ToLookup(x => x.Ci, x => x.Service);
        var ids = serves.Select(g => g.Key).ToHashSet();
        var prereqs = ids.ToDictionary(id => id, _ => new HashSet<int>());
        foreach (var id in ids)
            foreach (var (next, _) in cmdb.Graph.Down[id])
                if (ids.Contains(next) && next != id) prereqs[next].Add(id);

        var remaining = prereqs.ToDictionary(p => p.Key, p => new HashSet<int>(p.Value));
        var waves = new List<(List<int> Ids, bool Cycle)>();
        while (remaining.Count > 0)
        {
            var ready = remaining.Where(r => r.Value.Count == 0).Select(r => r.Key).ToList();
            var cycle = ready.Count == 0;
            if (cycle)
            {
                // Les CI qui reviennent sur eux-mêmes ; à défaut (ne devrait pas arriver), tout ce qui reste.
                ready = CycleNodes(remaining).Order().ToList();
                if (ready.Count == 0) ready = remaining.Keys.ToList();
            }
            waves.Add((ready, cycle));
            foreach (var id in ready) remaining.Remove(id);
            foreach (var pending in remaining.Values) pending.ExceptWith(ready);
        }
        return waves.SelectMany((w, i) => w.Ids.Select(id =>
        {
            var c = cmdb.Cis[id];
            var article = c.ProcedureArticleId is { } a && cmdb.Articles.TryGetValue(a, out var found) ? found : null;
            return new ExecutionItem(c.Id, c.PerimeterId, c.Reference, c.Title, i + 1, w.Cycle, c.RebuildHours, c.RecoverySite,
                article?.Id, article is null ? null : $"{article.Reference} {article.Title}", serves[id].Distinct().Order().ToList(),
                prereqs[id].Order().ToList());
        })).ToList();
    }

    /// <summary>
    /// CAR-13 : écarts de continuité d'un service, sans blocage — une application ou des données de sa carte au RTO plus long
    /// que le RTO cible, ou sans RTO ; des données au RPO plus long que le RPO cible ; une durée estimée au-delà du RTO cible.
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
                    issues.Add(new("rto-manquant", keyOf[c.Id], $"{name} : sans RTO, alors que le service vise {rto} h."));
                else if (c.RtoHours > rto)
                    issues.Add(new("rto", keyOf[c.Id], $"{name} : RTO de {c.RtoHours} h, au-delà du RTO cible du service ({rto} h)."));
            }
            if (c.CiType == "Données" && serviceRpo is { } rpo && c.RpoHours > rpo)
                issues.Add(new("rpo", keyOf[c.Id], $"{name} : RPO de {c.RpoHours} h, au-delà du RPO cible du service ({rpo} h)."));
        }
        if (plan.ExceedsRto)
            issues.Add(new("reconstruction", null,
                $"Durée estimée de reconstruction de {plan.EstimatedHours:0.#} h, au-delà du RTO cible du service ({plan.RtoHours} h)."));
        return issues;
    }

    /// <summary>
    /// Pour chaque CI, les services (non retirés) dont il est sur la carte (CAR-05) : ce qu'il touche s'il tombe. Les appuis
    /// de tous les services se lisent en une fois (#960 : deux lectures par service, appuis et CI retirés).
    /// </summary>
    private static async Task<Dictionary<int, List<int>>> ServicesByCiAsync(AppDbContext db, ImpactGraph graph, IReadOnlySet<int> retired,
        IReadOnlyCollection<int> serviceIds)
    {
        var supporting = (await CmdbMap.SupportsAsync(db, serviceIds)).ToLookup(s => s.ServiceId, s => s.CiId);
        var result = new Dictionary<int, List<int>>();
        foreach (var serviceId in serviceIds)
            foreach (var n in CmdbMap.UpstreamOfService(supporting[serviceId], retired, graph))
                (result.TryGetValue(n.Id, out var l) ? l : result[n.Id] = []).Add(serviceId);
        return result;
    }

    public record CriticalComponent(int Id, string Reference, string Title, string CiType, int Services, string HighestCriticality,
        int? ShortestRtoHours, IReadOnlyList<string> Touches, bool Complete, IReadOnlyList<string> Missing);

    private static readonly string[] Ranks = ["Faible", "Moyenne", "Élevée", "Vitale"];

    /// <summary>
    /// CAR-14 : CI critiques des périmètres de l'utilisateur — ceux dont la perte touche un service de criticité Élevée ou une
    /// application Vitale ; par nombre de services touchés, criticité la plus haute, RTO cible le plus court.
    /// </summary>
    public static async Task<List<CriticalComponent>> CriticalAsync(AppDbContext db, PerimeterScope scope, DateTime today)
    {
        var graph = await ImpactGraph.LoadAsync(db);
        var services = await db.Services.AsNoTracking().Where(s => s.Status != "Retiré")
            .Select(s => new { s.Id, s.Reference, s.Title, s.Criticality, s.RtoHours }).ToDictionaryAsync(s => s.Id);
        var retired = await CmdbMap.RetiredAsync(db);
        var byCi = await ServicesByCiAsync(db, graph, retired, services.Keys);
        var vital = await db.ConfigurationItems.AsNoTracking().Where(c => c.CiType == "Application" && c.Criticality == "Vitale" && c.Status != "Retiré")
            .Select(c => new { c.Id, c.Reference, c.Title, c.PerimeterId }).ToListAsync();
        // Toutes les applications Vitales comptent (CAR-08) ; celles d'un périmètre que l'utilisateur ne voit pas restent anonymes.
        var vitalByCi = new Dictionary<int, List<string>>();
        foreach (var app in vital)
        {
            // Un nom par application, partagé par tous les CI de son amont : pas une chaîne par couple (application, CI).
            var name = scope.Sees(app.PerimeterId) ? $"{app.Reference} {app.Title}" : CmdbMap.Hidden;
            foreach (var id in ImpactGraph.Traverse([app.Id], graph.Up, include: id => !retired.Contains(id)).Select(n => n.Id).Append(app.Id))
                (vitalByCi.TryGetValue(id, out var l) ? l : vitalByCi[id] = []).Add(name);
        }

        var candidates = byCi.Keys.Concat(vitalByCi.Keys).Distinct().ToList();
        var cis = await Cis(db, c => candidates.Contains(c.Id)).ToListAsync();
        var lastSuccess = await LastSuccessAsync(db, candidates);
        var result = new List<CriticalComponent>();
        foreach (var c in cis.Where(c => scope.Sees(c.PerimeterId) && !retired.Contains(c.Id)))
        {
            var touched = byCi.GetValueOrDefault(c.Id, []).Select(id => services[id]).ToList();
            var apps = vitalByCi.GetValueOrDefault(c.Id, []);
            if (!touched.Any(s => s.Criticality == "Élevée") && apps.Count == 0) continue;
            var highest = apps.Count > 0 ? "Vitale" : touched.Select(s => s.Criticality).MaxBy(x => Array.IndexOf(Ranks, x))!;
            var missing = new List<string>();
            if (c.RebuildHours is null) missing.Add("durée de reconstruction");
            if (c.ProcedureArticleId is null) missing.Add("procédure");
            var last = lastSuccess.TryGetValue(c.Id, out var d) ? d : (DateTime?)null;
            if (!(last is { } s2 && s2 > today.AddMonths(-12))) missing.Add("test de restauration réussi depuis moins de 12 mois");
            result.Add(new CriticalComponent(c.Id, c.Reference, c.Title, c.CiType, touched.Count, highest,
                touched.Where(s => s.RtoHours is not null).Select(s => s.RtoHours).Min(),
                touched.Select(s => $"{s.Reference} {s.Title}").Distinct().Concat(apps).ToList(), missing.Count == 0, missing));
        }
        return result.OrderByDescending(r => r.Services).ThenByDescending(r => Array.IndexOf(Ranks, r.HighestCriticality))
            .ThenBy(r => r.ShortestRtoHours ?? int.MaxValue).ThenBy(r => r.Reference).ToList();
    }

    public record RestorationDue(int Id, string Reference, string Title, int PerimeterId, string? OwnerType, string? OwnerId, DateTime? LastSuccess);

    /// <summary>
    /// CAR-17 : CI non retirés de la carte d'un service En service, sans test de restauration réussi depuis 12 mois (jamais
    /// testés compris), les plus anciens d'abord ; tous périmètres, la console filtre.
    /// </summary>
    public static async Task<List<RestorationDue>> DueAsync(AppDbContext db, DateTime today)
    {
        var graph = await ImpactGraph.LoadAsync(db);
        var serviceIds = await db.Services.AsNoTracking().Where(s => s.Status == "En service").Select(s => s.Id).ToListAsync();
        // CI retirés et appuis lus une fois pour tous les services (#960 : deux lectures par service à chaque ouverture de la console).
        var retired = await CmdbMap.RetiredAsync(db);
        var supporting = (await CmdbMap.SupportsAsync(db, serviceIds)).ToLookup(s => s.ServiceId, s => s.CiId);
        var ids = new HashSet<int>();
        foreach (var serviceId in serviceIds)
            foreach (var n in CmdbMap.UpstreamOfService(supporting[serviceId], retired, graph)) ids.Add(n.Id);
        var lastSuccess = await LastSuccessAsync(db, ids);
        var limit = today.AddMonths(-12);
        var cis = await db.ConfigurationItems.AsNoTracking().Where(c => ids.Contains(c.Id) && c.Status != "Retiré")
            .Select(c => new { c.Id, c.Reference, c.Title, c.PerimeterId, c.OwnerType, c.OwnerId }).ToListAsync();
        return cis.Select(c => new RestorationDue(c.Id, c.Reference, c.Title, c.PerimeterId, c.OwnerType, c.OwnerId,
                lastSuccess.TryGetValue(c.Id, out var d) ? d : null))
            .Where(c => c.LastSuccess is null || c.LastSuccess <= limit)
            .OrderBy(c => c.LastSuccess ?? DateTime.MinValue).ThenBy(c => c.Reference).ToList();
    }

    /// <summary>
    /// CAR-14 compté, sans la liste : les CI critiques des périmètres de l'utilisateur et ceux à fiche complète. Un parcours
    /// depuis tous les CI des services Élevés, un autre depuis toutes les applications Vitales : l'union des amonts est celle
    /// de <see cref="CriticalAsync"/>, sans un parcours ni une liste de noms par service et par application : sur une
    /// grande CMDB, durée et mémoire de l'onglet Configuration croissaient bien plus vite que la CMDB.
    /// </summary>
    private static async Task<(int Critical, int Complete)> CriticalCountAsync(AppDbContext db, PerimeterScope scope, ImpactGraph graph,
        IReadOnlySet<int> retired, DateTime today)
    {
        bool Kept(int id) => !retired.Contains(id);
        var high = await db.Services.AsNoTracking().Where(s => s.Status != "Retiré" && s.Criticality == "Élevée").Select(s => s.Id).ToListAsync();
        var direct = (await CmdbMap.SupportsAsync(db, high)).Select(s => s.CiId).Where(Kept).Distinct().ToList();
        var vital = await db.ConfigurationItems.AsNoTracking().Where(c => c.CiType == "Application" && c.Criticality == "Vitale" && c.Status != "Retiré")
            .Select(c => c.Id).ToListAsync();
        var candidates = direct.Concat(ImpactGraph.Traverse(direct, graph.Up, include: Kept).Select(n => n.Id))
            .Concat(vital).Concat(ImpactGraph.Traverse(vital, graph.Up, include: Kept).Select(n => n.Id)).Distinct().ToList();
        var cis = (await Cis(db, c => candidates.Contains(c.Id) && c.Status != "Retiré").ToListAsync()).Where(c => scope.Sees(c.PerimeterId)).ToList();
        var lastSuccess = await LastSuccessAsync(db, cis.Select(c => c.Id));
        return (cis.Count, cis.Count(c => Complete(c.RebuildHours, c.ProcedureArticleId, lastSuccess.TryGetValue(c.Id, out var d) ? d : null, today)));
    }

    /// <summary>Indicateurs de la résilience (CAR-20), sur des périmètres : services, composants critiques, tests de restauration.</summary>
    public record Indicators(int Services, int Mapped, int WithTargets, int ExceedingRto, int Critical, int CriticalComplete,
        int Components, int TestsUpToDate);

    /// <summary>
    /// CAR-20 : services En service des périmètres (le leur, ou l'un de leurs CI sur la carte) — cartographiés, avec RTO et
    /// RPO cibles, dont la durée estimée dépasse le RTO ; composants critiques à fiche complète ; CI des périmètres sur la carte
    /// d'un de ces services, et ceux dont le dernier test réussi a moins de 12 mois.
    /// </summary>
    public static async Task<Indicators> IndicatorsAsync(AppDbContext db, PerimeterScope scope, DateTime today)
    {
        // Une lecture de la CMDB pour tous les services ; chaque carte se calcule puis se lâche, une seule à la fois en mémoire.
        var graph = await ImpactGraph.LoadAsync(db);
        var retired = await CmdbMap.RetiredAsync(db);
        var services = await db.Services.AsNoTracking().Where(s => s.Status == "En service").ToListAsync();
        var supporting = (await CmdbMap.SupportsAsync(db, services.Select(s => s.Id))).ToLookup(s => s.ServiceId, s => s.CiId);
        var cis = (await Cis(db, c => c.Status != "Retiré").ToListAsync()).ToDictionary(c => c.Id);
        var articleIds = cis.Values.Where(c => c.ProcedureArticleId is not null).Select(c => c.ProcedureArticleId!.Value).Distinct().ToList();
        var articles = await db.KnowledgeArticles.AsNoTracking().Where(a => articleIds.Contains(a.Id))
            .Select(a => new Article(a.Id, a.Reference, a.Title, a.Status, a.PerimeterId)).ToDictionaryAsync(a => a.Id);
        int considered = 0, mapped = 0, targets = 0, exceeding = 0;
        var components = new HashSet<int>();
        foreach (var s in services)
        {
            var map = CmdbMap.UpstreamOfService(supporting[s.Id], retired, graph);
            var mine = map.Where(n => cis.TryGetValue(n.Id, out var c) && scope.Sees(c.PerimeterId)).Select(n => n.Id).ToList();
            if (!scope.Global && !scope.Sees(s.PerimeterId) && mine.Count == 0) continue;
            considered++;
            if (map.Count > 0) mapped++;
            if (s.RtoHours is not null && s.RpoHours is not null) targets++;
            var cmdb = new Snapshot(graph, new() { [s.Id] = map }, cis, articles);
            if (Plan(cmdb, scope, s.Id, s.RtoHours).ExceedsRto) exceeding++;
            components.UnionWith(mine);
        }
        var (critical, complete) = await CriticalCountAsync(db, scope, graph, retired, today);
        var last = await LastSuccessAsync(db, components);
        return new Indicators(considered, mapped, targets, exceeding, critical, complete,
            components.Count, components.Count(id => last.TryGetValue(id, out var d) && d > today.AddMonths(-12)));
    }
}

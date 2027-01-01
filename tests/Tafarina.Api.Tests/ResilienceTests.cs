using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace Tafarina.Api.Tests;

/// <summary>
/// Cartographie et résilience, étape 3 (F19) : cohérence de la continuité (CAR-13), composants critiques (CAR-14), ordre de
/// reconstruction (CAR-16), tests de restauration à refaire (CAR-17), durée estimée par le chemin critique (CAR-18).
/// </summary>
[Collection("api-cmdb")]
public class ResilienceTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    private static object Ci(string title, string type, string tag, int? rto = null, int? rpo = null, string criticality = "Majeure", string status = "En service") => new
    {
        title = $"{title}-{tag}", ciType = type, environment = "Production", status,
        ownerType = "User", ownerId = $"owner.{tag}", ownerDisplayName = "Propriétaire",
        appCode = type == "Application" ? $"R-{tag}-{title}".ToUpperInvariant() : null,
        businessUnit = type == "Application" ? "Sinistres" : null,
        businessOwnerType = type == "Application" ? "User" : null, businessOwnerId = type == "Application" ? $"metier.{tag}" : null,
        technicalOwnerType = type == "Application" ? "User" : null, technicalOwnerId = type == "Application" ? $"dsi.{tag}" : null,
        criticality = type == "Application" ? criticality : null,
        rtoHours = rto, rpoHours = rpo,
    };

    private async Task<JsonElement> Create(HttpClient c, string title, string type, string tag, int? rto = null, int? rpo = null, string criticality = "Majeure") =>
        await Json(await c.PostAsJsonAsync("/api/configuration-items", Ci(title, type, tag, rto, rpo, criticality)));

    private static async Task Relate(HttpClient c, JsonElement source, string type, JsonElement target) =>
        await Json(await c.PostAsJsonAsync($"/api/configuration-items/{Id(source)}/relations", new { type, targetReference = Ref(target) }));

    private static async Task Rebuild(HttpClient c, JsonElement ci, decimal hours) =>
        await Json(await c.PutAsJsonAsync($"/api/configuration-items/{Id(ci)}/reconstruction", new { rebuildHours = hours }));

    /// <summary>Service (RTO 4 h, RPO 1 h) ← application (RTO 8 h) ; données (RPO 2 h) lues ; VM héberge l'application ; hôte héberge la VM.</summary>
    private async Task<(HttpClient M, JsonElement Svc, JsonElement App, JsonElement Data, JsonElement Vm, JsonElement Host)> Setup(string tag, string criticality = "Élevée")
    {
        var m = api.Client("Manager", $"chef.{tag}");
        var app = await Create(m, "portail", "Application", tag, rto: 8, rpo: 1);
        var data = await Create(m, "base", "Données", tag, rto: 2, rpo: 2);
        var vm = await Create(m, "vm", "Serveur", tag);
        var host = await Create(m, "hote", "Serveur", tag);
        await Relate(m, app, "Lit", data);
        await Relate(m, vm, "Héberge", app);
        await Relate(m, host, "Héberge", vm);
        var svc = await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = $"Sinistres {tag}", status = "En service", criticality, serviceHours = "24/7",
            ownerType = "User", ownerId = $"svc.{tag}", ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
        }));
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(svc) }));
        return (m, svc, app, data, vm, host);
    }

    [Fact]
    public async Task CAR_16_CAR_18_ordre_en_vagues_et_duree_par_le_chemin_critique()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var url = $"/api/services/{Id(svc)}/reconstruction";

        // Sans durées : les vagues sont données, l'estimation est incomplète et nomme les CI sans durée.
        var incomplete = await Json(await m.GetAsync(url));
        Assert.Equal(JsonValueKind.Null, incomplete.GetProperty("estimatedHours").ValueKind);
        Assert.Equal(4, incomplete.GetProperty("missingDurations").GetArrayLength());

        // Hôte 2 h, VM 1 h, données 0,5 h, application 3 h : vagues {hôte, données}, {VM}, {application} ; 2 + 1 + 3 = 6 h.
        await Rebuild(m, host, 2); await Rebuild(m, vm, 1); await Rebuild(m, data, 0.5m); await Rebuild(m, app, 3);
        var plan = await Json(await m.GetAsync(url));
        var waves = plan.GetProperty("waves").EnumerateArray()
            .Select(w => w.GetProperty("items").EnumerateArray().Select(Ref).OrderBy(x => x).ToList()).ToList();
        Assert.Equal(new[] { Ref(data), Ref(host) }.OrderBy(x => x), waves[0]);
        Assert.Equal([Ref(vm)], waves[1]);
        Assert.Equal([Ref(app)], waves[2]);
        Assert.Equal(6m, plan.GetProperty("estimatedHours").GetDecimal());
        Assert.Equal(new[] { $"ci:{Id(host)}", $"ci:{Id(vm)}", $"ci:{Id(app)}" }, plan.GetProperty("criticalPath").EnumerateArray().Select(x => x.GetString()));
        Assert.True(plan.GetProperty("exceedsRto").GetBoolean());   // 6 h > RTO cible de 4 h

        // Export CSV, ouvert par Excel : en-tête, une ligne par CI.
        var csv = await m.GetAsync(url + "?format=csv");
        Assert.Equal("text/csv", csv.Content.Headers.ContentType!.MediaType);
        var text = Encoding.UTF8.GetString(await csv.Content.ReadAsByteArrayAsync()).TrimStart('﻿');
        Assert.Contains("Durée estimée (heures);6", text);
        Assert.Contains($"3;{Ref(app)};portail-{tag};Application;3;6;oui", text);

        // Un cycle : signalé, aucun ordre.
        await Relate(m, app, "Héberge", host);
        var cycle = await Json(await m.GetAsync(url));
        Assert.Equal(0, cycle.GetProperty("waves").GetArrayLength());
        Assert.Contains($"{Ref(host)} hote-{tag}", cycle.GetProperty("cycle").EnumerateArray().Select(x => x.GetString()));
    }

    [Fact]
    public async Task CAR_16_un_cycle_ne_nomme_que_les_CI_qui_en_font_partie()
    {
        // Données ↔ moteur forment le cycle ; l'application, qui lit les données, vient après lui sans en faire partie.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var engine = await Create(m, "moteur", "Serveur", tag);
        await Relate(m, data, "Dépend de", engine);
        await Relate(m, engine, "Dépend de", data);
        var plan = await Json(await m.GetAsync($"/api/services/{Id(svc)}/reconstruction"));
        Assert.Equal(0, plan.GetProperty("waves").GetArrayLength());
        Assert.Equal(new[] { $"{Ref(data)} base-{tag}", $"{Ref(engine)} moteur-{tag}" }.OrderBy(x => x),
            plan.GetProperty("cycle").EnumerateArray().Select(x => x.GetString()!));
    }

    [Fact]
    public void CAR_16_CycleNodes_trouve_uniquement_les_CI_d_un_cycle_en_temps_lineaire()
    {
        // Graphe mêlant un cycle de 3 (1-2-3), un cycle de 2 (10-11), une boucle directe (20), un amont (30 -> 1) et un aval
        // (2 -> 40 -> 41) : dans `remaining`, chaque clé porte ses prérequis.
        var mixed = new Dictionary<int, HashSet<int>>
        {
            [1] = [3, 30], [2] = [1], [3] = [2],
            [10] = [11], [11] = [10],
            [20] = [20],
            [30] = [],
            [40] = [2], [41] = [40],
        };
        Assert.Equal(new[] { 1, 2, 3, 10, 11, 20 },
            Tafarina.Api.Modules.ServiceConfigurationManagement.Resilience.CycleNodes(mixed).Order());

        // Grand cycle de 10 000 CI suivi d'une chaîne aval de 2 000 CI : sans récursion ni parcours quadratique.
        var large = new Dictionary<int, HashSet<int>>(12_000);
        for (var i = 0; i < 10_000; i++) large[i] = [(i + 9_999) % 10_000];
        for (var i = 10_000; i < 12_000; i++) large[i] = [i - 1];
        var sw = Stopwatch.StartNew();
        var found = Tafarina.Api.Modules.ServiceConfigurationManagement.Resilience.CycleNodes(large);
        sw.Stop();
        Assert.Equal(10_000, found.Count);
        Assert.DoesNotContain(found, id => id >= 10_000);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(2), $"CycleNodes a pris {sw.Elapsed.TotalMilliseconds:0} ms.");
    }

    [Fact]
    public async Task CAR_16_l_export_met_chaque_valeur_de_l_en_tete_dans_sa_cellule()
    {
        // Un CI dont le titre porte des points-virgules, pris dans un cycle : son nom reste une seule cellule de texte.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var engine = await Create(m, "moteur;=1+41;x", "Serveur", tag);
        await Relate(m, data, "Dépend de", engine);
        await Relate(m, engine, "Dépend de", data);
        var res = await m.GetAsync($"/api/services/{Id(svc)}/reconstruction?format=csv");
        var text = Encoding.UTF8.GetString(await res.Content.ReadAsByteArrayAsync()).TrimStart('\uFEFF');
        var rows = text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Select(Cells).ToList();

        Assert.Equal(["Plan de reconstruction", Ref(svc), $"Sinistres {tag}"], rows[0]);
        var cycle = rows.Single(r => r[0] == "Cycle de dépendances, aucun ordre");
        Assert.Equal(2, cycle.Count);
        Assert.Contains($"{Ref(engine)} moteur;=1+41;x-{tag}", cycle[1]);
        Assert.DoesNotContain(rows.SelectMany(r => r), c => c.Length > 0 && "=+@".Contains(c[0]));

        // Cellules d'une ligne comme un tableur les lit : « ; » sépare, sauf dans un champ ouvert par un guillemet.
        static List<string> Cells(string line)
        {
            var cells = new List<string>();
            var cell = new StringBuilder();
            var quoted = false;
            for (var i = 0; i < line.Length; i++)
            {
                var ch = line[i];
                if (quoted && ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { cell.Append('"'); i++; }
                else if (ch == '"' && (quoted || cell.Length == 0)) quoted = !quoted;
                else if (ch == ';' && !quoted) { cells.Add(cell.ToString()); cell.Clear(); }
                else cell.Append(ch);
            }
            cells.Add(cell.ToString());
            return cells;
        }
    }

    [Fact]
    public async Task CAR_13_coherence_de_la_continuite_sur_la_carte_du_service()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var map = await Json(await m.GetAsync($"/api/services/{Id(svc)}/map"));
        var issues = map.GetProperty("coherence").EnumerateArray()
            .Select(i => (i.GetProperty("kind").GetString(), i.GetProperty("key").GetString())).ToList();
        Assert.Contains(("rto", $"ci:{Id(app)}"), issues);    // 8 h > 4 h
        Assert.Contains(("rpo", $"ci:{Id(data)}"), issues);   // 2 h > 1 h
        Assert.DoesNotContain(issues, i => i.Item2 == $"ci:{Id(vm)}");   // un serveur ne porte pas de RTO
        Assert.DoesNotContain(issues, i => i.Item1 == "reconstruction");   // estimation incomplète : pas d'écart de durée

        // La liste des services pour la page Résilience : celui-ci, avec ses écarts.
        var continuity = await Json(await m.GetAsync("/api/services/continuity"));
        var row = continuity.EnumerateArray().Single(r => Id(r) == Id(svc));
        Assert.Equal(2, row.GetProperty("issues").GetArrayLength());
        Assert.Equal(4, row.GetProperty("components").GetInt32());
    }

    /// <summary>
    /// Commandes SQL envoyées à la base de cette collection, lues sur l'écouteur de diagnostic d'EF Core : les autres
    /// collections ont chacune leur base, et les tests d'une collection passent l'un après l'autre.
    /// </summary>
    internal sealed class SqlCounter : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
    {
        private readonly NpgsqlConnectionStringBuilder _db;
        private readonly string? _contains;
        private readonly List<IDisposable> _subscriptions = [];
        private int _count;

        /// <param name="contains">Ne compter que les commandes dont le texte contient ce fragment (une table, par exemple).</param>
        public SqlCounter(ApiFixture api, string? contains = null)
        {
            _contains = contains;
            using var db = api.Database();
            _db = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
            _subscriptions.Add(DiagnosticListener.AllListeners.Subscribe(this));
        }

        /// <summary>Commandes comptées depuis le dernier appel.</summary>
        public int Take() => Interlocked.Exchange(ref _count, 0);

        public void OnNext(DiagnosticListener listener)
        {
            if (listener.Name == DbLoggerCategory.Name) lock (_subscriptions) _subscriptions.Add(listener.Subscribe(this));
        }

        public void OnNext(KeyValuePair<string, object?> e)
        {
            if (e.Key == RelationalEventId.CommandExecuting.Name && e.Value is CommandEventData { Command.Connection: NpgsqlConnection c }
                && c.Host == _db.Host && c.Port == _db.Port && c.Database == _db.Database
                && (_contains is null || ((CommandEventData)e.Value).Command.CommandText.Contains(_contains, StringComparison.Ordinal)))
                Interlocked.Increment(ref _count);
        }

        public void OnCompleted() { }
        public void OnError(Exception error) { }
        public void Dispose() { lock (_subscriptions) _subscriptions.ForEach(s => s.Dispose()); }
    }

    [Fact]
    public async Task CAR_13_CAR_18_la_liste_de_continuite_lit_la_CMDB_une_fois_pour_tous_les_services()
    {
        // #565 : la liste recalculait la carte service par service (≈ 23 ms de plus par service).
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, _, _, _) = await Setup(tag);
        using var sql = new SqlCounter(api);
        await Json(await m.GetAsync("/api/services/continuity"));
        var before = sql.Take();

        // Vingt services de plus, En service, chacun appuyé sur la même application : même carte, mêmes écarts.
        var added = new List<int>();
        for (var i = 0; i < 20; i++)
        {
            var other = await Json(await m.PostAsJsonAsync("/api/services", new
            {
                title = $"Sinistres {tag} {i:00}", status = "En service", criticality = "Élevée", serviceHours = "24/7",
                ownerType = "User", ownerId = $"svc.{tag}", ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
            }));
            await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(other) }));
            added.Add(Id(other));
        }
        sql.Take();
        var continuity = await Json(await m.GetAsync("/api/services/continuity"));
        var after = sql.Take();

        Assert.True(after - before < 20, $"{before} commandes SQL avant, {after} avec vingt services de plus : la carte est relue par service.");
        var rows = continuity.EnumerateArray().Where(r => added.Contains(Id(r)) || Id(r) == Id(svc)).ToList();
        Assert.Equal(21, rows.Count);
        Assert.All(rows, r => Assert.Equal((2, 4), (r.GetProperty("issues").GetArrayLength(), r.GetProperty("components").GetInt32())));
    }

    [Fact]
    public async Task CAR_20_les_indicateurs_de_l_onglet_lisent_la_CMDB_une_fois_pour_tous_les_services()
    {
        // L'onglet Configuration relisait le graphe et la carte service par service, et parcourait l'amont de chaque
        // application Vitale une à une : sur une grande CMDB, une lecture épuisait la mémoire de l'API.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, _, app, data, _, _) = await Setup(tag);
        var admin = api.Client();
        using var sql = new SqlCounter(api);
        await Json(await admin.GetAsync("/api/reports/dashboard/configuration"));
        var before = sql.Take();

        // Vingt services de plus, En service, appuyés sur la même application ; dix applications Vitales qui lisent les données.
        for (var i = 0; i < 20; i++)
        {
            var other = await Json(await m.PostAsJsonAsync("/api/services", new
            {
                title = $"Sinistres {tag} {i:00}", status = "En service", criticality = i % 2 == 0 ? "Élevée" : "Moyenne",
                serviceHours = "24/7", ownerType = "User", ownerId = $"svc.{tag}", ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
            }));
            await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(other) }));
            if (i % 2 == 0) await Relate(m, await Create(m, $"vitale{i:00}", "Application", tag, rto: 8, rpo: 1, criticality: "Vitale"), "Lit", data);
        }
        sql.Take();
        var tab = await Json(await admin.GetAsync("/api/reports/dashboard/configuration"));
        var after = sql.Take();

        Assert.True(after - before < 20, $"{before} commandes SQL avant, {after} avec vingt services de plus : la CMDB est relue par service.");
        // Le décompte de l'onglet est celui de la liste des composants critiques (CAR-14), Vitales comprises.
        var critical = await Json(await admin.GetAsync("/api/configuration-items/critical"));
        var resilience = tab.GetProperty("resilience");
        Assert.Equal(critical.GetArrayLength(), resilience.GetProperty("critical").GetInt32());
        Assert.Contains(critical.EnumerateArray(), c => c.GetProperty("title").GetString() == $"vitale00-{tag}");
    }

    [Fact]
    public async Task CAR_14_CAR_17_la_console_et_les_composants_critiques_lisent_les_appuis_une_fois_pour_tous_les_services()
    {
        // #960 : la console (CAR-17) et la liste des composants critiques (CAR-14) relisaient, pour chaque service, les CI
        // retirés et les CI qui l'appuient : 223 requêtes par ouverture de la console sur une organisation moyenne.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, _, app, _, _, _) = await Setup(tag);
        using var sql = new SqlCounter(api);
        await Json(await m.GetAsync("/api/console?limit=5"));
        var consoleBefore = sql.Take();
        await Json(await m.GetAsync("/api/configuration-items/critical"));
        var criticalBefore = sql.Take();

        for (var i = 0; i < 20; i++)
        {
            var other = await Json(await m.PostAsJsonAsync("/api/services", new
            {
                title = $"Sinistres {tag} {i:00}", status = "En service", criticality = "Élevée", serviceHours = "24/7",
                ownerType = "User", ownerId = $"svc.{tag}", ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
            }));
            await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(other) }));
        }
        sql.Take();
        await Json(await m.GetAsync("/api/console?limit=5"));
        var consoleAfter = sql.Take();
        var critical = await Json(await m.GetAsync("/api/configuration-items/critical"));
        var criticalAfter = sql.Take();

        Assert.True(consoleAfter - consoleBefore < 20, $"console : {consoleBefore} commandes SQL avant, {consoleAfter} avec vingt services de plus.");
        Assert.True(criticalAfter - criticalBefore < 20, $"composants critiques : {criticalBefore} commandes SQL avant, {criticalAfter} avec vingt services de plus.");
        // Le résultat ne change pas : l'application appuie désormais vingt et un services.
        var row = critical.EnumerateArray().Single(c => Id(c) == Id(app));
        Assert.Equal(21, row.GetProperty("services").GetInt32());
    }

    [Fact]
    public async Task SCM_34_la_preparation_d_un_service_se_libere_avant_le_service_suivant()
    {
        // L'onglet Continuité du reporting gardait la carte, le plan et les listes de noms de tous les services à la fois : sur
        // une grande CMDB, une lecture épuisait la mémoire de l'API. Chaque préparation doit pouvoir se libérer avant la suivante.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, _, _, _) = await Setup(tag);
        var ids = new List<int> { Id(svc) };
        for (var i = 0; i < 5; i++)
        {
            var other = await Json(await m.PostAsJsonAsync("/api/services", new
            {
                title = $"Sinistres {tag} {i:00}", status = "En service", criticality = "Élevée", serviceHours = "24/7",
                ownerType = "User", ownerId = $"svc.{tag}", ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
            }));
            await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(other) }));
            ids.Add(Id(other));
        }
        await using var db = api.Database();
        var services = await db.Services.AsNoTracking().Where(s => ids.Contains(s.Id)).OrderBy(s => s.Id).ToListAsync();
        var everything = new Tafarina.Api.Core.Perimeters.PerimeterScope(true, new Dictionary<int, string>());

        var earlier = new List<WeakReference>();
        var stillAlive = new List<int>();
        var counts = await Tafarina.Api.Modules.ServiceConfigurationManagement.Resilience.PreparationAsync(db, everything, services,
            DateTime.UtcNow.Date, (s, p) =>
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                stillAlive.Add(earlier.Count(w => w.IsAlive));
                earlier.Add(new WeakReference(p));
                return p.Count;
            });

        Assert.Equal(Enumerable.Repeat(4, 6), counts);
        Assert.Equal(Enumerable.Repeat(0, 6), stillAlive);
    }

    [Fact]
    public async Task CAR_13_la_continuite_d_un_service_se_libere_avant_le_service_suivant()
    {
        // La liste de continuité des services gardait la carte et le plan de tous les services à la fois : sur une grande
        // CMDB, une lecture tenait une copie de presque toute la CMDB par service. Chaque plan doit se libérer avant le suivant.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, _, _, _) = await Setup(tag);
        var ids = new List<int> { Id(svc) };
        for (var i = 0; i < 5; i++)
        {
            var other = await Json(await m.PostAsJsonAsync("/api/services", new
            {
                title = $"Sinistres {tag} {i:00}", status = "En service", criticality = "Élevée", serviceHours = "24/7",
                ownerType = "User", ownerId = $"svc.{tag}", ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
            }));
            await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(other) }));
            ids.Add(Id(other));
        }
        await using var db = api.Database();
        var services = await db.Services.AsNoTracking().Where(s => ids.Contains(s.Id)).OrderBy(s => s.Id).ToListAsync();
        var everything = new Tafarina.Api.Core.Perimeters.PerimeterScope(true, new Dictionary<int, string>());

        var earlier = new List<WeakReference>();
        var stillAlive = new List<int>();
        var counts = await Tafarina.Api.Modules.ServiceConfigurationManagement.Resilience.ContinuityAsync(db, everything, services,
            (s, plan, issues) =>
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                stillAlive.Add(earlier.Count(w => w.IsAlive));
                earlier.Add(new WeakReference(plan));
                return plan.Count;
            });

        Assert.Equal(Enumerable.Repeat(4, 6), counts);
        Assert.Equal(Enumerable.Repeat(0, 6), stillAlive);
    }

    [Fact]
    public async Task CAR_14_composants_critiques()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var lonely = await Create(m, "isole", "Serveur", tag);
        var critical = await Json(await m.GetAsync("/api/configuration-items/critical"));
        var mine = critical.EnumerateArray().Where(c => Ref(c).Length > 0 && new[] { Id(app), Id(data), Id(vm), Id(host), Id(lonely) }.Contains(Id(c))).ToList();
        Assert.Equal(new[] { app, data, vm, host }.Select(Ref).OrderBy(x => x), mine.Select(Ref).OrderBy(x => x));
        var hostRow = mine.Single(c => Id(c) == Id(host));
        Assert.Equal((1, "Élevée", 4), (hostRow.GetProperty("services").GetInt32(), hostRow.GetProperty("highestCriticality").GetString(),
            hostRow.GetProperty("shortestRtoHours").GetInt32()));
        Assert.False(hostRow.GetProperty("complete").GetBoolean());

        // Un service de criticité Moyenne ne rend pas ses composants critiques ; une application Vitale, si.
        var tag2 = Guid.NewGuid().ToString("N")[..6];
        var (m2, _, app2, _, vm2, _) = await Setup(tag2, "Moyenne");
        var ids = (await Json(await m2.GetAsync("/api/configuration-items/critical"))).EnumerateArray().Select(Id).ToHashSet();
        Assert.DoesNotContain(Id(vm2), ids);
        var vital = await Create(m2, "paie", "Application", tag2, criticality: "Vitale");
        await Relate(m2, vm2, "Héberge", vital);
        var after = (await Json(await m2.GetAsync("/api/configuration-items/critical"))).EnumerateArray().ToList();
        Assert.Equal("Vitale", after.Single(c => Id(c) == Id(vm2)).GetProperty("highestCriticality").GetString());
    }

    [Fact]
    public async Task CAR_14_une_application_Vitale_d_un_autre_perimetre_figure_sans_etre_nommee()
    {
        // CAR-08 : l'application compte (le serveur reste critique, « Vitale »), mais sans référence ni titre.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var m = api.Client("Manager", $"chef.{tag}");
        var srv = await Create(m, "srv", "Serveur", tag);
        var paie = await Create(m, "paie", "Application", tag, criticality: "Vitale");
        var autre = await Create(m, "rh", "Application", tag, criticality: "Vitale");
        await Relate(m, srv, "Héberge", paie);
        await Relate(m, srv, "Héberge", autre);
        var elsewhere = Id(await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Usine {tag}" })));
        await using (var db = api.Database())
        {
            foreach (var app in new[] { paie, autre })
                (await db.ConfigurationItems.SingleAsync(c => c.Id == Id(app))).PerimeterId = elsewhere;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.NotFound, (await m.GetAsync($"/api/configuration-items/{Id(paie)}")).StatusCode);

        var row = (await Json(await m.GetAsync("/api/configuration-items/critical"))).EnumerateArray().Single(c => Id(c) == Id(srv));
        Assert.Equal("Vitale", row.GetProperty("highestCriticality").GetString());
        var touches = row.GetProperty("touches").EnumerateArray().Select(t => t.GetString()!).ToList();
        Assert.DoesNotContain(touches, t => t.Contains(Ref(paie)) || t.Contains($"paie-{tag}") || t.Contains(Ref(autre)));
        Assert.Equal(new[] { "CI d'un autre périmètre", "CI d'un autre périmètre" }, touches);

        // L'Admin les voit.
        var admin = (await Json(await api.Client().GetAsync("/api/configuration-items/critical"))).EnumerateArray().Single(c => Id(c) == Id(srv));
        Assert.Contains(admin.GetProperty("touches").EnumerateArray(), t => t.GetString() == $"{Ref(paie)} paie-{tag}");
    }

    [Fact]
    public async Task CAR_17_tests_de_restauration_a_refaire_dans_la_console()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var tests = $"/api/configuration-items/{Id(vm)}/restoration-tests";
        await Json(await m.PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date.AddMonths(-13), result = "Réussi" }));
        await Json(await m.PostAsJsonAsync($"/api/configuration-items/{Id(host)}/restoration-tests", new { testedOn = DateTime.UtcNow.Date.AddDays(-3), result = "Réussi" }));

        var due = (await Json(await m.GetAsync("/api/configuration-items/restoration-due"))).EnumerateArray().Select(Ref).ToList();
        Assert.Contains(Ref(vm), due);        // test réussi de plus de 12 mois
        Assert.Contains(Ref(app), due);       // jamais testé
        Assert.DoesNotContain(Ref(host), due);

        // Le propriétaire les voit dans Mon travail ; le gestionnaire, dans Relances.
        var owner = await Json(await api.Client("User", $"owner.{tag}").GetAsync("/api/console"));
        Assert.Contains(owner.GetProperty("myRestorationTestsDue").EnumerateArray(), i => Ref(i) == Ref(vm));
        var manager = await Json(await m.GetAsync("/api/console"));
        var relances = manager.GetProperty("management").GetProperty("restorationTestsDue").EnumerateArray().ToList();
        Assert.Contains(relances, i => Ref(i) == Ref(app) && i.GetProperty("status").GetString() == "Jamais testé");
    }
}

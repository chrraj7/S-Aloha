using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace SAloha.Api.Tests;

/// <summary>
/// Map and resilience, step 3 (F19): continuity consistency (CAR-13), critical components (CAR-14), rebuild
/// order (CAR-16), restoration tests to redo (CAR-17), duration estimated through the critical path (CAR-18).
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

    private static object Ci(string title, string type, string tag, int? rto = null, int? rpo = null, string criticality = "Major", string status = "In service") => new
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

    private async Task<JsonElement> Create(HttpClient c, string title, string type, string tag, int? rto = null, int? rpo = null, string criticality = "Major") =>
        await Json(await c.PostAsJsonAsync("/api/configuration-items", Ci(title, type, tag, rto, rpo, criticality)));

    private static async Task Relate(HttpClient c, JsonElement source, string type, JsonElement target) =>
        await Json(await c.PostAsJsonAsync($"/api/configuration-items/{Id(source)}/relations", new { type, targetReference = Ref(target) }));

    private static async Task Rebuild(HttpClient c, JsonElement ci, decimal hours) =>
        await Json(await c.PutAsJsonAsync($"/api/configuration-items/{Id(ci)}/reconstruction", new { rebuildHours = hours }));

    /// <summary>Service (RTO 4 h, RPO 1 h) ← application (RTO 8 h); data (RPO 2 h) read; VM hosts the application; host hosts the VM.</summary>
    private async Task<(HttpClient M, JsonElement Svc, JsonElement App, JsonElement Data, JsonElement Vm, JsonElement Host)> Setup(string tag, string criticality = "High")
    {
        var m = api.Client("Manager", $"chef.{tag}");
        var app = await Create(m, "portail", "Application", tag, rto: 8, rpo: 1);
        var data = await Create(m, "base", "Data", tag, rto: 2, rpo: 2);
        var vm = await Create(m, "vm", "Server", tag);
        var host = await Create(m, "hote", "Server", tag);
        await Relate(m, app, "Reads", data);
        await Relate(m, vm, "Hosts", app);
        await Relate(m, host, "Hosts", vm);
        var svc = await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = $"Sinistres {tag}", status = "In service", criticality, serviceHours = "24/7",
            ownerType = "User", ownerId = $"svc.{tag}", ownerDisplayName = "Responsable", rtoHours = 4, rpoHours = 1,
        }));
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(svc) }));
        return (m, svc, app, data, vm, host);
    }

    [Fact]
    public async Task CAR_16_CAR_18_order_in_waves_and_duration_through_the_critical_path()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var url = $"/api/services/{Id(svc)}/reconstruction";

        // Without durations: the waves are given, the estimate is incomplete and names the CIs without a duration.
        var incomplete = await Json(await m.GetAsync(url));
        Assert.Equal(JsonValueKind.Null, incomplete.GetProperty("estimatedHours").ValueKind);
        Assert.Equal(4, incomplete.GetProperty("missingDurations").GetArrayLength());

        // Host 2 h, VM 1 h, data 0.5 h, application 3 h: waves {host, data}, {VM}, {application}; 2 + 1 + 3 = 6 h.
        await Rebuild(m, host, 2); await Rebuild(m, vm, 1); await Rebuild(m, data, 0.5m); await Rebuild(m, app, 3);
        var plan = await Json(await m.GetAsync(url));
        var waves = plan.GetProperty("waves").EnumerateArray()
            .Select(w => w.GetProperty("items").EnumerateArray().Select(Ref).OrderBy(x => x).ToList()).ToList();
        Assert.Equal(new[] { Ref(data), Ref(host) }.OrderBy(x => x), waves[0]);
        Assert.Equal([Ref(vm)], waves[1]);
        Assert.Equal([Ref(app)], waves[2]);
        Assert.Equal(6m, plan.GetProperty("estimatedHours").GetDecimal());
        Assert.Equal(new[] { $"ci:{Id(host)}", $"ci:{Id(vm)}", $"ci:{Id(app)}" }, plan.GetProperty("criticalPath").EnumerateArray().Select(x => x.GetString()));
        Assert.True(plan.GetProperty("exceedsRto").GetBoolean());   // 6 h > target RTO of 4 h

        // CSV export, opened by Excel: header, one row per CI.
        var csv = await m.GetAsync(url + "?format=csv");
        Assert.Equal("text/csv", csv.Content.Headers.ContentType!.MediaType);
        var text = Encoding.UTF8.GetString(await csv.Content.ReadAsByteArrayAsync()).TrimStart('﻿');
        Assert.Contains("Estimated duration (hours);6", text);
        Assert.Contains($"3;{Ref(app)};portail-{tag};Application;3;6;yes", text);

        // A cycle: flagged, no order.
        await Relate(m, app, "Hosts", host);
        var cycle = await Json(await m.GetAsync(url));
        Assert.Equal(0, cycle.GetProperty("waves").GetArrayLength());
        Assert.Contains($"{Ref(host)} hote-{tag}", cycle.GetProperty("cycle").EnumerateArray().Select(x => x.GetString()));
    }

    [Fact]
    public async Task CAR_16_a_cycle_names_only_the_CIs_that_are_part_of_it()
    {
        // Data ↔ engine form the cycle; the application, which reads the data, comes after it without being part of it.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var engine = await Create(m, "moteur", "Server", tag);
        await Relate(m, data, "Depends on", engine);
        await Relate(m, engine, "Depends on", data);
        var plan = await Json(await m.GetAsync($"/api/services/{Id(svc)}/reconstruction"));
        Assert.Equal(0, plan.GetProperty("waves").GetArrayLength());
        Assert.Equal(new[] { $"{Ref(data)} base-{tag}", $"{Ref(engine)} moteur-{tag}" }.OrderBy(x => x),
            plan.GetProperty("cycle").EnumerateArray().Select(x => x.GetString()!));
    }

    [Fact]
    public async Task CAR_16_the_export_puts_each_header_value_in_its_cell()
    {
        // A CI whose title carries semicolons, caught in a cycle: its name stays a single text cell.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var engine = await Create(m, "moteur;=1+41;x", "Server", tag);
        await Relate(m, data, "Depends on", engine);
        await Relate(m, engine, "Depends on", data);
        var res = await m.GetAsync($"/api/services/{Id(svc)}/reconstruction?format=csv");
        var text = Encoding.UTF8.GetString(await res.Content.ReadAsByteArrayAsync()).TrimStart('\uFEFF');
        var rows = text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Select(Cells).ToList();

        Assert.Equal(["Rebuild plan", Ref(svc), $"Sinistres {tag}"], rows[0]);
        var cycle = rows.Single(r => r[0] == "Dependency cycle, no order");
        Assert.Equal(2, cycle.Count);
        Assert.Contains($"{Ref(engine)} moteur;=1+41;x-{tag}", cycle[1]);
        Assert.DoesNotContain(rows.SelectMany(r => r), c => c.Length > 0 && "=+@".Contains(c[0]));

        // Cells of a row as a spreadsheet reads them: ";" separates, except in a field opened by a quote.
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
    public async Task CAR_13_consistency_of_continuity_on_the_service_map()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var map = await Json(await m.GetAsync($"/api/services/{Id(svc)}/map"));
        var issues = map.GetProperty("coherence").EnumerateArray()
            .Select(i => (i.GetProperty("kind").GetString(), i.GetProperty("key").GetString())).ToList();
        Assert.Contains(("rto", $"ci:{Id(app)}"), issues);    // 8 h > 4 h
        Assert.Contains(("rpo", $"ci:{Id(data)}"), issues);   // 2 h > 1 h
        Assert.DoesNotContain(issues, i => i.Item2 == $"ci:{Id(vm)}");   // a server carries no RTO
        Assert.DoesNotContain(issues, i => i.Item1 == "reconstruction");   // incomplete estimate: no duration gap

        // The list of services for the Resilience page: this one, with its gaps.
        var continuity = await Json(await m.GetAsync("/api/services/continuity"));
        var row = continuity.EnumerateArray().Single(r => Id(r) == Id(svc));
        Assert.Equal(2, row.GetProperty("issues").GetArrayLength());
        Assert.Equal(4, row.GetProperty("components").GetInt32());
    }

    /// <summary>
    /// SQL commands sent to this collection's database, read on EF Core's diagnostic listener: the other
    /// collections each have their own database, and the tests of a collection run one after the other.
    /// </summary>
    private sealed class SqlCounter : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
    {
        private readonly NpgsqlConnectionStringBuilder _db;
        private readonly List<IDisposable> _subscriptions = [];
        private int _count;

        public SqlCounter(ApiFixture api)
        {
            using var db = api.Database();
            _db = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
            _subscriptions.Add(DiagnosticListener.AllListeners.Subscribe(this));
        }

        /// <summary>Commands counted since the last call.</summary>
        public int Take() => Interlocked.Exchange(ref _count, 0);

        public void OnNext(DiagnosticListener listener)
        {
            if (listener.Name == DbLoggerCategory.Name) lock (_subscriptions) _subscriptions.Add(listener.Subscribe(this));
        }

        public void OnNext(KeyValuePair<string, object?> e)
        {
            if (e.Key == RelationalEventId.CommandExecuting.Name && e.Value is CommandEventData { Command.Connection: NpgsqlConnection c }
                && c.Host == _db.Host && c.Port == _db.Port && c.Database == _db.Database)
                Interlocked.Increment(ref _count);
        }

        public void OnCompleted() { }
        public void OnError(Exception error) { }
        public void Dispose() { lock (_subscriptions) _subscriptions.ForEach(s => s.Dispose()); }
    }

    [Fact]
    public async Task CAR_13_CAR_18_the_continuity_list_reads_the_CMDB_once_for_all_services()
    {
        // #565: the list recomputed the map service by service (≈ 23 ms more per service).
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, _, _, _) = await Setup(tag);
        using var sql = new SqlCounter(api);
        await Json(await m.GetAsync("/api/services/continuity"));
        var before = sql.Take();

        // Twenty more services, In service, each relying on the same application: same map, same gaps.
        var added = new List<int>();
        for (var i = 0; i < 20; i++)
        {
            var other = await Json(await m.PostAsJsonAsync("/api/services", new
            {
                title = $"Sinistres {tag} {i:00}", status = "In service", criticality = "High", serviceHours = "24/7",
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
    public async Task CAR_14_critical_components()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var lonely = await Create(m, "isole", "Server", tag);
        var critical = await Json(await m.GetAsync("/api/configuration-items/critical"));
        var mine = critical.EnumerateArray().Where(c => Ref(c).Length > 0 && new[] { Id(app), Id(data), Id(vm), Id(host), Id(lonely) }.Contains(Id(c))).ToList();
        Assert.Equal(new[] { app, data, vm, host }.Select(Ref).OrderBy(x => x), mine.Select(Ref).OrderBy(x => x));
        var hostRow = mine.Single(c => Id(c) == Id(host));
        Assert.Equal((1, "High", 4), (hostRow.GetProperty("services").GetInt32(), hostRow.GetProperty("highestCriticality").GetString(),
            hostRow.GetProperty("shortestRtoHours").GetInt32()));
        Assert.False(hostRow.GetProperty("complete").GetBoolean());

        // A service of Medium criticality does not make its components critical; a Vital application does.
        var tag2 = Guid.NewGuid().ToString("N")[..6];
        var (m2, _, app2, _, vm2, _) = await Setup(tag2, "Medium");
        var ids = (await Json(await m2.GetAsync("/api/configuration-items/critical"))).EnumerateArray().Select(Id).ToHashSet();
        Assert.DoesNotContain(Id(vm2), ids);
        var vital = await Create(m2, "paie", "Application", tag2, criticality: "Vital");
        await Relate(m2, vm2, "Hosts", vital);
        var after = (await Json(await m2.GetAsync("/api/configuration-items/critical"))).EnumerateArray().ToList();
        Assert.Equal("Vital", after.Single(c => Id(c) == Id(vm2)).GetProperty("highestCriticality").GetString());
    }

    [Fact]
    public async Task CAR_14_a_Vital_application_from_another_perimeter_appears_without_being_named()
    {
        // CAR-08: the application counts (the server stays critical, "Vital"), but without a reference or a title.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var m = api.Client("Manager", $"chef.{tag}");
        var srv = await Create(m, "srv", "Server", tag);
        var paie = await Create(m, "paie", "Application", tag, criticality: "Vital");
        var autre = await Create(m, "rh", "Application", tag, criticality: "Vital");
        await Relate(m, srv, "Hosts", paie);
        await Relate(m, srv, "Hosts", autre);
        var elsewhere = Id(await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Usine {tag}" })));
        await using (var db = api.Database())
        {
            foreach (var app in new[] { paie, autre })
                (await db.ConfigurationItems.SingleAsync(c => c.Id == Id(app))).PerimeterId = elsewhere;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.NotFound, (await m.GetAsync($"/api/configuration-items/{Id(paie)}")).StatusCode);

        var row = (await Json(await m.GetAsync("/api/configuration-items/critical"))).EnumerateArray().Single(c => Id(c) == Id(srv));
        Assert.Equal("Vital", row.GetProperty("highestCriticality").GetString());
        var touches = row.GetProperty("touches").EnumerateArray().Select(t => t.GetString()!).ToList();
        Assert.DoesNotContain(touches, t => t.Contains(Ref(paie)) || t.Contains($"paie-{tag}") || t.Contains(Ref(autre)));
        Assert.Equal(new[] { "CI in another perimeter", "CI in another perimeter" }, touches);

        // The Admin sees them.
        var admin = (await Json(await api.Client().GetAsync("/api/configuration-items/critical"))).EnumerateArray().Single(c => Id(c) == Id(srv));
        Assert.Contains(admin.GetProperty("touches").EnumerateArray(), t => t.GetString() == $"{Ref(paie)} paie-{tag}");
    }

    [Fact]
    public async Task CAR_17_restoration_tests_to_redo_in_the_console()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, vm, host) = await Setup(tag);
        var tests = $"/api/configuration-items/{Id(vm)}/restoration-tests";
        await Json(await m.PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date.AddMonths(-13), result = "Successful" }));
        await Json(await m.PostAsJsonAsync($"/api/configuration-items/{Id(host)}/restoration-tests", new { testedOn = DateTime.UtcNow.Date.AddDays(-3), result = "Successful" }));

        var due = (await Json(await m.GetAsync("/api/configuration-items/restoration-due"))).EnumerateArray().Select(Ref).ToList();
        Assert.Contains(Ref(vm), due);        // successful test older than 12 months
        Assert.Contains(Ref(app), due);       // never tested
        Assert.DoesNotContain(Ref(host), due);

        // The owner sees them in My work; the manager, in Follow-ups.
        var owner = await Json(await api.Client("User", $"owner.{tag}").GetAsync("/api/console"));
        Assert.Contains(owner.GetProperty("myRestorationTestsDue").EnumerateArray(), i => Ref(i) == Ref(vm));
        var manager = await Json(await m.GetAsync("/api/console"));
        var relances = manager.GetProperty("management").GetProperty("restorationTestsDue").EnumerateArray().ToList();
        Assert.Contains(relances, i => Ref(i) == Ref(app) && i.GetProperty("status").GetString() == "Never tested");
    }
}

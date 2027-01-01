using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Tafarina.Api.Core.Administration;
using Tafarina.Api.Core.Data;

namespace Tafarina.Api.Tests;

/// <summary>Administration › Nettoyage des doublons (ADM-40 à ADM-42).</summary>
[Collection("api")]
public class AdminDuplicatesTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    private static object Incident(string title) => new
    {
        title, description = "d", impact = "Faible", urgency = "Faible", category = "Test", affectedService = "Test"
    };

    private static async Task<List<JsonElement>> PairsWith(HttpClient admin, int id) =>
        (await Json(await admin.GetAsync("/api/admin/duplicates"))).EnumerateArray()
            .Where(p => Id(p.GetProperty("first")) == id || Id(p.GetProperty("second")) == id).ToList();

    [Fact]
    public void ADM_40_titre_normalise()
    {
        Assert.Equal("messagerie lente au siege", Duplicates.Normalize("  Messagerie LENTE — au siège !"));
        Assert.Equal(Duplicates.Normalize("Imprimante HS (2e étage)"), Duplicates.Normalize("imprimante hs 2e etage"));
    }

    [Fact]
    public async Task ADM_40_ADM_41_doublon_detecte_puis_fusionne_liens_et_commentaires_reportes()
    {
        var admin = api.Client("Admin", "admin.adm41");
        var keep = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Messagerie lente adm41")));
        var dup = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("messagerie LENTE — adm41 !")));
        var other = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Imprimante adm41")));
        var change = await Json(await admin.PostAsJsonAsync("/api/changes", new
        {
            title = "Changement adm41", changeType = "Normal", risk = "Faible", implementationPlan = "p", backoutPlan = "b"
        }));
        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = "Problème adm41", description = "d", impact = "Moyen", urgency = "Moyenne", category = "Test", affectedService = "Test"
        }));
        // Le doublon est relié à un changement (reporté) et au même problème que l'incident conservé (pas de lien en double).
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(dup), toReference = Ref(change) }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(dup), toReference = Ref(problem) }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(keep), toReference = Ref(problem) }));
        await Json(await admin.PostAsJsonAsync("/api/comments", new { type = "incident", id = Id(dup), body = "Même panne au 3e." }));

        var pair = Assert.Single(await PairsWith(admin, Id(keep)));
        Assert.Equal(new[] { Id(keep), Id(dup) }.Order(), new[] { Id(pair.GetProperty("first")), Id(pair.GetProperty("second")) }.Order());
        Assert.Empty(await PairsWith(admin, Id(other)));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager", "chef.adm41").GetAsync("/api/admin/duplicates")).StatusCode);

        var merged = await Json(await admin.PostAsJsonAsync("/api/admin/duplicates/merge", new { type = "incident", keepId = Id(keep), removeId = Id(dup) }));
        Assert.Equal((1, 1), (merged.GetProperty("linksMoved").GetInt32(), merged.GetProperty("commentsMoved").GetInt32()));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/incidents/{Id(dup)}")).StatusCode);
        var links = (await Json(await admin.GetAsync($"/api/links?type=incident&id={Id(keep)}"))).EnumerateArray().Select(Ref).ToList();
        Assert.Equal(new[] { Ref(change), Ref(problem) }.Order(), links.Order());
        var comments = (await Json(await admin.GetAsync($"/api/comments?type=incident&id={Id(keep)}"))).GetProperty("comments").EnumerateArray();
        Assert.Contains(comments, c => c.GetProperty("body").GetString() == "Même panne au 3e.");
        var audit = (await Json(await admin.GetAsync($"/api/audit?type=incident&id={Id(keep)}"))).EnumerateArray();
        Assert.Contains(audit, a => a.GetProperty("action").GetString() == "Fusion" && a.GetProperty("newValue").GetString()!.Contains(Ref(dup)));
        Assert.Empty(await PairsWith(admin, Id(keep)));
    }

    [Fact]
    public async Task ADM_41_ADM_42_fusion_refusee_si_elements_propres_et_paire_ecartee()
    {
        var admin = api.Client("Admin", "admin.adm42");
        object Problem() => new { title = "Fuite mémoire adm42", description = "d", impact = "Moyen", urgency = "Moyenne", category = "Test", affectedService = "Test" };
        var a = await Json(await admin.PostAsJsonAsync("/api/problems", Problem()));
        var b = await Json(await admin.PostAsJsonAsync("/api/problems", Problem()));
        await Json(await admin.PostAsJsonAsync($"/api/problems/{Id(b)}/analyses", new { method = "FIVE_WHYS", dataJson = "{}", conclusion = (string?)null }));
        var refused = await admin.PostAsJsonAsync("/api/admin/duplicates/merge", new { type = "problem", keepId = Id(a), removeId = Id(b) });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("analyses de cause racine", await refused.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/problems/{Id(b)}")).StatusCode);

        Assert.Single(await PairsWith(admin, Id(a)));
        await Json(await admin.PostAsJsonAsync("/api/admin/duplicates/dismiss", new { type = "problem", firstId = Id(b), secondId = Id(a) }));
        Assert.Empty(await PairsWith(admin, Id(a)));
    }

    [Fact]
    public async Task ADM_41_les_enfants_du_doublon_suivent_l_incident_conserve()
    {
        var admin = api.Client("Admin", "admin.adm41e");
        async Task<JsonElement> New(string title) => await Json(await admin.PostAsJsonAsync("/api/incidents", Incident(title)));
        async Task Attach(JsonElement child, JsonElement? parent) =>
            await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(child)}/parent", new { parentReference = parent is { } p ? Ref(p) : null }));
        async Task<int?> ParentOf(JsonElement i) =>
            (await Json(await admin.GetAsync($"/api/incidents/{Id(i)}"))).GetProperty("parentId") is { ValueKind: JsonValueKind.Number } v ? v.GetInt32() : null;
        object Merge(JsonElement keep, JsonElement remove) => new { type = "incident", keepId = Id(keep), removeId = Id(remove) };

        // B, parent de C, fusionné dans A : C est rattaché à A, compté et tracé.
        var a = await New("Réseau coupé adm41e A");
        var b = await New("Réseau coupé adm41e B");
        var c = await New("Réseau coupé adm41e C");
        await Attach(c, b);
        var merged = await Json(await admin.PostAsJsonAsync("/api/admin/duplicates/merge", Merge(a, b)));
        Assert.Equal(1, merged.GetProperty("childrenMoved").GetInt32());
        Assert.Equal(Id(a), await ParentOf(c));
        var audit = (await Json(await admin.GetAsync($"/api/audit?type=incident&id={Id(c)}"))).EnumerateArray();
        Assert.Contains(audit, x => x.GetProperty("field").GetString() == "incident parent" && x.GetProperty("oldValue").GetString() == Ref(b)
            && x.GetProperty("newValue").GetString() == Ref(a));

        // Le doublon est le parent de l'incident conservé : celui-ci devient le parent des autres enfants.
        var d = await New("Réseau coupé adm41e D");
        var e = await New("Réseau coupé adm41e E");
        await Attach(d, e);
        var f = await New("Réseau coupé adm41e F");
        await Attach(f, e);
        merged = await Json(await admin.PostAsJsonAsync("/api/admin/duplicates/merge", Merge(d, e)));
        Assert.Equal(1, merged.GetProperty("childrenMoved").GetInt32());
        Assert.Null(await ParentOf(d));
        Assert.Equal(Id(d), await ParentOf(f));

        // L'incident conservé est lui-même un enfant, ou clos : les enfants du doublon ne peuvent pas le suivre, la fusion est refusée.
        var g = await New("Réseau coupé adm41e G");
        var h = await New("Réseau coupé adm41e H");
        var top = await New("Réseau coupé adm41e parent");
        await Attach(g, top);
        var orphan = await New("Réseau coupé adm41e enfant");
        await Attach(orphan, h);
        var refused = await admin.PostAsJsonAsync("/api/admin/duplicates/merge", Merge(g, h));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("enfant", await refused.Content.ReadAsStringAsync());
        Assert.Equal(Id(h), await ParentOf(orphan));
        await using (var db = api.Database())
        {
            var closed = await db.Incidents.FindAsync(Id(top));
            closed!.Status = "Clos";
            await db.SaveChangesAsync();
        }
        refused = await admin.PostAsJsonAsync("/api/admin/duplicates/merge", Merge(top, h));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/incidents/{Id(h)}")).StatusCode);
        Assert.Equal(Id(h), await ParentOf(orphan));
    }

    [Fact]
    public async Task ADM_40_lecture_unique_du_plus_recent_au_plus_ancien_respecte_la_fenetre()
    {
        var admin = api.Client("Admin", "admin.adm40w");
        var baseAt = new DateTime(2025, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        var a = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Coupure WAN adm40w")));
        var b = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Coupure WAN adm40w")));
        var c = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Coupure WAN adm40w")));
        await using (var db = api.Database())
        {
            (await db.Incidents.FindAsync(Id(a)))!.CreatedAt = baseAt;
            (await db.Incidents.FindAsync(Id(b)))!.CreatedAt = baseAt.AddDays(-3);  // dans la fenêtre de 7 j
            (await db.Incidents.FindAsync(Id(c)))!.CreatedAt = baseAt.AddDays(-40); // hors fenêtre
            await db.SaveChangesAsync();
        }
        var pairs = await PairsWith(admin, Id(a));
        var pair = Assert.Single(pairs);
        Assert.Equal(new[] { Id(a), Id(b) }.Order(), new[] { Id(pair.GetProperty("first")), Id(pair.GetProperty("second")) }.Order());
        Assert.Empty(await PairsWith(admin, Id(c)));

        // Une seule lecture par registre, ordonnée : ni table entière en mémoire, ni relecture par tranche de dates.
        var sql = new List<string>();
        var capture = new SqlCapture(sql);
        await using var probe = api.Database();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(probe.Database.GetConnectionString()!)
            .AddInterceptors(capture)
            .Options;
        await using var intercepted = new AppDbContext(options);
        await new Duplicates(intercepted).FindAsync();
        var reading = Assert.Single(sql, q => q.Contains("FROM \"Incidents\"", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("\"CreatedAt\" DESC", reading);
    }

    [Fact]
    public async Task ADM_40_deux_cents_paires_au_plus_les_plus_recentes_d_abord_meme_importees_dans_le_desordre()
    {
        var admin = api.Client("Admin", "admin.adm40v");
        var baseAt = new DateTime(2031, 3, 1, 12, 0, 0, DateTimeKind.Utc);   // plus récent que les autres tests
        var ids = new List<int>();
        for (var i = 0; i < 22; i++) ids.Add(Id(await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Alerte volume adm40v")))));
        try
        {
            await using (var db = api.Database())
            {
                // 22 enregistrements du même titre : 231 paires. Les dates ne suivent pas les numéros.
                for (var i = 0; i < 22; i++) (await db.Incidents.FindAsync(ids[i]))!.CreatedAt = baseAt.AddHours(i * 7 % 22);
                await db.SaveChangesAsync();
            }
            var expected = (from i in Enumerable.Range(0, 22) from j in Enumerable.Range(0, 22) where i < j select baseAt.AddHours(j * 7 % 22))
                .OrderDescending().Take(200).ToList();
            var found = (await Json(await admin.GetAsync("/api/admin/duplicates"))).EnumerateArray()
                .Select(p => p.GetProperty("second").GetProperty("createdAt").GetDateTime()).ToList();
            Assert.Equal(expected, found);
        }
        finally
        {
            await using var db = api.Database();
            await db.Incidents.Where(x => ids.Contains(x.Id)).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task ADM_40_les_liens_et_commentaires_des_paires_se_comptent_en_quelques_requetes()
    {
        // #1013 : chaque côté de chaque paire comptait ses liens et ses commentaires, jusqu'à 800 requêtes pour 200 paires.
        var admin = api.Client("Admin", "admin.adm40q");
        var first = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("Lenteur VPN adm40q 00")));
        var second = await Json(await admin.PostAsJsonAsync("/api/incidents", Incident("lenteur vpn — adm40q 00")));
        var change = await Json(await admin.PostAsJsonAsync("/api/changes", new
        {
            title = "Changement adm40q", changeType = "Normal", risk = "Faible", implementationPlan = "p", backoutPlan = "b"
        }));
        // Un lien dans chaque sens, un lien entre les deux côtés (compté de chaque côté), deux commentaires.
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(first), toReference = Ref(change) }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "change", fromId = Id(change), toReference = Ref(second) }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(first), toReference = Ref(second) }));
        await Json(await admin.PostAsJsonAsync("/api/comments", new { type = "incident", id = Id(second), body = "Même lenteur." }));
        await Json(await admin.PostAsJsonAsync("/api/comments", new { type = "incident", id = Id(second), body = "Toujours." }));

        using var sql = new ResilienceTests.SqlCounter(api);
        var pair = Assert.Single(await PairsWith(admin, Id(first)));
        var before = sql.Take();
        var side = (Id(pair.GetProperty("first")) == Id(first) ? ("first", "second") : ("second", "first"));
        Assert.Equal((2, 0), (pair.GetProperty(side.Item1).GetProperty("links").GetInt32(), pair.GetProperty(side.Item1).GetProperty("comments").GetInt32()));
        Assert.Equal((2, 2), (pair.GetProperty(side.Item2).GetProperty("links").GetInt32(), pair.GetProperty(side.Item2).GetProperty("comments").GetInt32()));

        // Dix paires de plus : autant de requêtes qu'avant, à quelques-unes près.
        for (var i = 1; i <= 10; i++)
        {
            await Json(await admin.PostAsJsonAsync("/api/incidents", Incident($"Lenteur VPN adm40q {i:00}")));
            await Json(await admin.PostAsJsonAsync("/api/incidents", Incident($"lenteur vpn adm40q {i:00}")));
        }
        sql.Take();
        var pairs = (await Json(await admin.GetAsync("/api/admin/duplicates"))).EnumerateArray().ToList();
        var after = sql.Take();
        Assert.True(after - before < 10, $"{before} commandes SQL avant, {after} avec dix paires de plus : les paires se comptent une à une.");
        Assert.Equal(11, pairs.Count(p => p.GetProperty("first").GetProperty("title").GetString()!.Contains("adm40q")));
    }

    private sealed class SqlCapture(List<string> log) : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        {
            log.Add(command.CommandText);
            return base.ReaderExecutingAsync(command, eventData, result, ct);
        }
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tafarina.Api.Tests;

/// <summary>Constats M2, M4, M5 et M6 de la revue du 2026-10-06.</summary>
[Collection("api-pratiques")]
public class ProblemLifecycleTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task<int> CreateProblem(HttpClient client, string title) =>
        (await Json(await client.PostAsJsonAsync("/api/problems", new
        {
            title, description = "d", impact = "Moyen", urgency = "Moyenne", category = "Test", affectedService = "Test"
        }))).GetProperty("id").GetInt32();

    private static object Raci(string responsible) => new[]
    {
        new { role = "R", assigneeType = "User", assigneeId = responsible, assigneeDisplayName = responsible },
        new { role = "A", assigneeType = "User", assigneeId = "lova.rabe", assigneeDisplayName = "Lova Rabe" }
    };

    private static async Task CreateAction(HttpClient client, int problemId, string title, string responsible, DateTime? due) =>
        await Json(await client.PostAsJsonAsync($"/api/problems/{problemId}/actions",
            new { title, description = "", dueDate = due, raci = Raci(responsible) }));

    private static async Task<JsonElement[]> MyActions(HttpClient client) =>
        (await Json(await client.GetAsync("/api/console"))).GetProperty("myActions").EnumerateArray().ToArray();

    [Fact]
    public async Task M2_mes_actions_ne_dependent_pas_de_la_casse_de_l_identifiant()
    {
        var admin = api.Client();
        var id = await CreateProblem(admin, "M2 casse");
        await CreateAction(admin, id, "M2 pour Tiana", "tiana.ravelo", null);

        // Données enregistrées en minuscules, utilisateur connecté avec une
        // autre casse : avant correction, « Mes actions » était vide.
        var mine = await MyActions(api.Client("User", "Tiana.Ravelo"));
        Assert.Contains(mine, a => a.GetProperty("title").GetString() == "M2 pour Tiana");

        var filtered = await Json(await api.Client("User", "Tiana.Ravelo").GetAsync("/api/actions?assignee=Tiana.Ravelo"));
        Assert.Contains(filtered.EnumerateArray(), a => a.GetProperty("title").GetString() == "M2 pour Tiana");
    }

    [Fact]
    public async Task Issue_959_le_suivi_des_actions_se_lit_par_pages_avec_son_total()
    {
        // #959 (option A, partie 1) : `page` et `size` rendent une page et le total dans X-Total-Count, comme le
        // socle commun ; sans `page`, la liste reste entière (aucun appelant ne perd de ligne) et porte le total.
        var admin = api.Client();
        var id = await CreateProblem(admin, "959 pages");
        var day = new DateTime(2031, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var i = 0; i < 3; i++) await CreateAction(admin, id, $"959 action {i}", "pages.959", day.AddDays(i));

        async Task<(string[] Titles, string? Total)> Read(string query)
        {
            var res = await admin.GetAsync("/api/actions?assignee=pages.959" + query);
            var titles = (await Json(res)).EnumerateArray().Select(a => a.GetProperty("title").GetString()!).ToArray();
            return (titles, res.Headers.TryGetValues("X-Total-Count", out var v) ? v.Single() : null);
        }

        var first = await Read("&page=1&size=2");
        Assert.Equal(["959 action 0", "959 action 1"], first.Titles);
        Assert.Equal("3", first.Total);
        var second = await Read("&page=2&size=2");
        Assert.Equal(["959 action 2"], second.Titles);
        Assert.Equal("3", second.Total);
        // `pageSize`, nom de la décision du 2027-01-02, vaut `size`.
        Assert.Equal(["959 action 2"], (await Read("&page=2&pageSize=2")).Titles);
        var whole = await Read("");
        Assert.Equal(["959 action 0", "959 action 1", "959 action 2"], whole.Titles);
        Assert.Equal("3", whole.Total);
    }

    [Fact]
    public async Task M4_un_probleme_rouvert_n_est_plus_clos()
    {
        var manager = api.Client("Manager", "lova.rabe");
        var id = await CreateProblem(manager, "M4 réouverture");
        var problem = await Json(await manager.GetAsync($"/api/problems/{id}"));
        object Update(string status) => new
        {
            title = "M4 réouverture", description = "d", status, impact = "Moyen", urgency = "Moyenne",
            category = "Test", affectedService = "Test", knownErrorWorkaround = (string?)null, rootCause = (string?)null,
            closureCode = "Non retenu",  // clôture depuis Nouveau (PRB-13)
            reopenReason = "Réouverture motivée (PRB-10)"
        };

        var closed = await Json(await manager.PutAsJsonAsync($"/api/problems/{id}", Update("Clos")));
        Assert.NotEqual(JsonValueKind.Null, closed.GetProperty("closedAt").ValueKind);

        var reopened = await Json(await manager.PutAsJsonAsync($"/api/problems/{id}", Update("En analyse")));
        Assert.Equal(JsonValueKind.Null, reopened.GetProperty("closedAt").ValueKind);
    }

    [Fact]
    public async Task PRB_15_une_action_a_un_titre_et_un_probleme_clos_n_en_recoit_plus()
    {
        // #940 : titre vide et problème clos acceptés (200) avant la correction.
        var manager = api.Client("Manager", "lova.rabe");
        var id = await CreateProblem(manager, "PRB-15 actions");
        object Body(string title) => new { title, description = "", dueDate = (DateTime?)null, raci = Raci("tiana.ravelo") };
        var blank = await manager.PostAsJsonAsync($"/api/problems/{id}/actions", Body("  "));
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.Contains("titre", await blank.Content.ReadAsStringAsync());
        var action = await Json(await manager.PostAsJsonAsync($"/api/problems/{id}/actions", Body("Remplacer le commutateur")));
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.PutAsJsonAsync($"/api/actions/{action.GetProperty("id").GetInt32()}", Body(""))).StatusCode);

        await Json(await manager.PutAsJsonAsync($"/api/problems/{id}", new
        {
            title = "PRB-15 actions", description = "d", status = "Clos", impact = "Moyen", urgency = "Moyenne",
            category = "Test", affectedService = "Test", closureCode = "Non retenu"
        }));
        var closed = await manager.PostAsJsonAsync($"/api/problems/{id}/actions", Body("Action après la clôture"));
        Assert.Equal(HttpStatusCode.BadRequest, closed.StatusCode);
        Assert.Contains("clos", await closed.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task M5_la_recherche_ignore_la_casse()
    {
        var client = api.Client();
        await CreateProblem(client, "M5 Déconnexions VPN récurrentes");
        foreach (var q in new[] { "vpn", "VPN", "m5 déconnexions" })
        {
            var found = await Json(await client.GetAsync($"/api/problems?q={Uri.EscapeDataString(q)}"));
            Assert.True(found.GetArrayLength() >= 1, $"aucun résultat pour « {q} »");
        }
    }

    [Fact]
    public async Task M6_une_action_n_est_en_retard_qu_apres_son_echeance()
    {
        var admin = api.Client();
        var id = await CreateProblem(admin, "M6 échéances");
        var today = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);  // comme l'interface : date seule, minuit UTC
        await CreateAction(admin, id, "M6 due aujourd'hui", "rado.m6", today);
        await CreateAction(admin, id, "M6 due hier", "rado.m6", today.AddDays(-1));

        var mine = await MyActions(api.Client("User", "rado.m6"));
        bool Overdue(string title) => mine.Single(a => a.GetProperty("title").GetString() == title).GetProperty("overdue").GetBoolean();
        Assert.False(Overdue("M6 due aujourd'hui"));
        Assert.True(Overdue("M6 due hier"));
    }

    [Fact]
    public async Task F15_constat_19_le_registre_compte_les_actions_en_retard_de_chaque_probleme()
    {
        var admin = api.Client();
        var id = await CreateProblem(admin, "Constat 19 retards");
        var today = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
        await CreateAction(admin, id, "19 due hier", "rado.c19", today.AddDays(-1));
        await CreateAction(admin, id, "19 due aujourd'hui", "rado.c19", today);
        await CreateAction(admin, id, "19 sans échéance", "rado.c19", null);
        // Une action terminée n'est jamais en retard, même échue.
        await CreateAction(admin, id, "19 terminée hier", "rado.c19", today.AddDays(-1));
        var finished = (await Json(await admin.GetAsync($"/api/problems/{id}"))).GetProperty("actions").EnumerateArray()
            .Single(a => a.GetProperty("title").GetString() == "19 terminée hier");
        await Json(await admin.PutAsJsonAsync($"/api/actions/{finished.GetProperty("id").GetInt32()}", new
        {
            title = "19 terminée hier", description = "", status = "Terminée", dueDate = today.AddDays(-1), raci = Raci("rado.c19")
        }));

        var row = (await Json(await admin.GetAsync("/api/problems?q=Constat 19 retards"))).EnumerateArray()
            .Single(p => p.GetProperty("id").GetInt32() == id);
        Assert.Equal(4, row.GetProperty("actionsCount").GetInt32());
        Assert.Equal(1, row.GetProperty("overdueActionsCount").GetInt32());
    }
}

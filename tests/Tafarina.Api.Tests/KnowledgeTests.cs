using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tafarina.Api.Tests;

/// <summary>Connaissances au-delà du MVP : KB-11, KB-12, KB-14, KB-17, KB-18, KB-21.</summary>
[Collection("api-pratiques")]
public class KnowledgeTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task<string> Refused(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == HttpStatusCode.BadRequest, $"Attendu 400, reçu {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;
    private static bool IsNull(JsonElement e, string p) => e.GetProperty(p).ValueKind == JsonValueKind.Null;

    private static object Article(string title, string? status = null, string content = "## Étapes\n1. Redémarrer",
        string type = "Solution", DateTime? review = null, string? owner = null) => new
        {
            title, description = "Résumé", status, articleType = type, content, keywords = "test", reviewDate = review,
            ownerType = owner is null ? null : "User", ownerId = owner, ownerDisplayName = owner
        };

    private static IEnumerable<(string Ref, string Status)> Lines(JsonElement console, string group) =>
        console.GetProperty("management").GetProperty(group).EnumerateArray()
            .Select(x => (x.GetProperty("reference").GetString()!, x.GetProperty("status").GetString()!));

    // KB-16 : un autre compte rédige, le gestionnaire publie (quatre yeux).
    private HttpClient Writer => api.Client("User", "redacteur.kb");

    [Fact]
    public async Task KB_11_sans_date_de_revue_la_publication_la_fixe_a_un_an()
    {
        var m = api.Client("Manager");
        var a = await Json(await Writer.PostAsJsonAsync("/api/knowledge", Article("KB-11")));
        var published = await Json(await m.PutAsJsonAsync($"/api/knowledge/{Id(a)}", Article("KB-11", "Publié")));
        Assert.Equal(DateTime.UtcNow.Date.AddMonths(12), published.GetProperty("reviewDate").GetDateTime().Date);

        var fixedDate = DateTime.UtcNow.Date.AddMonths(3);
        var b = await Json(await Writer.PostAsJsonAsync("/api/knowledge", Article("KB-11 bis", review: fixedDate)));
        var kept = await Json(await m.PutAsJsonAsync($"/api/knowledge/{Id(b)}", Article("KB-11 bis", "Publié", review: fixedDate)));
        Assert.Equal(fixedDate, kept.GetProperty("reviewDate").GetDateTime().Date);
    }

    [Fact]
    public async Task KB_11_une_revue_passee_se_recalcule_a_la_publication()
    {
        var m = api.Client("Manager");
        // Revue passée : la publication la reporte à un an, comme une revue vide.
        var past = DateTime.UtcNow.Date.AddMonths(-1);
        var a = await Json(await Writer.PostAsJsonAsync("/api/knowledge", Article("KB-11 revue passée", review: past)));
        var published = await Json(await m.PutAsJsonAsync($"/api/knowledge/{Id(a)}", Article("KB-11 revue passée", "Publié", review: past)));
        Assert.Equal(DateTime.UtcNow.Date.AddMonths(12), published.GetProperty("reviewDate").GetDateTime().Date);

        // La date de revue d'un article publié se modifie librement (KB-03) ; une date future est gardée.
        var later = DateTime.UtcNow.Date.AddMonths(6);
        var moved = await Json(await m.PutAsJsonAsync($"/api/knowledge/{Id(a)}", Article("KB-11 revue passée", "Publié", review: later)));
        Assert.Equal((later, "Publié"), (moved.GetProperty("reviewDate").GetDateTime().Date, moved.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task KB_11_la_republication_par_retouche_garde_une_revue_passee()
    {
        // Décision du mainteneur du 2027-01-02 (#1011, option B) : seul le passage au statut Publié recalcule la date de
        // revue ; la retouche d'un gestionnaire republie l'article (KB-03, KB-15) sans la reporter.
        var m = api.Client("Manager");
        var past = DateTime.UtcNow.Date.AddMonths(-1);
        var a = await Json(await Writer.PostAsJsonAsync("/api/knowledge", Article("KB-11 retouche", review: past)));
        var url = $"/api/knowledge/{Id(a)}";
        Assert.Equal(DateTime.UtcNow.Date.AddMonths(12), (await Json(await m.PutAsJsonAsync(url, Article("KB-11 retouche", "Publié", review: past)))).GetProperty("reviewDate").GetDateTime().Date);
        await Json(await m.PutAsJsonAsync(url, Article("KB-11 retouche", "Publié", review: past)));   // date remise à la main (KB-03)

        var retouched = await Json(await m.PutAsJsonAsync(url, Article("KB-11 retouche", "Publié", "## Étapes\n1. Redémarrer\n2. Vérifier", review: past)));
        Assert.Equal((2, "Publié", past), (retouched.GetProperty("version").GetInt32(), retouched.GetProperty("status").GetString(),
            retouched.GetProperty("reviewDate").GetDateTime().Date));
    }

    [Fact]
    public async Task KB_03_un_article_publie_ne_se_vide_pas_de_sa_date_de_revue()
    {
        var m = api.Client("Manager");
        var a = await Json(await Writer.PostAsJsonAsync("/api/knowledge", Article("KB-03 revue vidée")));
        var url = $"/api/knowledge/{Id(a)}";
        var published = await Json(await m.PutAsJsonAsync(url, Article("KB-03 revue vidée", "Publié")));
        var review = published.GetProperty("reviewDate").GetDateTime().Date;

        // Décision du mainteneur du 2026-12-31 (#930) : vider la date d'un article publié est refusé, la date reste.
        Assert.Contains("date de revue", await Refused(await m.PutAsJsonAsync(url, Article("KB-03 revue vidée", "Publié"))));
        var kept = await Json(await m.GetAsync(url));
        Assert.Equal((review, "Publié"), (kept.GetProperty("reviewDate").GetDateTime().Date, kept.GetProperty("status").GetString()));

        // Geste voisin : la garde ne vise que l'article qui reste publié ; l'archiver sans date reste permis.
        var archived = await Json(await m.PutAsJsonAsync(url, Article("KB-03 revue vidée", "Archivé")));
        Assert.True(IsNull(archived, "reviewDate"));
    }

    [Fact]
    public async Task KB_18_archiver_et_reactiver_sont_des_decisions_de_gestionnaire()
    {
        var u = api.Client("User", "redacteur.kb18");
        var m = api.Client("Manager");
        var a = await Json(await u.PostAsJsonAsync("/api/knowledge", Article("KB-18")));
        var url = $"/api/knowledge/{Id(a)}";

        Assert.Equal(HttpStatusCode.Forbidden, (await u.PutAsJsonAsync(url, Article("KB-18", "Archivé"))).StatusCode);
        await Json(await m.PutAsJsonAsync(url, Article("KB-18", "Archivé")));
        Assert.Equal(HttpStatusCode.Forbidden, (await u.PutAsJsonAsync(url, Article("KB-18", "Brouillon"))).StatusCode);
        Assert.Equal("Brouillon", (await Json(await m.PutAsJsonAsync(url, Article("KB-18", "Brouillon")))).GetProperty("status").GetString());

        // La retouche d'un article publié par un User le ramène toujours en brouillon (KB-03).
        await Json(await m.PutAsJsonAsync(url, Article("KB-18", "Publié")));
        var demoted = await Json(await u.PutAsJsonAsync(url, Article("KB-18 retouché", "Publié")));
        Assert.Equal("Brouillon", demoted.GetProperty("status").GetString());
    }

    [Fact]
    public async Task KB_21_un_brouillon_soumis_remonte_dans_les_decisions()
    {
        var u = api.Client("User", "redacteur.kb21");
        var m = api.Client("Manager");
        var empty = await Json(await u.PostAsJsonAsync("/api/knowledge", Article("KB-21 vide", content: "")));
        Assert.Contains("contenu", await Refused(await u.PostAsync($"/api/knowledge/{Id(empty)}/submit", null)));

        var a = await Json(await u.PostAsJsonAsync("/api/knowledge", Article("KB-21")));
        var submitted = await Json(await u.PostAsync($"/api/knowledge/{Id(a)}/submit", null));
        Assert.False(IsNull(submitted, "submittedAt"));
        Assert.Contains((Ref(a), "À publier"), Lines(await Json(await m.GetAsync("/api/console")), "decisions"));

        var published = await Json(await m.PutAsJsonAsync($"/api/knowledge/{Id(a)}", Article("KB-21", "Publié")));
        Assert.True(IsNull(published, "submittedAt"));
        Assert.DoesNotContain(Ref(a), Lines(await Json(await m.GetAsync("/api/console")), "decisions").Select(l => l.Ref));
    }

    [Fact]
    public async Task KB_17_revue_confirmee_par_le_responsable_ou_archivage_demande()
    {
        var owner = api.Client("User", "responsable.kb17");
        var other = api.Client("User", "autre.kb17");
        var m = api.Client("Manager");
        var a = await Json(await Writer.PostAsJsonAsync("/api/knowledge", Article("KB-17", owner: "responsable.kb17")));
        var url = $"/api/knowledge/{Id(a)}";
        Assert.Contains("publié", await Refused(await owner.PostAsJsonAsync($"{url}/review", new { nextReviewDate = (DateTime?)null })));
        await Json(await m.PutAsJsonAsync(url, Article("KB-17", "Publié", owner: "responsable.kb17")));

        Assert.Equal(HttpStatusCode.Forbidden, (await other.PostAsJsonAsync($"{url}/review", new { nextReviewDate = (DateTime?)null })).StatusCode);
        await Refused(await owner.PostAsJsonAsync($"{url}/review", new { nextReviewDate = DateTime.UtcNow.AddDays(-1) }));
        var next = DateTime.UtcNow.Date.AddMonths(6);
        var reviewed = await Json(await owner.PostAsJsonAsync($"{url}/review", new { nextReviewDate = next }));
        Assert.Equal("Publié", reviewed.GetProperty("status").GetString());
        Assert.Equal(next, reviewed.GetProperty("reviewDate").GetDateTime().Date);
        Assert.Equal("responsable.kb17", reviewed.GetProperty("lastReviewedBy").GetString());

        Assert.Contains("Motiver", await Refused(await owner.PostAsJsonAsync($"{url}/archive-request", new { reason = " " })));
        await Json(await owner.PostAsJsonAsync($"{url}/archive-request", new { reason = "Procédure remplacée par KB-xxx" }));
        Assert.Contains((Ref(a), "Archivage demandé"), Lines(await Json(await m.GetAsync("/api/console")), "decisions"));
        var archived = await Json(await m.PutAsJsonAsync(url, Article("KB-17", "Archivé", owner: "responsable.kb17")));
        Assert.True(IsNull(archived, "archiveRequestedAt"));
    }

    [Fact]
    public async Task KB_03_un_tiers_ne_se_designe_pas_responsable_pour_faire_la_revue()
    {
        var owner = api.Client("User", "responsable.kb03");
        var other = api.Client("User", "tiers.kb03");
        var m = api.Client("Manager");
        var a = await Json(await Writer.PostAsJsonAsync("/api/knowledge", Article("KB-03 responsable", owner: "responsable.kb03")));
        var url = $"/api/knowledge/{Id(a)}";
        var review = (await Json(await m.PutAsJsonAsync(url, Article("KB-03 responsable", "Publié", owner: "responsable.kb03"))))
            .GetProperty("reviewDate").GetDateTime();   // renvoyée comme le formulaire (KB-03, #930)
        await Json(await owner.PostAsJsonAsync($"{url}/archive-request", new { reason = "Procédure remplacée" }));

        // Refusé : un tiers se désigne responsable (400), sa revue reste refusée (403), la demande d'archivage tient.
        Assert.Contains("responsable", await Refused(await other.PutAsJsonAsync(url, Article("KB-03 responsable", owner: "tiers.kb03", review: review))));
        Assert.Equal(HttpStatusCode.Forbidden, (await other.PostAsJsonAsync($"{url}/review", new { nextReviewDate = (DateTime?)null })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.PostAsJsonAsync($"{url}/archive-request", new { reason = "Tiers" })).StatusCode);
        var kept = await Json(await m.GetAsync(url));
        Assert.Equal("responsable.kb03", kept.GetProperty("ownerId").GetString());
        Assert.False(IsNull(kept, "archiveRequestedAt"));

        // Permis : le responsable passe la main (l'article reste publié), un gestionnaire réaffecte.
        var handed = await Json(await owner.PutAsJsonAsync(url, Article("KB-03 responsable", owner: "tiers.kb03", review: review)));
        Assert.Equal("tiers.kb03", handed.GetProperty("ownerId").GetString());
        Assert.Equal("Publié", handed.GetProperty("status").GetString());
        var back = await Json(await m.PutAsJsonAsync(url, Article("KB-03 responsable", owner: "responsable.kb03", review: review)));
        Assert.Equal("responsable.kb03", back.GetProperty("ownerId").GetString());

        // Permis : un article sans responsable se voit désigner le sien librement.
        var free = await Json(await Writer.PostAsJsonAsync("/api/knowledge", Article("KB-03 sans responsable")));
        var mine = await Json(await other.PutAsJsonAsync($"/api/knowledge/{Id(free)}", Article("KB-03 sans responsable", owner: "tiers.kb03")));
        Assert.Equal("tiers.kb03", mine.GetProperty("ownerId").GetString());
    }

    [Fact]
    public async Task KB_14_et_KB_12_utilisation_et_article_d_erreur_connue_a_archiver()
    {
        var m = api.Client("Manager");
        var a = await Json(await Writer.PostAsJsonAsync("/api/knowledge", Article("KB-12 erreur connue", type: "Erreur connue")));
        await Json(await m.PutAsJsonAsync($"/api/knowledge/{Id(a)}", Article("KB-12 erreur connue", "Publié", type: "Erreur connue")));

        // KB-14 : un incident résolu grâce à l'article.
        var inc = await Json(await m.PostAsJsonAsync("/api/incidents", new { title = "KB-14", impact = "Faible", urgency = "Faible" }));
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(inc), toReference = Ref(a) }));
        var usage = await Json(await m.GetAsync($"/api/knowledge/{Id(a)}/usage"));
        Assert.Equal(1, usage.GetProperty("incidents").GetInt32());
        Assert.Equal(0, usage.GetProperty("requests").GetInt32());

        // KB-12 : le problème relié est clos « Corrigé » → l'article est proposé à l'archivage.
        object P(string? status, string? closure = null) => new
        {
            title = "KB-12", description = "d", status, impact = "Moyen", urgency = "Moyenne", category = "c", affectedService = "s",
            knownErrorWorkaround = "Relancer", rootCause = status is "Résolu" or "Clos" ? "Fuite" : null, closureCode = closure,
            source = "Proactif"
        };
        var p = await Json(await m.PostAsJsonAsync("/api/problems", P(null)));
        var url = $"/api/problems/{Id(p)}";
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "problem", fromId = Id(p), toReference = Ref(a) }));
        Assert.DoesNotContain(Ref(a), Lines(await Json(await m.GetAsync("/api/console")), "reviewsDue").Select(l => l.Ref));
        await Json(await m.PutAsJsonAsync(url, P("En analyse")));
        await Json(await m.PutAsJsonAsync(url, P("Erreur connue")));
        var action = await Json(await m.PostAsJsonAsync($"{url}/actions", new
        {
            title = "Corriger", description = "", dueDate = (DateTime?)null,
            raci = new[]
            {
                new { role = "R", assigneeType = "User", assigneeId = "fara.rasoa", assigneeDisplayName = "Fara" },
                new { role = "A", assigneeType = "User", assigneeId = "lova.rabe", assigneeDisplayName = "Lova" }
            }
        }));
        await Json(await m.PutAsJsonAsync($"/api/actions/{Id(action)}", new
        {
            title = "Corriger", description = "", status = "Terminée", dueDate = (DateTime?)null,
            raci = new[]
            {
                new { role = "R", assigneeType = "User", assigneeId = "fara.rasoa", assigneeDisplayName = "Fara" },
                new { role = "A", assigneeType = "User", assigneeId = "lova.rabe", assigneeDisplayName = "Lova" }
            }
        }));
        await Json(await m.PutAsJsonAsync(url, P("Résolu")));
        await Json(await m.PutAsJsonAsync(url, P("Clos", "Corrigé")));
        Assert.Contains((Ref(a), "À archiver : problème corrigé"), Lines(await Json(await m.GetAsync("/api/console")), "reviewsDue"));
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceContinuityManagement;

namespace Tafarina.Api.Tests;

/// <summary>Gestion de la continuité des services, étape 6 (F20) : le catalogue embarqué des points de préparation (SCM-40), sans base.</summary>
public class PreparationCatalogTests
{
    [Fact]
    public void SCM_40_les_27_points_du_guide_quatre_sensibles_et_leur_origine()
    {
        var seed = PreparationPoints.Seed().ToList();
        Assert.Equal(27, seed.Count);
        Assert.Equal(Enumerable.Range(1, 27), seed.Select(p => p.Id));
        Assert.Equal(27, seed.Select(p => p.Reference).Distinct().Count());
        Assert.All(seed, p => Assert.Equal((PreparationPoint.FromGuide, true, ""), (p.Origin, p.Active, p.Description)));
        Assert.Equal(["IV.a", "VI.b", "VIII.b", "VIII.c"], seed.Where(p => p.Sensitive).Select(p => p.Reference));
        // Renommé, ou ajouté, un point n'est plus celui du guide.
        Assert.Equal(PreparationPoint.FromGuide, PreparationPoints.OriginOf("IX.a", "Les indispensables techniques", "Médias d'installation"));
        Assert.Equal(PreparationPoint.FromOrganisation, PreparationPoints.OriginOf("IX.a", "Les indispensables techniques", "Supports d'installation"));
        Assert.Equal(PreparationPoint.FromOrganisation, PreparationPoints.OriginOf("", "Chez nous", "Groupe électrogène"));
    }

    [Fact]
    public void SCM_41_revue_annuelle_articles_en_revue_echue_et_taux_de_preparation()
    {
        var today = new DateTime(2027, 6, 15);
        static PreparationArticle Article(bool usable) => new(1, "KB-1", "Où sont les médias", usable ? "Publié" : "Archivé", null, usable);
        PreparationState Ready(DateTime? reviewed) => new() { Status = PreparationState.Ready, ReviewedOn = reviewed, Note = "Armoire forte." };
        // À jour jusqu'au jour anniversaire inclus, à revoir le lendemain ; un point jamais daté est à revoir.
        Assert.Null(PreparationStates.ToReviewWhy(Ready(new DateTime(2026, 6, 15)), [], today));
        Assert.Equal("Revue annuelle passée.", PreparationStates.ToReviewWhy(Ready(new DateTime(2026, 6, 14)), [], today));
        Assert.NotNull(PreparationStates.ToReviewWhy(Ready(null), [], today));
        // Tous ses articles hors d'usage : à revoir ; un seul encore bon suffit ; À faire et Sans objet ne se revoient pas.
        Assert.Contains("articles", PreparationStates.ToReviewWhy(Ready(today), [Article(false), Article(false)], today));
        Assert.Null(PreparationStates.ToReviewWhy(Ready(today), [Article(false), Article(true)], today));
        Assert.Null(PreparationStates.ToReviewWhy(new PreparationState { Status = PreparationState.NotApplicable }, [], today));
        // Un article prouve tant qu'il est Publié et que sa revue n'est pas échue (le jour même compte encore).
        Assert.True(PreparationStates.Usable("Publié", today, today));
        Assert.False(PreparationStates.Usable("Publié", today.AddDays(-1), today));
        Assert.False(PreparationStates.Usable("Archivé", null, today));

        // Taux : Prêts et à jour / actifs hors Sans objet.
        static PreparationPointState Point(string effective) => new(1, "", "", "", "", "", false, effective, effective, null, null, null, null, null, false, null, [], null, null);
        var rate = PreparationStates.Rate([Point("Prêt"), Point("À revoir"), Point("À faire"), Point("Sans objet")]);
        Assert.Equal((1, 3, 33.3), (rate.Ready, rate.Total, rate.Percent));
        Assert.Null(PreparationStates.Rate([Point("Sans objet")]).Percent);
        // Qui tient l'état : l'organisation toujours, un périmètre désigné, sinon l'organisation.
        var settings = new ContinuitySettings { OwnPreparationPerimeters = [7] };
        Assert.Equal((1, 7, 1), (PreparationStates.Holder(1, settings), PreparationStates.Holder(7, settings), PreparationStates.Holder(8, settings)));
    }
}

/// <summary>Étape 6a (F20) : le référentiel des points de préparation, tenu par l'Admin (SCM-40).</summary>
[Collection("api-pratiques")]
public class PreparationPointsTests(ApiFixture api)
{
    private const string Url = "/api/settings/preparation-points";

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task<string> Refusal(HttpResponseMessage res, HttpStatusCode expected = HttpStatusCode.BadRequest)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == expected, $"HTTP {(int)res.StatusCode} au lieu de {(int)expected} : {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    private static JsonElement Point(JsonElement list, Func<JsonElement, bool> which) => list.GetProperty("points").EnumerateArray().Single(which);

    [Fact]
    public async Task SCM_40_referentiel_des_points_de_preparation_structure_embarquee_et_points_de_l_organisation()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var admin = api.Client("Admin", $"admin.{tag}");
        // Réservé à l'Admin.
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager", $"chef.{tag}").GetAsync(Url)).StatusCode);

        // La structure embarquée et sa source.
        var list = await Json(await admin.GetAsync(Url));
        var source = list.GetProperty("source");
        Assert.Equal(("ANSSI", "Préparer la remédiation", "version 1.0, janvier 2026"),
            (source.GetProperty("publisher").GetString(), source.GetProperty("title").GetString(), source.GetProperty("version").GetString()));
        Assert.Contains("n'engage pas l'ANSSI", source.GetProperty("notice").GetString());
        var media = Point(list, p => p.GetProperty("reference").GetString() == "IX.a");
        Assert.Equal(("Médias d'installation", "Les indispensables techniques", "Guide de l'ANSSI", false, true), (media.GetProperty("title").GetString(),
            media.GetProperty("theme").GetString(), media.GetProperty("origin").GetString(), media.GetProperty("sensitive").GetBoolean(), media.GetProperty("active").GetBoolean()));
        Assert.True(Point(list, p => p.GetProperty("reference").GetString() == "VIII.c").GetProperty("sensitive").GetBoolean());

        // L'organisation ajoute un point, le décrit, le dit sensible, le désactive : il est le sien.
        var added = Point(await Json(await admin.PutAsJsonAsync(Url, new { points = new[] { new { theme = "Chez nous", title = $"Groupe électrogène {tag}" } } })),
            p => p.GetProperty("title").GetString() == $"Groupe électrogène {tag}");
        var id = added.GetProperty("id").GetInt32();
        Assert.Equal(("Organisation", true, false), (added.GetProperty("origin").GetString(), added.GetProperty("active").GetBoolean(), added.GetProperty("sensitive").GetBoolean()));
        Assert.True(added.GetProperty("position").GetInt32() > 27);
        var changed = Point(await Json(await admin.PutAsJsonAsync(Url, new { points = new[] { new { id, description = "Plein fait chaque trimestre.", sensitive = true, active = false } } })),
            p => p.GetProperty("id").GetInt32() == id);
        Assert.Equal(("Plein fait chaque trimestre.", true, false, $"Groupe électrogène {tag}"), (changed.GetProperty("description").GetString(),
            changed.GetProperty("sensitive").GetBoolean(), changed.GetProperty("active").GetBoolean(), changed.GetProperty("title").GetString()));

        // Refus : rien à faire, point inconnu, intitulé vide ou trop long ; rien n'est alors enregistré.
        Assert.Contains("au moins un point", await Refusal(await admin.PutAsJsonAsync(Url, new { points = Array.Empty<object>() })));
        Assert.Contains("n'existe pas", await Refusal(await admin.PutAsJsonAsync(Url, new { points = new[] { new { id = 999999, title = "X" } } }), HttpStatusCode.NotFound));
        Assert.Contains("un thème et un intitulé", await Refusal(await admin.PutAsJsonAsync(Url, new { points = new object[] { new { id, active = true }, new { theme = "Chez nous", title = " " } } })));
        Assert.False(Point(await Json(await admin.GetAsync(Url)), p => p.GetProperty("id").GetInt32() == id).GetProperty("active").GetBoolean());
        await Refusal(await admin.PutAsJsonAsync(Url, new { points = new[] { new { id, title = new string('x', 201) } } }));
    }

    private const string State = "/api/continuity/preparation";
    private static JsonElement Of(JsonElement list, string reference) => list.GetProperty("points").EnumerateArray().Single(p => p.GetProperty("reference").GetString() == reference);
    private static string Effective(JsonElement p) => p.GetProperty("effective").GetString()!;

    [Fact]
    public async Task SCM_41_etat_de_preparation_tenu_ou_suivi_preuve_revue_et_taux()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var admin = api.Client("Admin", $"admin.{tag}");
        async Task<int> Site(string name) => (await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name }))).GetProperty("id").GetInt32();
        var (own, follower) = (await Site($"Usine {tag}"), await Site($"Agence {tag}"));
        await using (var db = api.Database())
        {
            foreach (var (site, who, role) in new[] { (own, $"gest.{tag}", "Manager"), (own, $"membre.{tag}", "User"), (follower, $"chef.{tag}", "Manager") })
                db.PerimeterAssignments.Add(new PerimeterAssignment { PerimeterId = site, PrincipalType = "User", PrincipalId = who, PrincipalDisplayName = who, Role = role });
            await db.SaveChangesAsync();
        }
        var (manager, chief) = (api.Client("User", $"gest.{tag}"), api.Client("User", $"chef.{tag}"));
        // L'Admin désigne les périmètres qui tiennent leur préparation ; un périmètre inconnu est refusé.
        Assert.Contains("n'existe pas", await Refusal(await admin.PutAsJsonAsync("/api/settings/continuity", new { ownPreparationPerimeters = new[] { 999999 } })));
        var settings = await Json(await admin.PutAsJsonAsync("/api/settings/continuity", new { ownPreparationPerimeters = new[] { own, 1 } }));
        Assert.Equal([own], settings.GetProperty("ownPreparationPerimeters").EnumerateArray().Select(x => x.GetInt32()));
        try
        {
            // L'usine tient son état : tout est À faire. L'agence suit celui de l'organisation, sans pouvoir le tenir.
            Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", $"membre.{tag}").GetAsync($"{State}?perimeter={own}")).StatusCode);
            var mine = await Json(await manager.GetAsync($"{State}?perimeter={own}"));
            Assert.Equal((false, true, own, 0), (mine.GetProperty("follows").GetBoolean(), mine.GetProperty("canEdit").GetBoolean(),
                mine.GetProperty("holder").GetProperty("id").GetInt32(), mine.GetProperty("rate").GetProperty("ready").GetInt32()));
            Assert.Equal("ANSSI", mine.GetProperty("source").GetProperty("publisher").GetString());
            var total = mine.GetProperty("rate").GetProperty("total").GetInt32();
            Assert.True(total >= 27);
            Assert.Equal("À faire", Effective(Of(mine, "IX.a")));
            var followed = await Json(await chief.GetAsync($"{State}?perimeter={follower}"));
            Assert.Equal((true, false, 1), (followed.GetProperty("follows").GetBoolean(), followed.GetProperty("canEdit").GetBoolean(), followed.GetProperty("holder").GetProperty("id").GetInt32()));
            Assert.Contains("suit l'état de préparation de l'organisation", await Refusal(await chief.PutAsJsonAsync($"{State}/22?perimeter={follower}", new { status = "Sans objet", reason = "Rien ici." })));

            // Sans objet demande un motif ; Prêt demande une preuve.
            string Put(int point) => $"{State}/{point}?perimeter={own}";
            Assert.Contains("motif", await Refusal(await manager.PutAsJsonAsync(Put(16), new { status = "Sans objet" })));
            Assert.Equal("Sans objet", Effective(await Json(await manager.PutAsJsonAsync(Put(16), new { status = "Sans objet", reason = "Pas d'assurance cyber." }))));
            Assert.Contains("se prouve", await Refusal(await manager.PutAsJsonAsync(Put(22), new { status = "Prêt" })));
            Assert.Contains("État invalide", await Refusal(await manager.PutAsJsonAsync(Put(22), new { status = "À revoir" })));
            // Un article Brouillon ne prouve rien ; Publié, il prouve le point, avec son responsable.
            var article = await Json(await admin.PostAsJsonAsync("/api/knowledge", new
            {
                title = $"Médias {tag}", description = "Où sont les médias", articleType = "Procédure", content = "Armoire forte, salle 2.", keywords = "pra", perimeterId = own,
            }));
            var articleId = article.GetProperty("id").GetInt32();
            Assert.Contains("n'est pas Publié", await Refusal(await manager.PutAsJsonAsync(Put(22), new { status = "Prêt", articleIds = new[] { articleId } })));
            await Json(await admin.PutAsJsonAsync($"/api/knowledge/{articleId}", new
            {
                title = $"Médias {tag}", description = "Où sont les médias", articleType = "Procédure", content = "Armoire forte, salle 2.", keywords = "pra", status = "Publié",
            }));
            var ready = await Json(await manager.PutAsJsonAsync(Put(22), new { status = "Prêt", articleIds = new[] { articleId }, ownerId = $"gest.{tag}", ownerDisplayName = "Gestionnaire" }));
            Assert.Equal(("Prêt", "Gestionnaire", true), (Effective(ready), ready.GetProperty("ownerDisplayName").GetString(), ready.GetProperty("articles")[0].GetProperty("usable").GetBoolean()));
            Assert.Equal(JsonValueKind.String, ready.GetProperty("reviewDueOn").ValueKind);
            // Un point sensible ne se prouve que par la mention.
            Assert.Contains("sensible", await Refusal(await manager.PutAsJsonAsync(Put(21), new { status = "Prêt", articleIds = new[] { articleId } })));
            var sensitive = await Json(await manager.PutAsJsonAsync(Put(21), new { status = "Prêt", note = "Enveloppe scellée, coffre de la direction." }));
            Assert.Equal(("Prêt", true, "Enveloppe scellée, coffre de la direction."), (Effective(sensitive), sensitive.GetProperty("hasNote").GetBoolean(), sensitive.GetProperty("note").GetString()));
            var rate = (await Json(await manager.GetAsync($"{State}?perimeter={own}"))).GetProperty("rate");
            Assert.Equal((2, total - 1), (rate.GetProperty("ready").GetInt32(), rate.GetProperty("total").GetInt32()));

            // La revue de l'article est passée : le point est À revoir et sort du taux. La revue annuelle passée aussi ; revu, il redevient Prêt.
            await using (var db = api.Database())
            {
                await db.KnowledgeArticles.Where(a => a.Id == articleId).ExecuteUpdateAsync(u => u.SetProperty(a => a.ReviewDate, DateTime.UtcNow.Date.AddDays(-2)));
                await db.PreparationStates.Where(s => s.PerimeterId == own && s.PointId == 21).ExecuteUpdateAsync(u => u.SetProperty(s => s.ReviewedOn, DateTime.UtcNow.Date.AddMonths(-13)));
            }
            var later = await Json(await manager.GetAsync($"{State}?perimeter={own}"));
            Assert.Equal(("À revoir", "Tous ses articles sont archivés ou en revue échue."), (Effective(Of(later, "IX.a")), Of(later, "IX.a").GetProperty("toReviewWhy").GetString()));
            Assert.Equal(("À revoir", "Revue annuelle passée."), (Effective(Of(later, "VIII.c")), Of(later, "VIII.c").GetProperty("toReviewWhy").GetString()));
            Assert.Equal(0, later.GetProperty("rate").GetProperty("ready").GetInt32());
            // Relances du gestionnaire : une ligne pour son périmètre, qui nomme les points ; le poste de pilotage donne le taux.
            var relances = (await Json(await manager.GetAsync("/api/console"))).GetProperty("management").GetProperty("continuityFollowUps").EnumerateArray()
                .Single(x => x.GetProperty("type").GetString() == "continuity-preparation");
            Assert.Equal((own, $"Usine {tag}"), (relances.GetProperty("id").GetInt32(), relances.GetProperty("reference").GetString()));
            Assert.StartsWith("2 à revoir : ", relances.GetProperty("status").GetString());
            Assert.Contains("IX.a Médias d'installation", relances.GetProperty("status").GetString());
            var cockpit = (await Json(await manager.GetAsync($"/api/continuity/capacity?perimeter={own}"))).GetProperty("preparation");
            Assert.Equal((0, total - 1, 2, false), (cockpit.GetProperty("rate").GetProperty("ready").GetInt32(), cockpit.GetProperty("rate").GetProperty("total").GetInt32(),
                cockpit.GetProperty("toReview").GetInt32(), cockpit.GetProperty("follows").GetBoolean()));
            Assert.Equal("Prêt", Effective(await Json(await manager.PutAsJsonAsync(Put(21), new { reviewed = true }))));

            // Un point désactivé ne se tient plus et quitte l'état.
            var added = Point(await Json(await admin.PutAsJsonAsync(Url, new { points = new[] { new { theme = "Chez nous", title = $"Onduleur {tag}", active = false } } })),
                p => p.GetProperty("title").GetString() == $"Onduleur {tag}").GetProperty("id").GetInt32();
            Assert.Contains("désactivé", await Refusal(await manager.PutAsJsonAsync(Put(added), new { status = "Sans objet", reason = "x" })));
            Assert.DoesNotContain(later.GetProperty("points").EnumerateArray(), p => p.GetProperty("pointId").GetInt32() == added);
        }
        finally
        {
            await admin.PutAsJsonAsync("/api/settings/continuity", new { ownPreparationPerimeters = Array.Empty<int>() });
        }
    }

    [Fact]
    public async Task SCM_41_un_article_archive_d_un_autre_perimetre_est_masque_au_perimetre_qui_suit_l_organisation()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var admin = api.Client("Admin", $"admin.{tag}");
        async Task<int> Site(string name) => (await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name }))).GetProperty("id").GetInt32();
        var (hidden, follower) = (await Site($"Siège {tag}"), await Site($"Agence {tag}"));
        await using (var db = api.Database())
        {
            db.PerimeterAssignments.Add(new PerimeterAssignment { PerimeterId = follower, PrincipalType = "User", PrincipalId = $"chef.{tag}", PrincipalDisplayName = "Chef", Role = "Manager" });
            await db.SaveChangesAsync();
        }
        var chief = api.Client("User", $"chef.{tag}");
        var body = new { title = $"Sauvegardes {tag}", description = "Où sont les sauvegardes", articleType = "Procédure", content = "Coffre B.", keywords = "pra", perimeterId = hidden };
        var articleId = (await Json(await admin.PostAsJsonAsync("/api/knowledge", body))).GetProperty("id").GetInt32();
        await Json(await admin.PutAsJsonAsync($"/api/knowledge/{articleId}", new { body.title, body.description, body.articleType, body.content, body.keywords, status = "Publié" }));
        // Un point de l'organisation, prouvé par un article Publié d'un périmètre que le chef d'agence ne voit pas.
        const int point = 24;
        try
        {
            await Json(await admin.PutAsJsonAsync($"{State}/{point}?perimeter=1", new { status = "Prêt", articleIds = new[] { articleId } }));
            JsonElement Proof(JsonElement list) => list.GetProperty("points").EnumerateArray().Single(p => p.GetProperty("pointId").GetInt32() == point).GetProperty("articles")[0];
            // Publié, il est partagé de tous (PER-05) : le périmètre qui suit l'organisation le lit.
            var shared = Proof(await Json(await chief.GetAsync($"{State}?perimeter={follower}")));
            Assert.Equal((articleId, $"Sauvegardes {tag}"), (shared.GetProperty("id").GetInt32(), shared.GetProperty("title").GetString()));

            // Archivé, il ne l'est plus : ni référence ni titre pour l'agence, qui garde le point À revoir ; l'Admin le lit toujours.
            await using (var db = api.Database())
                await db.KnowledgeArticles.Where(a => a.Id == articleId).ExecuteUpdateAsync(u => u.SetProperty(a => a.Status, "Archivé"));
            var list = await Json(await chief.GetAsync($"{State}?perimeter={follower}"));
            Assert.DoesNotContain($"Sauvegardes {tag}", list.GetRawText());
            var masked = Proof(list);
            Assert.Equal((0, "", "Enregistrement d'un autre périmètre", true, false),
                (masked.GetProperty("id").GetInt32(), masked.GetProperty("reference").GetString(), masked.GetProperty("title").GetString(),
                 masked.GetProperty("hidden").GetBoolean(), masked.GetProperty("usable").GetBoolean()));
            Assert.Equal("À revoir", list.GetProperty("points").EnumerateArray().Single(p => p.GetProperty("pointId").GetInt32() == point).GetProperty("effective").GetString());
            var seen = Proof(await Json(await admin.GetAsync($"{State}?perimeter=1")));
            Assert.Equal(($"Sauvegardes {tag}", false), (seen.GetProperty("title").GetString(), seen.GetProperty("hidden").GetBoolean()));
        }
        finally
        {
            await using var db = api.Database();
            await db.PreparationStates.Where(s => s.PerimeterId == 1 && s.PointId == point).ExecuteDeleteAsync();
        }
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Knowledge, batch 3: readers' feedback (KB-13), versions (KB-15), four eyes (KB-16).</summary>
[Collection("api-pratiques")]
public class KnowledgeLot3Tests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static object Article(string content, string? status = null, string owner = "responsable.kb13") => new
    {
        title = "Réinitialiser un mot de passe", description = "", articleType = "Procedure", content, keywords = "", status,
        ownerType = "User", ownerId = owner, ownerDisplayName = owner
    };

    [Fact]
    public async Task KB_16_KB_15_four_eyes_then_versions_kept_at_each_publication()
    {
        var chef = api.Client("Manager", "chef.kb16");
        var writer = api.Client("User", "redacteur.kb16");
        // Only writer: the manager does not publish their own article; the Admin can.
        var own = await Json(await chef.PostAsJsonAsync("/api/knowledge", Article("Procédure écrite par le chef")));
        var refused = await chef.PutAsJsonAsync($"/api/knowledge/{Id(own)}", Article("Procédure écrite par le chef", "Published"));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("Four eyes", await refused.Content.ReadAsStringAsync());
        Assert.Equal("Draft", (await Json(await chef.PostAsJsonAsync("/api/knowledge", Article("Direct", "Published")))).GetProperty("status").GetString());   // an article is created as a draft
        Assert.Equal("Published", (await Json(await api.Client("Admin", "admin.kb16").PutAsJsonAsync($"/api/knowledge/{Id(own)}",
            Article("Procédure écrite par le chef", "Published")))).GetProperty("status").GetString());

        // Written by someone else: published (version 1); edited then republished (version 2); both versions stay.
        var a = await Json(await writer.PostAsJsonAsync("/api/knowledge", Article("Version initiale")));
        var url = $"/api/knowledge/{Id(a)}";
        Assert.Equal(1, (await Json(await chef.PutAsJsonAsync(url, Article("Version initiale", "Published")))).GetProperty("version").GetInt32());
        Assert.Equal("Draft", (await Json(await writer.PutAsJsonAsync(url, Article("Version corrigée", "Published")))).GetProperty("status").GetString());
        Assert.Equal(2, (await Json(await chef.PutAsJsonAsync(url, Article("Version corrigée", "Published")))).GetProperty("version").GetInt32());
        var versions = (await Json(await writer.GetAsync($"{url}/versions"))).EnumerateArray().ToList();
        Assert.Equal(new[] { 2, 1 }, versions.Select(v => v.GetProperty("version").GetInt32()));
        Assert.Equal(("Version corrigée", "Version initiale"), (versions[0].GetProperty("content").GetString(), versions[1].GetProperty("content").GetString()));
        Assert.Contains("redacteur.kb16", versions[0].GetProperty("authors").GetString());
        // Edit of a published article by a manager: republication, version 3; without a content change, no version.
        Assert.Equal(3, (await Json(await chef.PutAsJsonAsync(url, Article("Version complétée", "Published")))).GetProperty("version").GetInt32());
        Assert.Equal(3, (await Json(await chef.PutAsJsonAsync(url, Article("Version complétée", "Published")))).GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task KB_03_KB_16_the_only_writer_a_manager_who_edits_their_published_article_sends_it_back_to_draft()
    {
        var auteur = api.Client("Manager", "auteur.kb03");
        var relecteur = api.Client("Manager", "relecteur.kb03");
        var a = await Json(await auteur.PostAsJsonAsync("/api/knowledge", Article("Brouillon court")));
        var url = $"/api/knowledge/{Id(a)}";
        Assert.Equal(1, (await Json(await relecteur.PutAsJsonAsync(url, Article("Brouillon court", "Published")))).GetProperty("version").GetInt32());

        // Only writer: their rewrite does not count as publication, the article goes back to draft.
        var rewritten = await Json(await auteur.PutAsJsonAsync(url, Article("Contenu entièrement réécrit", "Published")));
        Assert.Equal(("Draft", 1), (rewritten.GetProperty("status").GetString(), rewritten.GetProperty("version").GetInt32()));
        Assert.Single((await Json(await auteur.GetAsync($"{url}/versions"))).EnumerateArray());
        // Keywords alone: the published article stays published (KB-03), even for the only writer.
        var other = await Json(await auteur.PostAsJsonAsync("/api/knowledge", Article("Autre procédure")));
        await Json(await relecteur.PutAsJsonAsync($"/api/knowledge/{Id(other)}", Article("Autre procédure", "Published")));
        var tagged = new
        {
            title = "Réinitialiser un mot de passe", description = "", articleType = "Procedure", content = "Autre procédure",
            keywords = "mot de passe", status = "Published", ownerType = "User", ownerId = "responsable.kb13", ownerDisplayName = "responsable.kb13"
        };
        Assert.Equal("Published", (await Json(await auteur.PutAsJsonAsync($"/api/knowledge/{Id(other)}", tagged))).GetProperty("status").GetString());

        // Control: another manager republishes (version 2); their own edit counts as publication (version 3).
        Assert.Equal(2, (await Json(await relecteur.PutAsJsonAsync(url, Article("Contenu entièrement réécrit", "Published")))).GetProperty("version").GetInt32());
        var retouched = await Json(await relecteur.PutAsJsonAsync(url, Article("Contenu réécrit et relu", "Published")));
        Assert.Equal(("Published", 3), (retouched.GetProperty("status").GetString(), retouched.GetProperty("version").GetInt32()));
    }

    [Fact]
    public async Task KB_13_three_more_not_helpful_than_helpful_flag_the_article_to_its_owner()
    {
        var chef = api.Client("Manager", "chef.kb13");
        var a = await Json(await api.Client("User", "redacteur.kb13").PostAsJsonAsync("/api/knowledge", Article("Étapes à suivre")));
        var url = $"/api/knowledge/{Id(a)}";
        Assert.Equal(HttpStatusCode.BadRequest, (await chef.PostAsJsonAsync($"{url}/feedback", new { helpful = false })).StatusCode);   // draft
        await Json(await chef.PutAsJsonAsync(url, Article("Étapes à suivre", "Published")));

        async Task<JsonElement> Vote(string who, bool helpful) =>
            (await Json(await api.Client("User", who).PostAsJsonAsync($"{url}/feedback", new { helpful }))).GetProperty("view");
        await Vote("lecteur1.kb13", true);
        var changed = await Vote("lecteur1.kb13", false);   // one vote per reader, editable
        Assert.Equal((0, 1), (changed.GetProperty("helpfulCount").GetInt32(), changed.GetProperty("notHelpfulCount").GetInt32()));
        await Vote("lecteur2.kb13", false);
        Assert.False((await Vote("lecteur3.kb13", true)).GetProperty("flaggedUnhelpful").GetBoolean());
        await Vote("lecteur4.kb13", false);
        Assert.True((await Vote("lecteur5.kb13", false)).GetProperty("flaggedUnhelpful").GetBoolean());   // 4 to 1
        await Vote("lecteur6.kb13", false);
        Assert.False((await Json(await api.Client("User", "lecteur6.kb13").GetAsync($"{url}/feedback"))).GetProperty("myVote").GetBoolean());

        await using (var db = api.Database())
            Assert.Equal(1, await db.Notifications.CountAsync(n => n.TargetType == "article" && n.TargetId == Id(a)
                                                                   && n.RecipientId == "responsable.kb13" && n.Event == "Article rated not very useful by its readers"));
        var mine = await Json(await api.Client("User", "responsable.kb13").GetAsync("/api/console"));
        Assert.Contains(mine.GetProperty("myUnhelpfulArticles").EnumerateArray(), x => Id(x) == Id(a));
        var managers = await Json(await chef.GetAsync("/api/console"));
        Assert.Contains(managers.GetProperty("management").GetProperty("unhelpfulArticles").EnumerateArray(), x => Id(x) == Id(a));

        // A new version starts again without votes.
        await Json(await api.Client("User", "redacteur.kb13").PutAsJsonAsync(url, Article("Étapes revues", "Published")));
        var republished = await Json(await chef.PutAsJsonAsync(url, Article("Étapes revues", "Published")));
        Assert.Equal((0, false), (republished.GetProperty("notHelpfulCount").GetInt32(), republished.GetProperty("flaggedUnhelpful").GetBoolean()));
    }
}

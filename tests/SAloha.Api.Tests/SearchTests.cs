using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Search;

namespace SAloha.Api.Tests;

/// <summary>Hybrid search — RAG-xx rules of docs/reference/practices/search.md.</summary>
[Collection("api-seul")]
public class SearchTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    /// <summary>Indexing happens in the background: we wait for the search to see the target.</summary>
    private async Task<JsonElement> WaitFor(string query, string reference, string? types = null)
    {
        var client = api.Client("User", "tiana.ravelo");
        for (var i = 0; i < 50; i++)
        {
            var hits = await Json(await client.GetAsync($"/api/search?q={Uri.EscapeDataString(query)}" + (types is null ? "" : $"&types={types}")));
            var hit = hits.EnumerateArray().FirstOrDefault(h => h.GetProperty("reference").GetString() == reference);
            if (hit.ValueKind != JsonValueKind.Undefined) return hit;
            await Task.Delay(200);
        }
        throw new Xunit.Sdk.XunitException($"« {query} » ne trouve pas {reference}");
    }

    private async Task<bool> Finds(string query, string reference)
    {
        var hits = await Json(await api.Client().GetAsync($"/api/search?q={Uri.EscapeDataString(query)}"));
        return hits.EnumerateArray().Any(h => h.GetProperty("reference").GetString() == reference);
    }

    private async Task<string> PublishedArticle(string title, string content)
    {
        var manager = api.Client("Manager", "lova.rabe");
        // KB-16: another account writes, the manager publishes.
        var a = await Json(await api.Client("User", "redacteur.search").PostAsJsonAsync("/api/knowledge", new { title, description = "", articleType = "Solution", content, keywords = "" }));
        await Json(await manager.PutAsJsonAsync($"/api/knowledge/{a.GetProperty("id").GetInt32()}",
            new { title, description = "", status = "Published", articleType = "Solution", content, keywords = "" }));
        return a.GetProperty("reference").GetString()!;
    }

    [Fact]
    public void Splitting_into_overlapping_passages()
    {
        Assert.Empty(Chunker.Split("  "));
        Assert.Single(Chunker.Split("Un.\n\nDeux.\n\nTrois."));
        var longText = new string('a', 1500);
        var chunks = Chunker.Split(longText, 800, 100);
        Assert.Equal(2, chunks.Count);
        Assert.Equal(800, chunks[0].Length);
        // The second passage takes up the last 100 characters of the first one.
        Assert.Equal(1500 - 700, chunks[1].Length);
    }

    [Fact]
    public async Task Only_validated_content_is_indexed()
    {
        var reference = await PublishedArticle("Redémarrer le connecteur SAP-RFC9 bloqué",
            "Arrêter le service SAP-RFC9, vider la file, puis redémarrer.");
        await WaitFor("SAP-RFC9", reference);
        // The lexical search runs before the vector one: the first response that sees the article may
        // come while the index is being written and find it only through the second. A new
        // search reads the written index, as in the other tests of this file.
        var hit = await WaitFor("SAP-RFC9", reference);
        Assert.True(hit.GetProperty("lexical").GetBoolean());

        // A draft is not indexed (RAG-01).
        var manager = api.Client("Manager", "lova.rabe");
        var draft = await Json(await manager.PostAsJsonAsync("/api/knowledge", new { title = "Brouillon ZK47Q", description = "", articleType = "FAQ", content = "ZK47Q", keywords = "" }));
        await WaitFor("SAP-RFC9", reference);    // the queue has processed the following records
        Assert.False(await Finds("ZK47Q", draft.GetProperty("reference").GetString()!));

        // An incident enters the index only once resolved, with its resolution.
        var user = api.Client("User", "tiana.ravelo");
        object Incident(string status, string? resolution) => new
        {
            title = "Imprimante HP-M607 du 3e étage hors ligne", description = "Bourrage récurrent", status,
            impact = "Low", urgency = "Medium", category = "Workstation", affectedService = "Impression", isMajor = false, resolution,
            resolutionCode = resolution is null ? null : "Fix applied"
        };
        var inc = await Json(await user.PostAsJsonAsync("/api/incidents", Incident("New", null)));
        var incRef = inc.GetProperty("reference").GetString()!;
        await Task.Delay(1000);
        Assert.False(await Finds("HP-M607", incRef));
        await Json(await user.PutAsJsonAsync($"/api/incidents/{inc.GetProperty("id").GetInt32()}", Incident("Resolved", "Remplacement du rouleau d'entraînement.")));
        var resolved = await WaitFor("HP-M607", incRef);
        Assert.Contains("rouleau", (await Json(await user.GetAsync("/api/search?q=rouleau"))).ToString());
        Assert.Equal("Resolved", resolved.GetProperty("status").GetString());
    }

    [Fact]
    public async Task RAG_05_the_lexical_search_reads_English_stems()
    {
        // "english" configuration: "rebooted" has the stem of "reboot"; the "french" one kept "rebooted" whole.
        var reference = await PublishedArticle("Gateway QX93W rebooted", "The QX93W gateways were rebooted after the outage.");
        await WaitFor("QX93W", reference);
        var hit = await WaitFor("reboot", reference);
        Assert.True(hit.GetProperty("lexical").GetBoolean());
    }

    /// <summary>Waits for the search to NO LONGER see the target (removal processed in the background).</summary>
    private async Task WaitGone(string query, string reference)
    {
        for (var i = 0; i < 50; i++)
        {
            if (!await Finds(query, reference)) return;
            await Task.Delay(200);
        }
        throw new Xunit.Sdk.XunitException($"« {query} » trouve encore {reference}");
    }

    [Fact]
    public async Task A_record_that_leaves_an_indexed_status_leaves_the_index()
    {
        var manager = api.Client("Manager", "lova.rabe");
        // Article published then archived (RAG-01).
        var reference = await PublishedArticle("Procédure XJ-ARCHIVE", "Contenu XJ-ARCHIVE");
        await WaitFor("XJ-ARCHIVE", reference);
        var article = await Json(await manager.GetAsync("/api/knowledge?q=XJ-ARCHIVE"));
        var articleId = article[0].GetProperty("id").GetInt32();
        await Json(await manager.PutAsJsonAsync($"/api/knowledge/{articleId}",
            new { title = "Procédure XJ-ARCHIVE", description = "", status = "Archived", articleType = "Solution", content = "Contenu XJ-ARCHIVE", keywords = "" }));
        await WaitGone("XJ-ARCHIVE", reference);

        // Problem established then reopened.
        var p = await Json(await manager.PostAsJsonAsync("/api/problems", new
        {
            title = "Problème QW-ROUVERT", description = "d", impact = "Medium", urgency = "Medium", category = "Test", affectedService = "Test", source = "Proactive"
        }));
        var pid = p.GetProperty("id").GetInt32();
        var pref = p.GetProperty("reference").GetString()!;
        object Problem(string status) => new
        {
            title = "Problème QW-ROUVERT", description = "d", status, impact = "Medium", urgency = "Medium", category = "Test",
            affectedService = "Test", knownErrorWorkaround = "Relancer le service", rootCause = "Fuite mémoire du service", reopenReason = "Réouverture motivée (PRB-10)"
        };
        await Json(await manager.PutAsJsonAsync($"/api/problems/{pid}", Problem("Under analysis")));
        await Json(await manager.PutAsJsonAsync($"/api/problems/{pid}", Problem("Known error")));
        await WaitFor("QW-ROUVERT", pref);
        // Reopening allowed from Resolved (PRB-10): Known error → Resolved → Under analysis.
        // A known error is resolved through a completed corrective action (PRB-12).
        var raci = new[]
        {
            new { role = "R", assigneeType = "User", assigneeId = "lova.rabe", assigneeDisplayName = "Lova" },
            new { role = "A", assigneeType = "User", assigneeId = "lova.rabe", assigneeDisplayName = "Lova" }
        };
        var action = await Json(await manager.PostAsJsonAsync($"/api/problems/{pid}/actions",
            new { title = "Corriger la fuite", description = "", dueDate = (DateTime?)null, raci }));
        await Json(await manager.PutAsJsonAsync($"/api/actions/{action.GetProperty("id").GetInt32()}",
            new { title = "Corriger la fuite", description = "", status = "Done", dueDate = (DateTime?)null, raci }));
        await Json(await manager.PutAsJsonAsync($"/api/problems/{pid}", Problem("Resolved")));
        await Json(await manager.PutAsJsonAsync($"/api/problems/{pid}", Problem("Under analysis")));
        await WaitGone("QW-ROUVERT", pref);

        // Incident resolved then deleted (Admin).
        var user = api.Client("User", "tiana.ravelo");
        var inc = await Json(await user.PostAsJsonAsync("/api/incidents", new
        {
            title = "Incident ZD-SUPPRIME", description = "d", status = "New", impact = "Low", urgency = "Low",
            category = "Test", affectedService = "Test", isMajor = false, resolution = (string?)null
        }));
        var iid = inc.GetProperty("id").GetInt32();
        var iref = inc.GetProperty("reference").GetString()!;
        await Json(await user.PutAsJsonAsync($"/api/incidents/{iid}", new
        {
            title = "Incident ZD-SUPPRIME", description = "d", status = "Resolved", impact = "Low", urgency = "Low",
            category = "Test", affectedService = "Test", isMajor = false, resolution = "Fixed", resolutionCode = "Fix applied"
        }));
        await WaitFor("ZD-SUPPRIME", iref);
        Assert.Equal(HttpStatusCode.NoContent, (await api.Client().DeleteAsync($"/api/incidents/{iid}")).StatusCode);
        await WaitGone("ZD-SUPPRIME", iref);
    }

    [Fact]
    public async Task Vector_search_finds_rewordings()
    {
        var reference = await PublishedArticle("Lenteurs de la messagerie le lundi matin",
            "La purge hebdomadaire fragmente l'index de la base Exchange. Replanifier la purge la nuit.");
        await WaitFor("messagerie", reference);
        // "courriel lent" shares no root with the text: only the vector brings it closer (RAG-05).
        var hit = await WaitFor("courriel lent", reference);
        Assert.True(hit.GetProperty("semantic").GetBoolean());
        Assert.False(hit.GetProperty("lexical").GetBoolean());
    }

    [Fact]
    public async Task A_vector_written_to_the_database_by_another_process_is_seen_without_reloading()
    {
        // ADR-0022: the similarity is computed in PostgreSQL (pgvector). A vector written
        // by another process (another API instance, a restore, a future MCP server)
        // counts as soon as it is written, without reloading a copy in memory.
        var reference = await PublishedArticle("Badge refusé au portique ZB-NORD", "Réenrôler le badge au poste de garde ZB-NORD.");
        await WaitFor("ZB-NORD", reference);
        var vecteur = (await new FakeEmbeddingClient().EmbedAsync(["imprimante"], TimeSpan.FromSeconds(1)))![0];
        await using (var db = api.Database())
            await db.SearchPassages.Where(p => p.Reference == reference)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Embedding, vecteur));
        // "impression" shares no word with the article: only the vector written in the database brings it closer.
        var hit = await WaitFor("impression", reference);
        Assert.True(hit.GetProperty("semantic").GetBoolean());
        Assert.False(hit.GetProperty("lexical").GetBoolean());
    }

    [Fact]
    public async Task Without_an_embedding_service_search_stays_lexical()
    {
        var reference = await PublishedArticle("Certificat expiré sur le portail QX-PORTAIL", "Renouveler le certificat du portail QX-PORTAIL.");
        await WaitFor("QX-PORTAIL", reference);
        FakeEmbeddingClient.Available = false;
        try
        {
            // RAG-02: no error, the lexical search answers alone.
            var hit = await WaitFor("certificat QX-PORTAIL", reference);
            Assert.False(hit.GetProperty("semantic").GetBoolean());
        }
        finally { FakeEmbeddingClient.Available = true; }
    }

    [Fact]
    public async Task Similar_cases_of_an_incident()
    {
        var reference = await PublishedArticle("VPN: disconnections of mobile staff",
            "Update the VPN client; increase the idle timeout of the gateway.");
        await WaitFor("VPN", reference);
        // Shares with the incident only secondary words of its description (English edition: English content).
        var noise = await PublishedArticle("Toner of the lobby printer", "Put the toner in place; several minutes of warm-up.");
        await WaitFor("toner", noise);
        var user = api.Client("User", "tiana.ravelo");
        var inc = await Json(await user.PostAsJsonAsync("/api/incidents", new
        {
            title = "VPN drops while working from home", description = "Several staff lose the remote connection; it takes several minutes to put things back in place", status = "New",
            impact = "Medium", urgency = "Medium", category = "Network", affectedService = "VPN", isMajor = false, resolution = (string?)null
        }));
        var id = inc.GetProperty("id").GetInt32();
        var similar = await Json(await user.GetAsync($"/api/search/similar?type=incident&id={id}"));
        Assert.Contains(similar.EnumerateArray(), h => h.GetProperty("reference").GetString() == reference);
        Assert.DoesNotContain(similar.EnumerateArray(), h => h.GetProperty("type").GetString() == "incident" && h.GetProperty("id").GetInt32() == id);
        // Lexical on the title alone: "minutes", "put" are not enough.
        Assert.DoesNotContain(similar.EnumerateArray(), h => h.GetProperty("reference").GetString() == noise);
    }

    [Fact]
    public async Task State_and_rebuild_reserved_for_the_admin()
    {
        var user = api.Client("User", "tiana.ravelo");
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/search/status")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.PostAsync("/api/search/reindex", null)).StatusCode);
        var status = await Json(await api.Client().GetAsync("/api/search/status"));
        Assert.True(status.GetProperty("embeddings").GetProperty("reachable").GetBoolean());
        Assert.Equal(HttpStatusCode.Accepted, (await api.Client().PostAsync("/api/search/reindex", null)).StatusCode);
    }

    [Fact]
    public async Task Similarity_floor_calibrated_at_0_47()
    {
        // RAG-07, RAG-10: passage vector = 3 (imprimer) + 3 (messagerie) + 3 (lenteur) + 3 (vpn)
        // + 1 (bureau, hashed); query "impression" = the "imprimer" group alone. Similarity:
        // 3 / √37 ≈ 0.493, below the old floor (0.5), above the calibrated floor (0.47).
        // No common word ("impress" against "imprim"): only the meaning can find it.
        var reference = await PublishedArticle("Imprimer", "messagerie lenteur vpn bureau");
        await WaitFor("bureau", reference);
        var hit = await WaitFor("impression", reference);
        Assert.True(hit.GetProperty("semantic").GetBoolean());
        Assert.False(hit.GetProperty("lexical").GetBoolean());
    }

    /// <summary>
    /// The embedding fake puts a word on the same dimension from one run to another.
    /// Hashed by <c>string.GetHashCode()</c>, random per process, a word from another test
    /// sometimes fell on the dimension of the searched word and added a result (RAG-13 flaky).
    /// </summary>
    [Fact]
    public async Task The_embedding_fake_is_the_same_from_one_run_to_another()
    {
        var vecteur = (await new FakeEmbeddingClient().EmbedAsync(["kq77"], TimeSpan.FromSeconds(1)))![0];
        // FNV-1a 32 bits of "kq77", modulo the 1020 dimensions outside the synonyms, after the 4 of the synonyms.
        Assert.Equal(447, Array.FindIndex(vecteur, x => x != 0));
        Assert.Equal(1, vecteur.Count(x => x != 0));
    }
}

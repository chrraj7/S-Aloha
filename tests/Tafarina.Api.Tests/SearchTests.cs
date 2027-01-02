using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Tafarina.Api.Core.Platform;
using Tafarina.Api.Core.Search;
using Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace Tafarina.Api.Tests;

/// <summary>Recherche hybride — règles RAG-xx de docs/reference/processus/recherche.md.</summary>
[Collection("api-seul")]
public class SearchTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    /// <summary>L'indexation se fait en tâche de fond : on attend que la recherche voie la cible.</summary>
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
        // KB-16 : un autre compte rédige, le gestionnaire publie.
        var a = await Json(await api.Client("User", "redacteur.search").PostAsJsonAsync("/api/knowledge", new { title, description = "", articleType = "Solution", content, keywords = "" }));
        await Json(await manager.PutAsJsonAsync($"/api/knowledge/{a.GetProperty("id").GetInt32()}",
            new { title, description = "", status = "Publié", articleType = "Solution", content, keywords = "" }));
        return a.GetProperty("reference").GetString()!;
    }

    /// <summary>Service d'embeddings non configuré : le démarrage ne décide alors que sur les passages présents.</summary>
    private sealed class NoEmbeddings : IEmbeddingClient
    {
        public bool Enabled => false;
        public string Model => "";
        public Task<float[][]?> EmbedAsync(IReadOnlyList<string> texts, TimeSpan timeout, CancellationToken ct = default) => Task.FromResult<float[][]?>(null);
    }

    [Fact]
    public async Task RAG_03_le_demarrage_complete_un_index_partiel_des_enregistrements_sans_passage()
    {
        var kept = await PublishedArticle("Purger la file MQ-QX81 saturée", "Arrêter le canal MQ-QX81, vider la file, puis le relancer.");
        var lost = await PublishedArticle("Relancer le pont MQ-QX82", "Redémarrer le pont MQ-QX82 depuis la console d'administration.");
        await WaitFor("MQ-QX81", kept);
        await WaitFor("MQ-QX82", lost);
        int keptId, lostId;
        await using (var db = api.Database())
        {
            keptId = await db.KnowledgeArticles.Where(a => a.Reference == kept).Select(a => a.Id).SingleAsync();
            lostId = await db.KnowledgeArticles.Where(a => a.Reference == lost).Select(a => a.Id).SingleAsync();
            // Reconstruction interrompue (#824) : l'article publié n'a aucun passage, et l'index n'est pas vide.
            await db.SearchPassages.Where(p => p.SourceType == "article" && p.SourceId == lostId).ExecuteDeleteAsync();
        }
        Assert.False(await Finds("MQ-QX82", lost));

        var queue = new IndexQueue();
        await using (var db = api.Database())
            Assert.True(await IndexWorker.ScheduleAsync(db, new NoEmbeddings(), queue) >= 1);
        var queued = new List<(string Type, int Id)>();
        while (queue.Reader.TryRead(out var x)) queued.Add(x);
        Assert.Contains(("article", lostId), queued);
        // Un complément, pas une reconstruction : ni l'index entier, ni l'article déjà indexé.
        Assert.DoesNotContain((IndexQueue.All, 0), queued);
        Assert.DoesNotContain(("article", keptId), queued);
    }

    [Fact]
    public async Task ADM_20_la_sante_dit_les_enregistrements_indexes_sur_attendus()
    {
        var manager = api.Client("Manager", "lova.rabe");
        var reference = await PublishedArticle("Réarmer la sonde BK-QZ93", "Réarmer la sonde BK-QZ93 depuis la baie B.");
        await WaitFor("BK-QZ93", reference);
        var admin = api.Client("Admin", "admin.adm20.index");
        async Task<(string State, int Indexed, int Expected)> Index()
        {
            var health = await Json(await admin.GetAsync("/api/admin/health"));
            var c = health.GetProperty("components").EnumerateArray().Single(c => c.GetProperty("name").GetString() == "Index de recherche");
            var message = c.GetProperty("message").GetString()!;
            var m = System.Text.RegularExpressions.Regex.Match(message, @"^(\d+) enregistrements? indexés? sur (\d+) attendus?");
            Assert.True(m.Success, message);
            return (c.GetProperty("state").GetString()!, int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
        }
        var before = await Index();

        int id;
        await using (var db = api.Database())
        {
            id = await db.KnowledgeArticles.Where(a => a.Reference == reference).Select(a => a.Id).SingleAsync();
            // Indexation interrompue (#824) : l'article publié n'a plus aucun passage, et la recherche ne le dit pas.
            await db.SearchPassages.Where(p => p.SourceType == "article" && p.SourceId == id).ExecuteDeleteAsync();
        }
        var partial = await Index();
        Assert.Equal("Dégradé", partial.State);
        Assert.Equal(before.Expected, partial.Expected);
        Assert.Equal(before.Indexed - 1, partial.Indexed);

        // L'article modifié est réindexé : la Santé le compte de nouveau.
        await Json(await manager.PutAsJsonAsync($"/api/knowledge/{id}", new
        {
            title = "Réarmer la sonde BK-QZ93", description = "", status = "Publié", articleType = "Solution",
            content = "Réarmer la sonde BK-QZ93 depuis la baie C.", keywords = "", reviewDate = DateTime.UtcNow.Date.AddMonths(12)
        }));
        await WaitFor("BK-QZ93", reference);
        Assert.Equal(before.Indexed, (await Index()).Indexed);
    }

    [Fact]
    public void ADM_20_letat_de_lindex_nomme_ce_qui_manque()
    {
        Assert.Equal(("OK", "1 enregistrement indexé sur 1 attendu."), Tafarina.Api.Core.Administration.AdminController.SearchIndexState((1, 0)));
        Assert.Equal(("OK", "0 enregistrement indexé sur 0 attendu."), Tafarina.Api.Core.Administration.AdminController.SearchIndexState((0, 0)));
        var (state, message) = Tafarina.Api.Core.Administration.AdminController.SearchIndexState((62500, 47095));
        Assert.Equal("Dégradé", state);
        Assert.StartsWith("15405 enregistrements indexés sur 62500 attendus : 47095 introuvables par la recherche", message);
    }

    [Fact]
    public void Decoupage_en_passages_avec_recouvrement()
    {
        Assert.Empty(Chunker.Split("  "));
        Assert.Single(Chunker.Split("Un.\n\nDeux.\n\nTrois."));
        var longText = new string('a', 1500);
        var chunks = Chunker.Split(longText, 800, 100);
        Assert.Equal(2, chunks.Count);
        Assert.Equal(800, chunks[0].Length);
        // Le second passage reprend les 100 derniers caractères du premier.
        Assert.Equal(1500 - 700, chunks[1].Length);
    }

    [Fact]
    public async Task Seul_le_contenu_valide_est_indexe()
    {
        var reference = await PublishedArticle("Redémarrer le connecteur SAP-RFC9 bloqué",
            "Arrêter le service SAP-RFC9, vider la file, puis redémarrer.");
        await WaitFor("SAP-RFC9", reference);
        // Le lexical est cherché avant le vectoriel : la première réponse qui voit l'article peut
        // tomber pendant l'écriture de l'index et ne le trouver que par le second. Une nouvelle
        // recherche lit l'index écrit, comme dans les autres tests de ce fichier.
        var hit = await WaitFor("SAP-RFC9", reference);
        Assert.True(hit.GetProperty("lexical").GetBoolean());

        // Un brouillon n'est pas indexé (RAG-01).
        var manager = api.Client("Manager", "lova.rabe");
        var draft = await Json(await manager.PostAsJsonAsync("/api/knowledge", new { title = "Brouillon ZK47Q", description = "", articleType = "FAQ", content = "ZK47Q", keywords = "" }));
        await WaitFor("SAP-RFC9", reference);    // la file a traité les enregistrements suivants
        Assert.False(await Finds("ZK47Q", draft.GetProperty("reference").GetString()!));

        // Un incident n'entre dans l'index qu'une fois résolu, avec sa résolution.
        var user = api.Client("User", "tiana.ravelo");
        object Incident(string status, string? resolution) => new
        {
            title = "Imprimante HP-M607 du 3e étage hors ligne", description = "Bourrage récurrent", status,
            impact = "Faible", urgency = "Moyenne", category = "Poste de travail", affectedService = "Impression", isMajor = false, resolution,
            resolutionCode = resolution is null ? null : "Correctif appliqué"
        };
        var inc = await Json(await user.PostAsJsonAsync("/api/incidents", Incident("Nouveau", null)));
        var incRef = inc.GetProperty("reference").GetString()!;
        await Task.Delay(1000);
        Assert.False(await Finds("HP-M607", incRef));
        await Json(await user.PutAsJsonAsync($"/api/incidents/{inc.GetProperty("id").GetInt32()}", Incident("Résolu", "Remplacement du rouleau d'entraînement.")));
        var resolved = await WaitFor("HP-M607", incRef);
        Assert.Contains("rouleau", (await Json(await user.GetAsync("/api/search?q=rouleau"))).ToString());
        Assert.Equal("Résolu", resolved.GetProperty("status").GetString());
    }

    /// <summary>Attend que la recherche NE voie PLUS la cible (retrait traité en tâche de fond).</summary>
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
    public async Task Un_enregistrement_qui_quitte_un_statut_indexe_sort_de_l_index()
    {
        var manager = api.Client("Manager", "lova.rabe");
        // Article publié puis archivé (RAG-01).
        var reference = await PublishedArticle("Procédure XJ-ARCHIVE", "Contenu XJ-ARCHIVE");
        await WaitFor("XJ-ARCHIVE", reference);
        var article = await Json(await manager.GetAsync("/api/knowledge?q=XJ-ARCHIVE"));
        var articleId = article[0].GetProperty("id").GetInt32();
        await Json(await manager.PutAsJsonAsync($"/api/knowledge/{articleId}",
            new { title = "Procédure XJ-ARCHIVE", description = "", status = "Archivé", articleType = "Solution", content = "Contenu XJ-ARCHIVE", keywords = "" }));
        await WaitGone("XJ-ARCHIVE", reference);

        // Problème établi puis rouvert.
        var p = await Json(await manager.PostAsJsonAsync("/api/problems", new
        {
            title = "Problème QW-ROUVERT", description = "d", impact = "Moyen", urgency = "Moyenne", category = "Test", affectedService = "Test", source = "Proactif"
        }));
        var pid = p.GetProperty("id").GetInt32();
        var pref = p.GetProperty("reference").GetString()!;
        object Problem(string status) => new
        {
            title = "Problème QW-ROUVERT", description = "d", status, impact = "Moyen", urgency = "Moyenne", category = "Test",
            affectedService = "Test", knownErrorWorkaround = "Relancer le service", rootCause = "Fuite mémoire du service", reopenReason = "Réouverture motivée (PRB-10)"
        };
        await Json(await manager.PutAsJsonAsync($"/api/problems/{pid}", Problem("En analyse")));
        await Json(await manager.PutAsJsonAsync($"/api/problems/{pid}", Problem("Erreur connue")));
        await WaitFor("QW-ROUVERT", pref);
        // Réouverture permise depuis Résolu (PRB-10) : Erreur connue → Résolu → En analyse.
        // Une erreur connue se résout par une action corrective terminée (PRB-12).
        var raci = new[]
        {
            new { role = "R", assigneeType = "User", assigneeId = "lova.rabe", assigneeDisplayName = "Lova" },
            new { role = "A", assigneeType = "User", assigneeId = "lova.rabe", assigneeDisplayName = "Lova" }
        };
        var action = await Json(await manager.PostAsJsonAsync($"/api/problems/{pid}/actions",
            new { title = "Corriger la fuite", description = "", dueDate = (DateTime?)null, raci }));
        await Json(await manager.PutAsJsonAsync($"/api/actions/{action.GetProperty("id").GetInt32()}",
            new { title = "Corriger la fuite", description = "", status = "Terminée", dueDate = (DateTime?)null, raci }));
        await Json(await manager.PutAsJsonAsync($"/api/problems/{pid}", Problem("Résolu")));
        await Json(await manager.PutAsJsonAsync($"/api/problems/{pid}", Problem("En analyse")));
        await WaitGone("QW-ROUVERT", pref);

        // Incident résolu puis supprimé (Admin).
        var user = api.Client("User", "tiana.ravelo");
        var inc = await Json(await user.PostAsJsonAsync("/api/incidents", new
        {
            title = "Incident ZD-SUPPRIME", description = "d", status = "Nouveau", impact = "Faible", urgency = "Faible",
            category = "Test", affectedService = "Test", isMajor = false, resolution = (string?)null
        }));
        var iid = inc.GetProperty("id").GetInt32();
        var iref = inc.GetProperty("reference").GetString()!;
        await Json(await user.PutAsJsonAsync($"/api/incidents/{iid}", new
        {
            title = "Incident ZD-SUPPRIME", description = "d", status = "Résolu", impact = "Faible", urgency = "Faible",
            category = "Test", affectedService = "Test", isMajor = false, resolution = "Corrigé", resolutionCode = "Correctif appliqué"
        }));
        await WaitFor("ZD-SUPPRIME", iref);
        Assert.Equal(HttpStatusCode.NoContent, (await api.Client().DeleteAsync($"/api/incidents/{iid}")).StatusCode);
        await WaitGone("ZD-SUPPRIME", iref);
    }

    [Fact]
    public async Task La_recherche_vectorielle_trouve_les_reformulations()
    {
        var reference = await PublishedArticle("Lenteurs de la messagerie le lundi matin",
            "La purge hebdomadaire fragmente l'index de la base Exchange. Replanifier la purge la nuit.");
        await WaitFor("messagerie", reference);
        // « courriel lent » ne partage aucune racine avec le texte : seul le vecteur le rapproche (RAG-05).
        var hit = await WaitFor("courriel lent", reference);
        Assert.True(hit.GetProperty("semantic").GetBoolean());
        Assert.False(hit.GetProperty("lexical").GetBoolean());
    }

    [Fact]
    public async Task Un_vecteur_ecrit_en_base_par_un_autre_processus_est_vu_sans_rechargement()
    {
        // ADR-0022 : la similarité est calculée dans PostgreSQL (pgvector). Un vecteur écrit
        // par un autre processus (autre instance de l'API, restauration, futur serveur MCP)
        // compte dès son écriture, sans recharger de copie en mémoire.
        var reference = await PublishedArticle("Badge refusé au portique ZB-NORD", "Réenrôler le badge au poste de garde ZB-NORD.");
        await WaitFor("ZB-NORD", reference);
        var vecteur = (await new FakeEmbeddingClient().EmbedAsync(["imprimante"], TimeSpan.FromSeconds(1)))![0];
        await using (var db = api.Database())
            await db.SearchPassages.Where(p => p.Reference == reference)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Embedding, vecteur));
        // « impression » ne partage aucun mot avec l'article : seul le vecteur écrit en base le rapproche.
        var hit = await WaitFor("impression", reference);
        Assert.True(hit.GetProperty("semantic").GetBoolean());
        Assert.False(hit.GetProperty("lexical").GetBoolean());
    }

    [Fact]
    public async Task RAG_05_une_saisie_sans_accents_trouve_le_texte_accentue_par_les_mots()
    {
        // #937 : configuration « french_unaccent », des deux côtés de la comparaison.
        var reference = await PublishedArticle("Répéteur éphémère du hall QX-ÉTÉ hors d'état",
            "Le répéteur éphémère coupe l'accès réseau du hall QX-ÉTÉ.");
        await WaitFor("répéteur éphémère", reference);
        foreach (var query in new[] { "repeteur ephemere", "REPETEUR", "qx-ete" })
        {
            var hits = await Json(await api.Client().GetAsync($"/api/search?q={Uri.EscapeDataString(query)}"));
            var hit = hits.EnumerateArray().FirstOrDefault(h => h.GetProperty("reference").GetString() == reference);
            Assert.True(hit.ValueKind != JsonValueKind.Undefined && hit.GetProperty("lexical").GetBoolean(),
                $"« {query} » ne trouve pas {reference} par les mots");
        }
    }

    [Fact]
    public async Task SOC_11_le_filtre_q_des_registres_des_connaissances_et_des_CI_ignore_les_accents()
    {
        // #937, partie 2 : `unaccent` des deux côtés du filtre `q`, comme la recherche plein texte.
        var admin = api.Client("Admin", "admin.accents");
        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = "Accès réseau perdu au hall QX-Été", description = "d", impact = "Moyen", urgency = "Moyenne", category = "Test", affectedService = "Test",
        }));
        var article = await PublishedArticle("Rétablir le pont QX-ÉCLAIR", "Le pont QX-ÉCLAIR se relance depuis la console, après l'arrêt du répéteur.");
        var ci = await Json(await admin.PostAsJsonAsync("/api/configuration-items", new
        {
            title = "routeur-étage-qx937", ciType = "Serveur", environment = "Production", location = "Siège", status = "En service",
            ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
        }));
        async Task<bool> Finds(string path, string query, JsonElement record) =>
            (await Json(await admin.GetAsync($"{path}?q={Uri.EscapeDataString(query)}"))).EnumerateArray()
                .Any(r => r.GetProperty("id").GetInt32() == record.GetProperty("id").GetInt32());
        foreach (var query in new[] { "acces reseau", "QX-ETE", "accès réseau" })
            Assert.True(await Finds("/api/problems", query, problem), $"« {query} » ne trouve pas le problème");
        var byTitle = (await Json(await admin.GetAsync($"/api/knowledge?q={Uri.EscapeDataString("qx-eclair")}"))).EnumerateArray()
            .Select(r => r.GetProperty("reference").GetString()).ToList();
        Assert.Contains(article, byTitle);
        var inContent = (await Json(await admin.GetAsync($"/api/knowledge?q={Uri.EscapeDataString("repeteur")}"))).EnumerateArray()
            .Select(r => r.GetProperty("reference").GetString()).ToList();
        Assert.Contains(article, inContent);
        Assert.True(await Finds("/api/configuration-items", "routeur-etage-qx937", ci), "le CI n'est pas trouvé sans accents");
        // Témoin : un mot absent ne trouve toujours rien.
        Assert.False(await Finds("/api/problems", "acces reseau coupe", problem));
    }

    [Fact]
    public async Task Sans_service_d_embeddings_la_recherche_reste_lexicale()
    {
        var reference = await PublishedArticle("Certificat expiré sur le portail QX-PORTAIL", "Renouveler le certificat du portail QX-PORTAIL.");
        await WaitFor("QX-PORTAIL", reference);
        FakeEmbeddingClient.Available = false;
        try
        {
            // RAG-02 : pas d'erreur, le lexical répond seul.
            var hit = await WaitFor("certificat QX-PORTAIL", reference);
            Assert.False(hit.GetProperty("semantic").GetBoolean());
        }
        finally { FakeEmbeddingClient.Available = true; }
    }

    [Fact]
    public async Task Cas_similaires_a_un_incident()
    {
        var reference = await PublishedArticle("VPN : déconnexions des agents nomades",
            "Mettre à jour le client VPN ; augmenter le délai d'inactivité de la passerelle.");
        await WaitFor("VPN", reference);
        // Ne partage avec l'incident que des mots secondaires de sa description.
        var noise = await PublishedArticle("Toner de l'imprimante du hall", "Mettre en place le toner ; plusieurs minutes de chauffe.");
        await WaitFor("toner", noise);
        var user = api.Client("User", "tiana.ravelo");
        var inc = await Json(await user.PostAsJsonAsync("/api/incidents", new
        {
            title = "Coupures du VPN en télétravail", description = "Plusieurs agents perdent la connexion distante ; il faut plusieurs minutes pour se remettre en place", status = "Nouveau",
            impact = "Moyen", urgency = "Moyenne", category = "Réseau", affectedService = "VPN", isMajor = false, resolution = (string?)null
        }));
        var id = inc.GetProperty("id").GetInt32();
        var similar = await Json(await user.GetAsync($"/api/search/similar?type=incident&id={id}"));
        Assert.Contains(similar.EnumerateArray(), h => h.GetProperty("reference").GetString() == reference);
        Assert.DoesNotContain(similar.EnumerateArray(), h => h.GetProperty("type").GetString() == "incident" && h.GetProperty("id").GetInt32() == id);
        // Lexical sur le titre seul : « minutes », « mettre » ne suffisent pas.
        Assert.DoesNotContain(similar.EnumerateArray(), h => h.GetProperty("reference").GetString() == noise);
    }

    [Fact]
    public async Task Etat_et_reconstruction_reserves_a_l_admin()
    {
        var user = api.Client("User", "tiana.ravelo");
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/search/status")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.PostAsync("/api/search/reindex", null)).StatusCode);
        var status = await Json(await api.Client().GetAsync("/api/search/status"));
        Assert.True(status.GetProperty("embeddings").GetProperty("reachable").GetBoolean());
        Assert.Equal(HttpStatusCode.Accepted, (await api.Client().PostAsync("/api/search/reindex", null)).StatusCode);
    }

    /// <summary>Embeddings du simulacre, qui relèvent à chaque appel les passages d'un enregistrement surveillé.</summary>
    private sealed class WatchingEmbeddings(ApiFixture api, int watchedId, string watchedTitle) : IEmbeddingClient
    {
        private readonly FakeEmbeddingClient _inner = new();
        public List<int> Seen { get; } = [];
        public bool Enabled => _inner.Enabled;
        public string Model => _inner.Model;
        public async Task<float[][]?> EmbedAsync(IReadOnlyList<string> texts, TimeSpan timeout, CancellationToken ct = default)
        {
            // Pendant sa propre réindexation, l'enregistrement surveillé n'est pas relevé : ses passages y sont remplacés.
            if (!texts.Any(t => t.StartsWith(watchedTitle + "\n")))
            {
                await using var db = api.Database();
                Seen.Add(await db.SearchPassages.CountAsync(p => p.SourceType == "article" && p.SourceId == watchedId, ct));
            }
            return await _inner.EmbedAsync(texts, timeout, ct);
        }
    }

    [Fact]
    public async Task RAG_08_la_reconstruction_garde_l_index_lisible_et_retire_les_passages_orphelins()
    {
        // #824 point 3 : la reconstruction vidait l'index avant de le refaire ; pendant toute sa durée, la recherche
        // ne trouvait qu'une partie des enregistrements. Elle remplace maintenant chaque enregistrement en place.
        const string title = "Réarmer le relais RL-QX93";
        var watched = await PublishedArticle(title, "Couper puis réarmer le relais RL-QX93 depuis le tableau électrique.");
        var other = await PublishedArticle("Vérifier le relais RL-QX94", "Contrôler le voyant du relais RL-QX94.");
        await WaitFor("RL-QX93", watched);
        await WaitFor("RL-QX94", other);
        int watchedId;
        await using (var db = api.Database())
        {
            watchedId = await db.KnowledgeArticles.Where(a => a.Reference == watched).Select(a => a.Id).SingleAsync();
            // Passage d'un enregistrement disparu : la reconstruction doit le retirer, puisqu'elle ne vide plus l'index.
            db.SearchPassages.Add(new SearchPassage
            {
                SourceType = "article", SourceId = int.MaxValue, Reference = "KB-ORPHELIN", Title = "Orphelin RL-QX95",
                Status = "Publié", Ordinal = 0, Text = "Passage orphelin RL-QX95"
            });
            await db.SaveChangesAsync();
        }

        var embeddings = new WatchingEmbeddings(api, watchedId, title);
        await using (var db = api.Database())
        {
            var vault = new CredentialVault(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["Discovery:VaultKey"] = "cle-du-coffre-de-test-uniquement-0123456789" }).Build());
            await new SearchIndexer(db, embeddings, new ObjectStorage(db, vault), NullLogger<SearchIndexer>.Instance).ReindexAllAsync();
        }

        // Chaque autre enregistrement réindexé a vu l'article surveillé encore indexé : l'index n'a jamais été vidé.
        Assert.NotEmpty(embeddings.Seen);
        Assert.All(embeddings.Seen, count => Assert.True(count > 0, "l'article surveillé a disparu de l'index pendant la reconstruction"));
        await using (var db = api.Database())
            Assert.False(await db.SearchPassages.AnyAsync(p => p.SourceType == "article" && p.SourceId == int.MaxValue));
        Assert.True(await Finds("RL-QX93", watched));
    }

    [Fact]
    public async Task Plancher_de_similarite_calibre_a_0_47()
    {
        // RAG-07, RAG-10 : vecteur du passage = 3 (imprimer) + 3 (messagerie) + 3 (lenteur) + 3 (vpn)
        // + 1 (bureau, haché) ; requête « impression » = le seul groupe « imprimer ». Similarité :
        // 3 / √37 ≈ 0,493, sous l'ancien plancher (0,5), au-dessus du plancher calibré (0,47).
        // Aucun mot commun (« impress » contre « imprim ») : seul le sens peut le trouver.
        var reference = await PublishedArticle("Imprimer", "messagerie lenteur vpn bureau");
        await WaitFor("bureau", reference);
        var hit = await WaitFor("impression", reference);
        Assert.True(hit.GetProperty("semantic").GetBoolean());
        Assert.False(hit.GetProperty("lexical").GetBoolean());
    }

    /// <summary>
    /// Le simulacre d'embeddings place un mot à la même dimension d'une exécution à l'autre.
    /// Haché par <c>string.GetHashCode()</c>, aléatoire par processus, un mot d'un autre test
    /// tombait parfois sur la dimension du mot cherché et ajoutait un résultat (RAG-13 instable).
    /// </summary>
    [Fact]
    public async Task Le_simulacre_d_embeddings_est_le_meme_d_une_execution_a_l_autre()
    {
        var vecteur = (await new FakeEmbeddingClient().EmbedAsync(["kq77"], TimeSpan.FromSeconds(1)))![0];
        // FNV-1a 32 bits de « kq77 », modulo les 1020 dimensions hors synonymes, après les 4 des synonymes.
        Assert.Equal(447, Array.FindIndex(vecteur, x => x != 0));
        Assert.Equal(1, vecteur.Count(x => x != 0));
    }
}

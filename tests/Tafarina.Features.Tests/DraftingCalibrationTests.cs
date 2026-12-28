using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Tafarina.Features.AssistedDrafting;
using Tafarina.Features.Host;
using Tafarina.Features.LanguageModel;
using Xunit.Abstractions;

namespace Tafarina.Features.Tests;

/// <summary>
/// RED-12 : jeu d'essai de la rédaction assistée (<c>demo/donnees/redaction-assistee.json</c>). Toujours : le jeu compte 30
/// incidents résolus et 6 incidents majeurs, et chaque fait attendu figure dans les sources que le conteneur envoie (un fait
/// absent des sources ne pourrait qu'être inventé). Sur demande, la mesure : le vrai conteneur, une fausse API qui sert le jeu,
/// et un vrai modèle de langage, désigné par l'environnement :
/// <code>
/// RED_CALIBRATION_URL=http://localhost:11434/v1 RED_CALIBRATION_MODEL=qwen2.5:7b \
///   dotnet test tests/Tafarina.Features.Tests --filter DraftingCalibration --logger "console;verbosity=detailed"
/// </code>
/// <c>RED_CALIBRATION_TIMEOUT</c> (secondes par appel, 300), <c>RED_CALIBRATION_REPORT</c> (fichier Markdown du compte rendu,
/// avec 10 brouillons à noter à la relecture).
/// </summary>
public class DraftingCalibrationTests(ITestOutputHelper output)
{
    private static JsonElement Data()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "demo", "donnees", "redaction-assistee.json");
            if (File.Exists(path)) return JsonDocument.Parse(File.ReadAllText(path)).RootElement;
        }
        throw new FileNotFoundException("demo/donnees/redaction-assistee.json introuvable.");
    }

    private static string S(JsonElement e, string name) => e.GetProperty(name).GetString() ?? "";
    private static DateTime Utc(string s) => DateTime.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

    private static DraftIncident Incident(JsonElement i, bool major = false, int? parent = null) => new(i.GetProperty("id").GetInt32(), 7, S(i, "reference"),
        S(i, "titre"), i.TryGetProperty("description", out var d) ? d.GetString() : null, "Résolu", i.TryGetProperty("impact", out var imp) ? imp.GetString() : "Moyen",
        i.TryGetProperty("categorie", out var c) ? c.GetString() : null, S(i, "service"), major, i.TryGetProperty("resolution", out var r) ? r.GetString() : null,
        "Correctif appliqué", parent, null, null, null, null, null, null, new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));

    private static List<DraftComment> Comments(JsonElement i) => i.TryGetProperty("commentaires", out var list)
        ? list.EnumerateArray().Select((c, n) => new DraftComment(n + 1, S(c, "visibilite"), S(c, "texte"), null, null,
            new DateTime(2026, 11, 1, 9, n, 0, DateTimeKind.Utc))).ToList()
        : [];

    private static List<DraftHistoryEntry> History(JsonElement m) => m.GetProperty("chronologie").EnumerateArray().Select((h, n) => new DraftHistoryEntry(n + 1,
        S(h, "action"), h.GetProperty("champ").GetString(), h.GetProperty("avant").GetString(), h.GetProperty("apres").GetString(), "u", "U", Utc(S(h, "le")))).ToList();

    private static DraftingSources.Major Major(JsonElement m)
    {
        var id = m.GetProperty("id").GetInt32();
        var children = m.GetProperty("enfants").EnumerateArray().ToList();
        return new DraftingSources.Major(Incident(m, major: true), History(m), children.Select(c => Incident(c, parent: id)).ToList(),
            children.ToDictionary(c => c.GetProperty("id").GetInt32(), c => Utc(S(c, "rattache"))), Comments(m));
    }

    private static DraftProblem Problem(JsonElement m)
    {
        var p = m.GetProperty("probleme");
        return new DraftProblem(p.GetProperty("id").GetInt32(), 7, S(p, "reference"), S(p, "titre"), "", "À faire");
    }

    private static IEnumerable<string> Facts(JsonElement e) => e.GetProperty("faits").EnumerateArray().Select(f => f.GetString()!);

    /// <summary>
    /// Le texte où chercher les faits attendus. Le brouillon d'un article est un objet JSON, dont les accents et les
    /// apostrophes sont échappés (« \u00E9 ») : cherché tel quel, tout fait accentué comptait absent (mesure du
    /// 2026-12-11 : 23 % au lieu de la part réelle). Ses chaînes sont décodées ; la revue, en texte, reste telle quelle.
    /// </summary>
    internal static string Readable(string after)
    {
        if (!after.TrimStart().StartsWith('{')) return after;
        try
        {
            var parts = new List<string>();
            void Walk(JsonElement e)
            {
                if (e.ValueKind == JsonValueKind.String) parts.Add(e.GetString()!);
                else if (e.ValueKind == JsonValueKind.Object) foreach (var p in e.EnumerateObject()) Walk(p.Value);
                else if (e.ValueKind == JsonValueKind.Array) foreach (var i in e.EnumerateArray()) Walk(i);
            }
            Walk(JsonDocument.Parse(after).RootElement);
            return string.Join("\n\n", parts);
        }
        catch (JsonException) { return after; }
    }

    [Fact]
    public void RED_12_la_mesure_lit_un_brouillon_d_article_decode()
    {
        var after = JsonSerializer.Serialize(new { title = "Spouleur bloqué", content = "Redémarrer le service d'impression.", keywords = new[] { "file d'attente" } });
        Assert.DoesNotContain("Spouleur bloqué", after);   // échappé : « Spouleur bloqu\u00E9 »
        var text = Readable(after);
        Assert.Contains("Spouleur bloqué", text);
        Assert.Contains("service d'impression", text);
        Assert.Contains("file d'attente", text);
        Assert.Equal("### Chronologie, texte simple", Readable("### Chronologie, texte simple"));
    }

    [Fact]
    public void RED_12_le_jeu_compte_30_incidents_et_6_majeurs_dont_chaque_fait_attendu_figure_dans_les_sources()
    {
        var data = Data();
        var zone = DraftingSources.Zone(S(data, "fuseau"));
        var incidents = data.GetProperty("incidents").EnumerateArray().ToList();
        var majors = data.GetProperty("majeurs").EnumerateArray().ToList();
        Assert.Equal(30, incidents.Count);
        Assert.Equal(6, majors.Count);
        foreach (var i in incidents)
        {
            var text = DraftingSources.Article(Incident(i), Comments(i), new DraftingLimits(), new Pseudonymizer()).Text;
            Assert.All(Facts(i), f => Assert.Contains(f, text, StringComparison.OrdinalIgnoreCase));
        }
        foreach (var m in majors)
        {
            var text = DraftingSources.Review(Problem(m), [Major(m)], new DraftingLimits(), zone, new Pseudonymizer()).Text;
            // Le fait attendu se recopie tel quel : le contrôle des faits (RED-07) l'admet.
            Assert.All(Facts(m), f => Assert.Null(Tafarina.Features.AssistedDrafting.Facts.Missing(f, text)));
        }
    }

    [Fact]
    public async Task RED_12_mesure_de_chaque_tache_sur_un_modele_reel()
    {
        var url = Environment.GetEnvironmentVariable("RED_CALIBRATION_URL");
        if (string.IsNullOrWhiteSpace(url))
        {
            output.WriteLine("RED_CALIBRATION_URL absente : mesure non faite (voir la documentation de la classe).");
            return;
        }
        var api = new FakeDraftingApi();
        await api.InitializeAsync();
        try
        {
            await MeasureAsync(api, Data(), url);
        }
        finally
        {
            await api.DisposeAsync();
        }
    }

    private static object Read(DraftIncident i, IEnumerable<int>? children = null, IEnumerable<object>? links = null) =>
        new { incident = i, childIds = children ?? [], links = links ?? [] };

    private async Task MeasureAsync(FakeDraftingApi api, JsonElement data, string url)
    {
        api.ModelUrl = url.TrimEnd('/');
        api.ModelName = Environment.GetEnvironmentVariable("RED_CALIBRATION_MODEL") ?? "qwen2.5:7b";
        api.ModelTimeoutSeconds = int.TryParse(Environment.GetEnvironmentVariable("RED_CALIBRATION_TIMEOUT"), out var t) ? t : 300;
        var expected = new Dictionary<int, (string Task, List<string> Facts)>();
        var id = 0;
        void Ask(string task, string type, int target, List<string> facts)
        {
            expected[++id] = (task, facts);
            api.Requests[id] = new()
            {
                ["id"] = id, ["task"] = task, ["targetType"] = type, ["targetId"] = target, ["perimeterId"] = 7, ["perimeterName"] = "Siège",
                ["status"] = "Demandée", ["requestedAt"] = DateTime.UtcNow, ["timeZone"] = S(data, "fuseau"),
                ["limits"] = new { comments = 20, commentChars = 1000, commentsChars = 8000 },
            };
            api.Events.Enqueue(new { id = (long)id, type = "drafting.requested", entityType = "drafting-request", entityId = id, perimeterId = 7, at = DateTime.UtcNow });
        }
        foreach (var i in data.GetProperty("incidents").EnumerateArray())
        {
            var incident = Incident(i);
            api.Records[$"incident/{incident.Id}"] = Read(incident);
            api.Comments[$"incident/{incident.Id}"] = Comments(i);
            Ask(DraftingTasks.Article, "incident", incident.Id, [.. Facts(i)]);
        }
        foreach (var m in data.GetProperty("majeurs").EnumerateArray())
        {
            var major = Major(m);
            var problem = Problem(m);
            api.Records[$"problem/{problem.Id}"] = new
            {
                problem, links = new[] { new { type = "incident", id = major.Incident.Id, reference = major.Incident.Reference, title = major.Incident.Title, status = "Résolu" } },
            };
            api.Records[$"incident/{major.Incident.Id}"] = Read(major.Incident, major.Children.Select(c => c.Id));
            api.Histories[$"incident/{major.Incident.Id}"] = major.History;
            api.Comments[$"incident/{major.Incident.Id}"] = major.Comments;
            foreach (var c in major.Children)
            {
                api.Records[$"incident/{c.Id}"] = Read(c);
                api.Histories[$"incident/{c.Id}"] = new[] { new DraftHistoryEntry(1, "Modification", DraftingSources.ParentField, null, major.Incident.Reference,
                    "u", "U", major.AttachedAt[c.Id]) };
            }
            Ask(DraftingTasks.Review, "problem", problem.Id, [.. Facts(m)]);
        }

        var clock = Stopwatch.StartNew();
        using var container = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Features:Token", FakeInternalApi.Token);
            b.UseSetting("Api:Url", api.Url);
            b.UseSetting("Events:PollMilliseconds", "200");
        });
        container.CreateClient();
        JsonElement? Final(int request) => api.Reports.Where(r => r.Id == request).Select(r => (JsonElement?)r.Report)
            .LastOrDefault(r => r!.Value.GetProperty("status").GetString() is "Terminée" or "En échec");
        while (clock.Elapsed < TimeSpan.FromHours(3) && expected.Keys.Any(k => Final(k) is null)) await Task.Delay(1000);
        clock.Stop();

        var report = new StringBuilder();
        report.AppendLine($"# Calibrage de la rédaction assistée — {api.ModelName}, {DateTime.UtcNow:yyyy-MM-dd}").AppendLine();
        report.AppendLine($"Durée totale : {clock.Elapsed:hh\\:mm\\:ss} ; délai par appel : {api.ModelTimeoutSeconds} s.").AppendLine();
        report.AppendLine("| Tâche | Demandes | Conformes, sans fait absent (RED-07) | Au moins 80 % des faits attendus | Écartées (forme, faits) |");
        report.AppendLine("|---|---|---|---|---|");
        var samples = new List<string>();
        foreach (var task in new[] { DraftingTasks.Article, DraftingTasks.Review })
        {
            var mine = expected.Where(e => e.Value.Task == task).ToList();
            int done = 0, covered = 0, schema = 0, facts = 0;
            foreach (var (request, (_, wanted)) in mine)
            {
                if (Final(request) is { } last)
                {
                    schema += last.TryGetProperty("discardedSchema", out var s) && s.ValueKind == JsonValueKind.Number ? s.GetInt32() : 0;
                    facts += last.TryGetProperty("discardedFacts", out var f) && f.ValueKind == JsonValueKind.Number ? f.GetInt32() : 0;
                }
                var proposal = api.Proposals.FirstOrDefault(p => p.GetProperty("requestId").GetInt32() == request);
                if (proposal.ValueKind != JsonValueKind.Object) continue;
                done++;
                var text = Readable(proposal.GetProperty("after").GetString()!);
                if (wanted.Count(w => text.Contains(w, StringComparison.OrdinalIgnoreCase)) >= Math.Ceiling(0.8 * wanted.Count)) covered++;
                if (samples.Count(x => x.StartsWith($"### {task}", StringComparison.Ordinal)) < 5)
                    samples.Add($"### {task} — demande {request}\n\n{text}\n\n_Note de relecture (sur 5) : …_\n");
            }
            report.AppendLine($"| {task} | {mine.Count} | {done} ({done * 100 / Math.Max(1, mine.Count)} %) | {covered} ({covered * 100 / Math.Max(1, mine.Count)} %) | {schema}, {facts} |");
        }
        report.AppendLine().AppendLine("Une tâche sous 70 % est coupée par défaut (RED-12, CMA-11).").AppendLine().AppendLine("## Brouillons à relire").AppendLine();
        foreach (var s in samples) report.AppendLine(s);
        output.WriteLine(report.ToString());
        if (Environment.GetEnvironmentVariable("RED_CALIBRATION_REPORT") is { Length: > 0 } path) await File.WriteAllTextAsync(path, report.ToString());
        Assert.True(expected.Keys.All(k => Final(k) is not null), "Des demandes sont restées sans compte rendu.");
    }
}

using System.Diagnostics;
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
/// SCM-51, RED-12 : jeu d'essai des trois brouillons de la continuité des services
/// (<c>demo/donnees/redaction-continuite.json</c>). Toujours : le jeu compte 8 cas par tâche, et chaque fait attendu figure
/// dans les sources, sous une forme que le contrôle des faits admet. Sur demande, la mesure : le vrai conteneur, une fausse
/// API qui sert le jeu, et un vrai modèle de langage, désigné par l'environnement :
/// <code>
/// RED_CALIBRATION_URL=http://localhost:11434/v1 RED_CALIBRATION_MODEL=qwen2.5:7b \
///   dotnet test tests/Tafarina.Features.Tests --filter ContinuityCalibration --logger "console;verbosity=detailed"
/// </code>
/// <c>RED_CALIBRATION_TIMEOUT</c> (secondes par appel, 300), <c>RED_CALIBRATION_REPORT</c> (fichier Markdown du compte rendu,
/// avec des brouillons à noter à la relecture).
/// </summary>
public class ContinuityCalibrationTests(ITestOutputHelper output)
{
    private static readonly (string Task, string Set)[] Sets =
    [
        (DraftingTasks.ExerciseScenario, "scenarios"), (DraftingTasks.SituationReport, "situations"), (DraftingTasks.ExerciseFeedback, "retours"),
    ];

    private static JsonElement Data()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "demo", "donnees", "redaction-continuite.json");
            if (File.Exists(path)) return JsonDocument.Parse(File.ReadAllText(path)).RootElement;
        }
        throw new FileNotFoundException("demo/donnees/redaction-continuite.json introuvable.");
    }

    private static List<string> Strings(JsonElement e, string name) => e.GetProperty(name).EnumerateArray().Select(x => x.GetString()!).ToList();

    private static ExerciseDraftData Sources(JsonElement e, string zone) => new(e.GetProperty("sources").GetString(), Strings(e, "personnes"), Strings(e, "composants"),
        e.GetProperty("fiches").EnumerateArray().Select(f => new DraftCitable(f.GetProperty("reference").GetString()!, f.GetProperty("type").GetString()!,
            f.GetProperty("id").GetInt32())).ToList(), zone);

    [Fact]
    public void SCM_51_le_jeu_compte_8_cas_par_tache_dont_chaque_fait_attendu_figure_dans_les_sources()
    {
        var data = Data();
        var zone = data.GetProperty("fuseau").GetString()!;
        foreach (var (task, set) in Sets)
        {
            var cases = data.GetProperty(set).EnumerateArray().ToList();
            Assert.Equal(8, cases.Count);
            foreach (var c in cases)
            {
                var pseudo = new Pseudonymizer();
                var sources = DraftingSources.Exercise(Sources(c, zone), pseudo);
                Assert.NotEmpty(Strings(c, "faits"));
                // Le fait attendu se recopie tel quel : il est dans les sources, et le contrôle des faits (RED-07) l'admet.
                Assert.All(Strings(c, "faits"), f =>
                {
                    Assert.Contains(f, sources.Text);
                    Assert.Null(Facts.Missing(f, sources.Text));
                });
                // Chaque fiche citable est nommée par les sources ; ce qui part au modèle ne nomme ni personne ni composant.
                Assert.All(sources.Records.Keys, r => Assert.Contains(r, sources.Text));
                var sent = pseudo.Apply(sources.Text);
                Assert.All(Strings(c, "composants").Concat(Strings(c, "personnes")).Where(sources.Text.Contains), v => Assert.DoesNotContain(v, sent));
                Assert.Equal(task, DraftingTasks.Task(task, sources).Name);
            }
        }
    }

    [Fact]
    public async Task SCM_51_mesure_de_chaque_tache_sur_un_modele_reel()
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

    private async Task MeasureAsync(FakeDraftingApi api, JsonElement data, string url)
    {
        api.ModelUrl = url.TrimEnd('/');
        api.ModelName = Environment.GetEnvironmentVariable("RED_CALIBRATION_MODEL") ?? "qwen2.5:7b";
        api.ModelTimeoutSeconds = int.TryParse(Environment.GetEnvironmentVariable("RED_CALIBRATION_TIMEOUT"), out var t) ? t : 300;
        var zone = data.GetProperty("fuseau").GetString()!;
        var expected = new Dictionary<int, (string Task, List<string> Facts)>();
        var id = 0;
        foreach (var (task, set) in Sets)
            foreach (var c in data.GetProperty(set).EnumerateArray())
            {
                expected[++id] = (task, Strings(c, "faits"));
                api.Exercises[id] = Sources(c, zone);
                api.Requests[id] = new()
                {
                    ["id"] = id, ["task"] = task, ["targetType"] = "exercise", ["targetId"] = c.GetProperty("id").GetInt32(), ["perimeterId"] = 7,
                    ["perimeterName"] = "Siège", ["status"] = "Demandée", ["requestedAt"] = DateTime.UtcNow, ["timeZone"] = zone,
                    ["limits"] = new { comments = 20, commentChars = 1000, commentsChars = 8000 },
                };
                api.Events.Enqueue(new { id = (long)id, type = "drafting.requested", entityType = "drafting-request", entityId = id, perimeterId = 7, at = DateTime.UtcNow });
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
        report.AppendLine($"# Calibrage des brouillons de la continuité — {api.ModelName}, {DateTime.UtcNow:yyyy-MM-dd}").AppendLine();
        report.AppendLine($"Durée totale : {clock.Elapsed:hh\\:mm\\:ss} ; délai par appel : {api.ModelTimeoutSeconds} s.").AppendLine();
        report.AppendLine("| Tâche | Demandes | Conformes, sans fait absent (RED-07) | Au moins 80 % des faits attendus | Écartées (forme, faits) |");
        report.AppendLine("|---|---|---|---|---|");
        var samples = new List<string>();
        foreach (var (task, _) in Sets)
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
                var text = DraftingCalibrationTests.Readable(proposal.GetProperty("after").GetString()!);
                if (wanted.Count(w => text.Contains(w, StringComparison.OrdinalIgnoreCase)) >= Math.Ceiling(0.8 * wanted.Count)) covered++;
                if (samples.Count(x => x.StartsWith($"### {task}", StringComparison.Ordinal)) < 4)
                    samples.Add($"### {task} — demande {request}\n\n{text}\n\n_Note de relecture (sur 5) : …_\n");
            }
            report.AppendLine($"| {task} | {mine.Count} | {done} ({done * 100 / Math.Max(1, mine.Count)} %) | {covered} ({covered * 100 / Math.Max(1, mine.Count)} %) | {schema}, {facts} |");
        }
        report.AppendLine().AppendLine("Une tâche sous 70 % reste coupée par défaut (RED-12, SCM-51).").AppendLine().AppendLine("## Brouillons à relire").AppendLine();
        foreach (var s in samples) report.AppendLine(s);
        output.WriteLine(report.ToString());
        if (Environment.GetEnvironmentVariable("RED_CALIBRATION_REPORT") is { Length: > 0 } path) await File.WriteAllTextAsync(path, report.ToString());
        Assert.True(expected.Keys.All(k => Final(k) is not null), "Des demandes sont restées sans compte rendu.");
    }
}

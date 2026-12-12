using System.Text.Json;
using System.Text.RegularExpressions;
using SAloha.Features.Host;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.AssistedDrafting;

/// <summary>Un brouillon prêt à déposer : la valeur de la proposition, ses avertissements (motifs) et les fiches citées.</summary>
public sealed record Draft(string Value, string Reasons, IReadOnlyList<CitedRef> Cited);

/// <summary>
/// RED-01, RED-06 à RED-08 : les deux tâches de la rédaction assistée, en fonctions pures. Chacune a ses consignes
/// versionnées (OPT-27), son schéma de sortie (OPT-25), un contrôle de forme et le contrôle des faits (RED-07), et sa
/// lecture : un article devient le JSON attendu par l'API ; une revue, le texte de la description en quatre parties.
/// </summary>
public static partial class DraftingTasks
{
    public const string Article = "article", Review = "review";
    public const string PromptVersion = "2";   // 2 : consignes et schéma en anglais (édition anglaise)
    public static readonly string[] ArticleTypes = ["Solution", "Procedure", "Known error", "FAQ"];
    /// <summary>RED-01 : les quatre parties de la revue, intertitres imposés.</summary>
    public static readonly string[] ReviewParts = ["### Symptoms and impact", "### Timeline", "### Recovery", "### Leads for the analysis"];

    private static Dictionary<string, object> Text(int max) => new() { ["type"] = "string", ["maxLength"] = max };
    private static Dictionary<string, object> List(int items, int max) => new() { ["type"] = "array", ["maxItems"] = items, ["items"] = Text(max) };
    private static JsonElement Schema(Dictionary<string, object> properties) => JsonSerializer.SerializeToElement(new Dictionary<string, object>
    {
        ["type"] = "object", ["required"] = properties.Keys.ToArray(), ["additionalProperties"] = false, ["properties"] = properties,
    });

    /// <summary>RED-06 : type (KB-01), titre (200), résumé (500), contenu (8 000), mots-clés (10), références citées.</summary>
    public static readonly JsonElement ArticleSchema = Schema(new()
    {
        ["type"] = new Dictionary<string, object> { ["type"] = "string", ["enum"] = ArticleTypes }, ["title"] = Text(200), ["summary"] = Text(500),
        ["content"] = Text(8000), ["keywords"] = List(10, 40), ["references"] = List(20, 30),
    });

    /// <summary>RED-06 : le texte de la revue (8 000) et les références citées.</summary>
    public static readonly JsonElement ReviewSchema = Schema(new() { ["review"] = Text(8000), ["references"] = List(20, 30) });

    private const string Common =
        "You write in English, with British spelling, for an IT service desk. Write only what the data says: no cause, no figure, "
        + "no date and no reference that is not in it. Write every date and every time exactly in the DD/MM/YYYY HH:mm format, as they "
        + "appear in the data; never write \"around 9 am\" or \"on 7 December\". Do not copy any reference (INC-…, PRB-…, CHG-…) that "
        + "is not in the data, and list in \"references\" the ones you cite.";

    public const string ArticleInstructions =
        "Task: from a resolved incident, prepare the draft of a knowledge article that other technicians can reuse. "
        + "Choose the type (Solution, Procedure, Known error, FAQ). A short title that describes the symptom; a summary of one or two "
        + "sentences; content in Markdown: symptoms, cause if the data gives it, resolution in numbered steps. Name nobody and quote "
        + "no account or email: write \"the user\" or \"the technician\". Keywords: 10 at most. " + Common;

    public static readonly string ReviewInstructions =
        "Task: from the major incidents linked to a problem, prepare the major incident review that will serve as the problem's "
        + "description. Text in Markdown, in four parts, with exactly these headings: " + string.Join(", ", ReviewParts)
        + ". The timeline takes the dates and times of the data, in order; the leads for the analysis are questions to investigate, "
        + "not conclusions. " + Common;

    /// <summary>La tâche à envoyer : priorité sur les analyses de fond (RED-04), forme et faits contrôlés (RED-06, RED-07).</summary>
    public static LanguageModelTask Task(string task, DraftSources sources) => task == Article
        ? new(AssistedDrafting.FeatureKey, Article, PromptVersion, ArticleInstructions, sources.Text, ArticleSchema, ArticleForm, Priority: true,
            Facts: o => Facts.Missing(ArticleText(o), sources.Text) ?? References(o, sources))
        : new(AssistedDrafting.FeatureKey, Review, PromptVersion, ReviewInstructions, sources.Text, ReviewSchema, ReviewForm, Priority: true,
            Facts: o => Facts.Missing(o.GetProperty("review").GetString()!, sources.Text) ?? References(o, sources));

    private static IEnumerable<string> Strings(JsonElement o, string name) => o.GetProperty(name).EnumerateArray().Select(x => x.GetString() ?? "");

    /// <summary>Le texte d'un article dont les faits se contrôlent : titre, résumé, contenu, mots-clés.</summary>
    public static string ArticleText(JsonElement o) => string.Join("\n",
        new[] { o.GetProperty("title").GetString(), o.GetProperty("summary").GetString(), o.GetProperty("content").GetString() }.Concat(Strings(o, "keywords")));

    /// <summary>RED-07 : les références listées doivent aussi être des fiches des sources.</summary>
    private static string? References(JsonElement o, DraftSources sources) =>
        Strings(o, "references").Select(r => r.Trim()).FirstOrDefault(r => r.Length > 0 && !sources.Records.ContainsKey(r)) is { } unknown
            ? $"Fact missing from the sources (reference): “{unknown}”." : null;

    /// <summary>RED-06 : titre et contenu non vides, mots-clés de 300 caractères au plus en tout (colonne de l'article).</summary>
    private static string? ArticleForm(JsonElement o)
    {
        if (string.IsNullOrWhiteSpace(o.GetProperty("title").GetString())) return "Empty title.";
        if (string.IsNullOrWhiteSpace(o.GetProperty("content").GetString())) return "Empty content.";
        return string.Join(", ", Strings(o, "keywords")).Length > 300 ? "Keywords: 300 characters at most in all." : null;
    }

    /// <summary>RED-01 : les quatre parties, dans l'ordre.</summary>
    private static string? ReviewForm(JsonElement o)
    {
        var text = o.GetProperty("review").GetString() ?? "";
        var at = ReviewParts.Select(p => text.IndexOf(p, StringComparison.Ordinal)).ToList();
        if (at.Any(i => i < 0)) return $"Missing part: {ReviewParts[at.FindIndex(i => i < 0)]}.";
        return at.Zip(at.Skip(1)).Any(p => p.First > p.Second) ? "Parts out of order." : null;
    }

    /// <summary>RED-08 : mots neutres à la place des comptes et des courriels d'un brouillon d'article.</summary>
    public static string Neutral(string text) =>
        HeldTokens().Replace(text, m => m.Groups["kind"].Value == Pseudonymizer.Account ? "the user" : "their email address");

    [GeneratedRegex(@"\b(?<kind>ACCOUNT|EMAIL)_\d+\b")] private static partial Regex HeldTokens();

    private static readonly (string Kind, string One, string Many)[] Visible =
    [
        (Pseudonymizer.Host, "host name", "host names"), (Pseudonymizer.Ip, "IP address", "IP addresses"),
        (Pseudonymizer.Mac, "MAC address", "MAC addresses"), (Pseudonymizer.Serial, "serial number", "serial numbers"),
    ];

    /// <summary>
    /// RED-08 : les avertissements d'un brouillon d'article, lu par toute l'organisation une fois publié : les noms d'hôte,
    /// adresses et numéros de série rétablis qu'il cite, et les notes de travail sur lesquelles il s'appuie.
    /// </summary>
    public static string Warnings(string text, Pseudonymizer pseudo, DraftSources sources, string? perimeter)
    {
        var cited = Visible.Select(v => (v, Count: pseudo.Tokens.Count(t => Pseudonymizer.KindOf(t.Key) == v.Kind
                && text.Contains(t.Value, StringComparison.OrdinalIgnoreCase))))
            .Where(c => c.Count > 0).Select(c => $"{c.Count} {(c.Count == 1 ? c.v.One : c.v.Many)}").ToList();
        var warnings = new List<string>();
        if (cited.Count > 0)
            warnings.Add($"This draft quotes {string.Join(" and ", cited)}{(string.IsNullOrWhiteSpace(perimeter) ? "" : $" of the {perimeter} perimeter")}; "
                + "once published, the article will be read by the whole organisation.");
        if (sources.WorkNotes) warnings.Add("This draft relies on work notes; once published, the article will be read by the whole organisation.");
        return string.Join("\n", warnings);
    }

    /// <summary>Les fiches des sources que le brouillon cite, dans ses références ou dans son texte (OPT-14 : 20 au plus).</summary>
    private static List<CitedRef> Cited(JsonElement o, string text, DraftSources sources)
    {
        var listed = Strings(o, "references").Select(r => r.Trim()).ToHashSet();
        return sources.Records.Where(r => r.Key.Length > 0 && (listed.Contains(r.Key) || text.Contains(r.Key, StringComparison.Ordinal)))
            .Select(r => r.Value).Distinct().Take(20).ToList();
    }

    /// <summary>
    /// La sortie validée et rétablie devient le brouillon déposé. Article : comptes et courriels remplacés par des mots neutres,
    /// JSON <c>type, title, summary, content, keywords</c> attendu par l'API ; revue : le texte.
    /// </summary>
    public static Draft Read(string task, JsonElement o, Pseudonymizer pseudo, DraftSources sources, string? perimeter)
    {
        if (task == Review)
        {
            var review = o.GetProperty("review").GetString()!.Trim();
            return new Draft(review, "", Cited(o, review, sources));
        }
        var article = new
        {
            type = o.GetProperty("type").GetString(), title = Neutral(o.GetProperty("title").GetString()!.Trim()),
            summary = Neutral(o.GetProperty("summary").GetString()!.Trim()), content = Neutral(o.GetProperty("content").GetString()!.Trim()),
            keywords = Strings(o, "keywords").Select(k => Neutral(k.Trim())).Where(k => k.Length > 0).Distinct().ToArray(),
        };
        var text = string.Join("\n", article.title, article.summary, article.content, string.Join(", ", article.keywords));
        return new Draft(JsonSerializer.Serialize(article, JsonSerializerOptions.Web), Warnings(text, pseudo, sources, perimeter), Cited(o, text, sources));
    }
}

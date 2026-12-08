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
    public const string PromptVersion = "1";
    public static readonly string[] ArticleTypes = ["Solution", "Procédure", "Erreur connue", "FAQ"];
    /// <summary>RED-01 : les quatre parties de la revue, intertitres imposés.</summary>
    public static readonly string[] ReviewParts = ["### Symptômes et impact", "### Chronologie", "### Rétablissement", "### Pistes pour l'analyse"];

    private static Dictionary<string, object> Text(int max) => new() { ["type"] = "string", ["maxLength"] = max };
    private static Dictionary<string, object> List(int items, int max) => new() { ["type"] = "array", ["maxItems"] = items, ["items"] = Text(max) };
    private static JsonElement Schema(Dictionary<string, object> properties) => JsonSerializer.SerializeToElement(new Dictionary<string, object>
    {
        ["type"] = "object", ["required"] = properties.Keys.ToArray(), ["additionalProperties"] = false, ["properties"] = properties,
    });

    /// <summary>RED-06 : type (KB-01), titre (200), résumé (500), contenu (8 000), mots-clés (10), références citées.</summary>
    public static readonly JsonElement ArticleSchema = Schema(new()
    {
        ["type"] = new Dictionary<string, object> { ["type"] = "string", ["enum"] = ArticleTypes }, ["titre"] = Text(200), ["resume"] = Text(500),
        ["contenu"] = Text(8000), ["mots_cles"] = List(10, 40), ["references"] = List(20, 30),
    });

    /// <summary>RED-06 : le texte de la revue (8 000) et les références citées.</summary>
    public static readonly JsonElement ReviewSchema = Schema(new() { ["revue"] = Text(8000), ["references"] = List(20, 30) });

    private const string Common =
        "Tu rédiges en français, pour un centre de services informatiques. N'écris que ce que les données disent : aucune cause, aucun "
        + "chiffre, aucune date ni référence qui n'y figure pas. Écris toute date et toute heure exactement au format JJ/MM/AAAA HH:mm, "
        + "telles qu'elles figurent dans les données ; n'écris jamais « vers 9 h » ni « le 7 décembre ». Ne recopie aucune référence "
        + "(INC-…, PRB-…, CHG-…) qui n'est pas dans les données, et liste dans « references » celles que tu cites.";

    public const string ArticleInstructions =
        "Tâche : à partir d'un incident résolu, prépare le brouillon d'un article de connaissance réutilisable par d'autres techniciens. "
        + "Choisis le type (Solution, Procédure, Erreur connue, FAQ). Titre court qui décrit le symptôme ; résumé d'une ou deux phrases ; "
        + "contenu en Markdown : symptômes, cause si les données la donnent, résolution en étapes numérotées. Ne nomme personne et ne cite "
        + "aucun compte ni courriel : écris « l'utilisateur » ou « le technicien ». Mots-clés : 10 au plus. " + Common;

    public static readonly string ReviewInstructions =
        "Tâche : à partir des incidents majeurs reliés à un problème, prépare la revue de l'incident majeur qui servira de description du "
        + "problème. Texte en Markdown, en quatre parties, avec exactement ces intertitres : " + string.Join(", ", ReviewParts)
        + ". La chronologie reprend les dates et heures des données, dans l'ordre ; les pistes pour l'analyse sont des questions à "
        + "instruire, pas des conclusions. " + Common;

    /// <summary>La tâche à envoyer : priorité sur les analyses de fond (RED-04), forme et faits contrôlés (RED-06, RED-07).</summary>
    public static LanguageModelTask Task(string task, DraftSources sources) => task == Article
        ? new(AssistedDrafting.FeatureKey, Article, PromptVersion, ArticleInstructions, sources.Text, ArticleSchema, ArticleForm, Priority: true,
            Facts: o => Facts.Missing(ArticleText(o), sources.Text) ?? References(o, sources))
        : new(AssistedDrafting.FeatureKey, Review, PromptVersion, ReviewInstructions, sources.Text, ReviewSchema, ReviewForm, Priority: true,
            Facts: o => Facts.Missing(o.GetProperty("revue").GetString()!, sources.Text) ?? References(o, sources));

    private static IEnumerable<string> Strings(JsonElement o, string name) => o.GetProperty(name).EnumerateArray().Select(x => x.GetString() ?? "");

    /// <summary>Le texte d'un article dont les faits se contrôlent : titre, résumé, contenu, mots-clés.</summary>
    public static string ArticleText(JsonElement o) => string.Join("\n",
        new[] { o.GetProperty("titre").GetString(), o.GetProperty("resume").GetString(), o.GetProperty("contenu").GetString() }.Concat(Strings(o, "mots_cles")));

    /// <summary>RED-07 : les références listées doivent aussi être des fiches des sources.</summary>
    private static string? References(JsonElement o, DraftSources sources) =>
        Strings(o, "references").Select(r => r.Trim()).FirstOrDefault(r => r.Length > 0 && !sources.Records.ContainsKey(r)) is { } unknown
            ? $"Fait absent des sources (référence) : « {unknown} »." : null;

    /// <summary>RED-06 : titre et contenu non vides, mots-clés de 300 caractères au plus en tout (colonne de l'article).</summary>
    private static string? ArticleForm(JsonElement o)
    {
        if (string.IsNullOrWhiteSpace(o.GetProperty("titre").GetString())) return "Titre vide.";
        if (string.IsNullOrWhiteSpace(o.GetProperty("contenu").GetString())) return "Contenu vide.";
        return string.Join(", ", Strings(o, "mots_cles")).Length > 300 ? "Mots-clés : 300 caractères au plus en tout." : null;
    }

    /// <summary>RED-01 : les quatre parties, dans l'ordre.</summary>
    private static string? ReviewForm(JsonElement o)
    {
        var text = o.GetProperty("revue").GetString() ?? "";
        var at = ReviewParts.Select(p => text.IndexOf(p, StringComparison.Ordinal)).ToList();
        if (at.Any(i => i < 0)) return $"Partie manquante : {ReviewParts[at.FindIndex(i => i < 0)]}.";
        return at.Zip(at.Skip(1)).Any(p => p.First > p.Second) ? "Parties dans le désordre." : null;
    }

    /// <summary>RED-08 : mots neutres à la place des comptes et des courriels d'un brouillon d'article.</summary>
    public static string Neutral(string text) =>
        HeldTokens().Replace(text, m => m.Groups["kind"].Value == Pseudonymizer.Account ? "l'utilisateur" : "son adresse de courriel");

    [GeneratedRegex(@"\b(?<kind>COMPTE|COURRIEL)_\d+\b")] private static partial Regex HeldTokens();

    private static readonly (string Kind, string One, string Many)[] Visible =
    [
        (Pseudonymizer.Host, "nom d'hôte", "noms d'hôte"), (Pseudonymizer.Ip, "adresse IP", "adresses IP"),
        (Pseudonymizer.Mac, "adresse MAC", "adresses MAC"), (Pseudonymizer.Serial, "numéro de série", "numéros de série"),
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
            warnings.Add($"Ce brouillon cite {string.Join(" et ", cited)}{(string.IsNullOrWhiteSpace(perimeter) ? "" : $" du périmètre {perimeter}")} ; "
                + "publié, l'article sera lu par toute l'organisation.");
        if (sources.WorkNotes) warnings.Add("Ce brouillon s'appuie sur des notes de travail ; publié, l'article sera lu par toute l'organisation.");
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
            var review = o.GetProperty("revue").GetString()!.Trim();
            return new Draft(review, "", Cited(o, review, sources));
        }
        var article = new
        {
            type = o.GetProperty("type").GetString(), title = Neutral(o.GetProperty("titre").GetString()!.Trim()),
            summary = Neutral(o.GetProperty("resume").GetString()!.Trim()), content = Neutral(o.GetProperty("contenu").GetString()!.Trim()),
            keywords = Strings(o, "mots_cles").Select(k => Neutral(k.Trim())).Where(k => k.Length > 0).Distinct().ToArray(),
        };
        var text = string.Join("\n", article.title, article.summary, article.content, string.Join(", ", article.keywords));
        return new Draft(JsonSerializer.Serialize(article, JsonSerializerOptions.Web), Warnings(text, pseudo, sources, perimeter), Cited(o, text, sources));
    }
}

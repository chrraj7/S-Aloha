using System.Text.Json;
using System.Text.RegularExpressions;
using Tafarina.Features.Host;
using Tafarina.Features.LanguageModel;

namespace Tafarina.Features.AssistedDrafting;

/// <summary>Un brouillon prêt à déposer : la valeur de la proposition, ses avertissements (motifs) et les fiches citées.</summary>
public sealed record Draft(string Value, string Reasons, IReadOnlyList<CitedRef> Cited);

/// <summary>
/// RED-01, RED-06 à RED-08, SCM-50 : les tâches de la rédaction assistée, en fonctions pures. Chacune a ses consignes
/// versionnées (OPT-27), son schéma de sortie (OPT-25), un contrôle de forme et le contrôle des faits (RED-07), et sa
/// lecture : un article devient le JSON attendu par l'API ; une revue, le texte de la description en quatre parties ; un
/// scénario d'exercice, le JSON de son scénario et de ses objectifs ; un point de situation et un retour d'expérience, leur texte.
/// </summary>
public static partial class DraftingTasks
{
    public const string Article = "article", Review = "review";
    /// <summary>SCM-50 : les trois tâches de la continuité des services, sur un exercice.</summary>
    public const string ExerciseScenario = "exercise-scenario", SituationReport = "situation-report", ExerciseFeedback = "exercise-feedback";
    public const string PromptVersion = "1";
    /// <summary>SCM-50 : les trois parties du retour d'expérience, intertitres imposés.</summary>
    public static readonly string[] FeedbackParts = ["### Ce qui a marché", "### Ce qui a manqué", "### Ce qui change"];
    /// <summary>Intertitre sous lequel la chronologie des événements s'ajoute au scénario.</summary>
    public const string TimelineHeading = "### Chronologie des événements";
    /// <summary>Bornes d'un scénario : son texte, ses objectifs et ses événements, pour tenir dans l'exercice (8 000 et 2 000).</summary>
    public const int MaxScenario = 5000, MaxObjectives = 8, MaxObjective = 240, MaxEvents = 12, MaxEvent = 240, MaxSituation = 1800, MaxFeedback = 7500;

    /// <summary>Le champ que le brouillon d'une tâche propose (OPT-14).</summary>
    public static string Field(string task) => task switch
    {
        Article => "article",
        ExerciseScenario => "scenario",
        SituationReport => "situationReport",
        ExerciseFeedback => "feedback",
        _ => "description",
    };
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

    /// <summary>SCM-50 : le scénario, les objectifs, la chronologie des événements à annoncer, et les références citées.</summary>
    public static readonly JsonElement ScenarioSchema = Schema(new()
    {
        ["scenario"] = Text(MaxScenario), ["objectifs"] = List(MaxObjectives, MaxObjective), ["chronologie"] = List(MaxEvents, MaxEvent),
        ["references"] = List(20, 30),
    });

    /// <summary>SCM-50 : le point de situation, qui tient dans une entrée du journal (2 000), et les références citées.</summary>
    public static readonly JsonElement SituationSchema = Schema(new() { ["point"] = Text(MaxSituation), ["references"] = List(20, 30) });

    /// <summary>SCM-50 : le retour d'expérience et les références citées.</summary>
    public static readonly JsonElement FeedbackSchema = Schema(new() { ["retour"] = Text(MaxFeedback), ["references"] = List(20, 30) });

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

    private const string Durations =
        " Écris chaque durée exactement comme les données l'écrivent (« 4 h », « 5,5 h ») : ne la convertis pas, ne l'arrondis pas.";

    public const string ScenarioInstructions =
        "Tâche : à partir d'un exercice de continuité planifié, prépare son scénario, ses objectifs et la chronologie des événements à "
        + "annoncer aux participants. Le scénario décrit en quelques paragraphes la situation de départ, cohérente avec la nature du "
        + "scénario, les services visés et leurs composants critiques. Les objectifs disent ce que l'exercice doit montrer, un par "
        + "élément, mesurables quand les données donnent une cible (RTO, RPO). La chronologie liste dans l'ordre les événements à "
        + "annoncer, un par élément, sans horaire ni durée qui ne figure pas dans les données ; elle met à l'épreuve ce qui manque aux "
        + "services et ce que les constats des exercices précédents ont relevé. " + Common + Durations;

    public const string SituationInstructions =
        "Tâche : à partir de l'état d'une opération de reprise en cours, prépare un point de situation court pour les décideurs : un "
        + "texte de 1 500 caractères au plus, sans intertitre ni liste. Dis dans l'ordre l'avancement, les retards, les étapes en "
        + "échec, les services repris, la reprise projetée de chaque service face à son RTO, puis les dernières décisions du "
        + "journal. Ne conclus rien que les données ne disent. " + Common + Durations;

    public static readonly string FeedbackInstructions =
        "Tâche : à partir d'un exercice de continuité réalisé, prépare son retour d'expérience. Texte en Markdown, en trois parties, "
        + "avec exactement ces intertitres : " + string.Join(", ", FeedbackParts) + ". Appuie chaque partie sur les mesures, les "
        + "écarts, le journal et les constats des données ; « Ce qui change » reprend les suites données aux constats et propose des "
        + "actions, sans en inventer la date ni le responsable. " + Common + Durations;

    /// <summary>La tâche à envoyer : priorité sur les analyses de fond (RED-04), forme et faits contrôlés (RED-06, RED-07).</summary>
    public static LanguageModelTask Task(string task, DraftSources sources)
    {
        LanguageModelTask Of(string instructions, JsonElement schema, Func<JsonElement, string?> form, Func<JsonElement, string> text) =>
            new(AssistedDrafting.FeatureKey, task, PromptVersion, instructions, sources.Text, schema, form, Priority: true,
                Facts: o => Facts.Missing(text(o), sources.Text) ?? References(o, sources));
        return task switch
        {
            Article => Of(ArticleInstructions, ArticleSchema, ArticleForm, ArticleText),
            ExerciseScenario => Of(ScenarioInstructions, ScenarioSchema, ScenarioForm, ScenarioText),
            SituationReport => Of(SituationInstructions, SituationSchema, o => Filled(o, "point", "Point de situation"), o => o.GetProperty("point").GetString()!),
            ExerciseFeedback => Of(FeedbackInstructions, FeedbackSchema, FeedbackForm, o => o.GetProperty("retour").GetString()!),
            _ => Of(ReviewInstructions, ReviewSchema, ReviewForm, o => o.GetProperty("revue").GetString()!),
        };
    }

    /// <summary>Le texte d'un scénario dont les faits se contrôlent : scénario, objectifs et chronologie.</summary>
    public static string ScenarioText(JsonElement o) =>
        string.Join("\n", new[] { o.GetProperty("scenario").GetString() }.Concat(Strings(o, "objectifs")).Concat(Strings(o, "chronologie")));

    private static string? Filled(JsonElement o, string name, string label) =>
        string.IsNullOrWhiteSpace(o.GetProperty(name).GetString()) ? $"{label} vide." : null;

    private static List<string> Items(JsonElement o, string name) => Strings(o, name).Select(x => x.Trim().TrimStart('-', '*', ' ')).Where(x => x.Length > 0).ToList();

    /// <summary>SCM-50 : un scénario, au moins un objectif et deux événements à annoncer.</summary>
    private static string? ScenarioForm(JsonElement o) => Filled(o, "scenario", "Scénario")
        ?? (Items(o, "objectifs").Count == 0 ? "Aucun objectif." : Items(o, "chronologie").Count < 2 ? "Chronologie : deux événements au moins." : null);

    /// <summary>SCM-50 : les trois parties du retour d'expérience, dans l'ordre.</summary>
    private static string? FeedbackForm(JsonElement o) => Ordered(o.GetProperty("retour").GetString() ?? "", FeedbackParts);

    private static string? Ordered(string text, string[] parts)
    {
        var at = parts.Select(p => text.IndexOf(p, StringComparison.Ordinal)).ToList();
        if (at.Any(i => i < 0)) return $"Partie manquante : {parts[at.FindIndex(i => i < 0)]}.";
        return at.Zip(at.Skip(1)).Any(p => p.First > p.Second) ? "Parties dans le désordre." : null;
    }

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
    private static string? ReviewForm(JsonElement o) => Ordered(o.GetProperty("revue").GetString() ?? "", ReviewParts);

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

    /// <summary>JSON aux accents écrits tels quels : la valeur déposée garde la longueur de son texte.</summary>
    private static readonly JsonSerializerOptions Plain = new(JsonSerializerOptions.Web) { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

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
        if (task is Review or SituationReport or ExerciseFeedback)
        {
            var text = o.GetProperty(task == Review ? "revue" : task == SituationReport ? "point" : "retour").GetString()!.Trim();
            return new Draft(text, "", Cited(o, text, sources));
        }
        if (task == ExerciseScenario)
        {
            // SCM-51 : la chronologie des événements rejoint le scénario, sous son intertitre ; les objectifs, un par ligne.
            var scenario = $"{o.GetProperty("scenario").GetString()!.Trim()}\n\n{TimelineHeading}\n\n{string.Join("\n", Items(o, "chronologie").Select(e => $"- {e}"))}";
            var objectives = string.Join("\n", Items(o, "objectifs").Select(x => $"- {x}"));
            return new Draft(JsonSerializer.Serialize(new { scenario, objectives }, Plain), "", Cited(o, $"{scenario}\n{objectives}", sources));
        }
        var article = new
        {
            type = o.GetProperty("type").GetString(), title = Neutral(o.GetProperty("titre").GetString()!.Trim()),
            summary = Neutral(o.GetProperty("resume").GetString()!.Trim()), content = Neutral(o.GetProperty("contenu").GetString()!.Trim()),
            keywords = Strings(o, "mots_cles").Select(k => Neutral(k.Trim())).Where(k => k.Length > 0).Distinct().ToArray(),
        };
        var written = string.Join("\n", article.title, article.summary, article.content, string.Join(", ", article.keywords));
        return new Draft(JsonSerializer.Serialize(article, JsonSerializerOptions.Web), Warnings(written, pseudo, sources, perimeter), Cited(o, written, sources));
    }
}

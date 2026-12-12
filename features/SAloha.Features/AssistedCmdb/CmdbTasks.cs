using System.Text.Json;
using SAloha.Features.Host;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.AssistedCmdb;

/// <summary>Une proposition tirée d'une réponse du modèle, avant son dépôt (OPT-14) : CI, champ, valeur, motif.</summary>
public record CmdbProposal(int Ci, string Field, string Value, string Reasons);

/// <summary>
/// CMA-02 : les tâches Renommer, Normaliser, Reclasser et Criticité, en fonctions pures. Chacune a ses consignes versionnées
/// (OPT-27), son schéma de sortie (OPT-25) et son champ de CI ; l'entrée ne porte que les champs utiles (CMA-07),
/// pseudonymisés par le connecteur ; chaque proposition de la réponse est vérifiée (CMA-09).
/// </summary>
public static class CmdbTasks
{
    public const string Rename = "rename", Normalize = "normalize", Reclassify = "reclassify", Criticality = "criticality";
    public const string PromptVersion = "2";   // 2 : consignes et schéma en anglais (édition anglaise)
    public const int DescriptionMax = 1000;

    public static readonly string[] CiTypes = ["Application", "Server", "Database", "Network", "Storage", "Workstation", "Software", "Other"];
    public static readonly string[] NormalizedFields = ["operatingSystem", "vendor", "model"];
    /// <summary>CFG-43 : criticités d'une application.</summary>
    public static readonly string[] Criticalities = ["Vital", "Major", "Standard", "Minor"];

    /// <summary>CMA-02 : la tâche Criticité ne vise que les applications qui n'en ont pas.</summary>
    public static bool NeedsCriticality(CiRecord ci) => ci.CiType == "Application" && string.IsNullOrWhiteSpace(ci.Criticality);

    internal static JsonElement Schema(object item) => JsonSerializer.SerializeToElement(new Dictionary<string, object>
    {
        ["type"] = "object", ["required"] = new[] { "proposals" }, ["additionalProperties"] = false,
        ["properties"] = new Dictionary<string, object> { ["proposals"] = new Dictionary<string, object> { ["type"] = "array", ["maxItems"] = 60, ["items"] = item } },
    });

    internal static Dictionary<string, object> Item(Dictionary<string, object> properties) => new()
    {
        ["type"] = "object", ["required"] = properties.Keys.ToArray(), ["additionalProperties"] = false, ["properties"] = properties,
    };

    internal static readonly Dictionary<string, object> Motif = new() { ["type"] = "string", ["maxLength"] = 300 };
    internal static readonly Dictionary<string, object> CiId = new() { ["type"] = "integer" };

    public static readonly JsonElement RenameSchema = Schema(Item(new()
    {
        ["ci"] = CiId, ["name"] = new Dictionary<string, object> { ["type"] = "string", ["maxLength"] = 200 }, ["reason"] = Motif,
    }));

    public static readonly JsonElement NormalizeSchema = Schema(Item(new()
    {
        ["ci"] = CiId, ["field"] = new Dictionary<string, object> { ["type"] = "string", ["enum"] = NormalizedFields },
        ["value"] = new Dictionary<string, object> { ["type"] = "string", ["maxLength"] = 150 }, ["reason"] = Motif,
    }));

    public static readonly JsonElement ReclassifySchema = Schema(Item(new()
    {
        ["ci"] = CiId, ["type"] = new Dictionary<string, object> { ["type"] = "string", ["enum"] = CiTypes }, ["reason"] = Motif,
    }));

    public static readonly JsonElement CriticalitySchema = Schema(Item(new()
    {
        ["ci"] = CiId, ["criticality"] = new Dictionary<string, object> { ["type"] = "string", ["enum"] = Criticalities }, ["reason"] = Motif,
    }));

    internal const string Common =
        " The CIs are given as JSON, each with its identifier “id”; answer with their identifiers. Do not invent any information "
        + "that is not in the data. The reason says, in one short sentence in English, what justifies the proposal.";

    public static string Instructions(string task, IReadOnlyList<NamingRule> naming) => task switch
    {
        Rename => "You propose new names for the CIs of a CMDB, following the naming convention of their type, given below. Propose a name "
            + "only for a CI whose name does not follow the convention; the new name follows the convention and keeps what the old one says "
            + "about the CI (role, site, number)." + Common + "\n\nConventions:\n"
            + string.Join('\n', naming.Select(n => $"- {n.CiType}: {n.Description}" + (n.Examples is { Count: > 0 } ex ? $" (examples: {string.Join(", ", ex)})" : ""))),
        Normalize => "You normalise how the operating system (operatingSystem), the vendor (vendor) and the model (model) of the CIs of a CMDB "
            + "are written. For each field written in an abbreviated or non-standard way (for example “Win2019 std” for “Windows Server 2019 "
            + "Standard”), propose the normalised form. Propose nothing for a field that is empty or already well written." + Common,
        Reclassify => $"You check the type of the CIs of a CMDB. Allowed types: {string.Join(", ", CiTypes)}. For each CI whose type is “Other” "
            + "or plainly wrong given its name, its system and its description, propose the right type. Propose nothing when the current "
            + "type is right." + Common,
        Criticality => "You propose a criticality for the applications of a CMDB that have none, among: Vital (the business stops), Major "
            + "(the business is badly degraded), Standard (an inconvenience with a workaround), Minor (comfort). Judge from the name, the "
            + "description and the relations (an application that many others depend on, or that serves payroll, invoicing or production, "
            + "is more critical). Propose nothing if the data does not allow a judgement." + Common,
        _ => throw new ArgumentException($"Unknown task: {task}", nameof(task)),
    };

    public static JsonElement SchemaOf(string task) => task switch
    {
        Rename => RenameSchema,
        Normalize => NormalizeSchema,
        Reclassify => ReclassifySchema,
        Criticality => CriticalitySchema,
        _ => throw new ArgumentException($"Unknown task: {task}", nameof(task)),
    };

    /// <summary>Champ du CI que la tâche propose de changer (OPT-14).</summary>
    public static string FieldOf(string task, string? field = null) => task switch
    {
        Rename => "title",
        Reclassify => "ciType",
        Criticality => "criticality",
        Normalize => field ?? "",
        _ => "",
    };

    /// <summary>
    /// CMA-07 : les seuls champs utiles des CI d'un lot (nom, type, environnement, système, constructeur, modèle, description
    /// bornée, relations existantes). Ni adresse, ni numéro de série, ni compte : ils ne sont pas envoyés, et s'ils paraissent
    /// dans une description, le pseudonymiseur les masque (ils lui sont déclarés).
    /// </summary>
    public static string Input(IReadOnlyList<CiRecord> batch, IReadOnlyDictionary<int, string> titles, Pseudonymizer pseudo) =>
        Serialize(batch.Select(ci => Describe(ci, titles, pseudo)));

    /// <summary>Un CI tel qu'il part au modèle (CMA-07) ; ses valeurs sensibles sont déclarées au pseudonymiseur.</summary>
    public static object Describe(CiRecord ci, IReadOnlyDictionary<int, string> titles, Pseudonymizer pseudo)
    {
        pseudo.Declare(Pseudonymizer.Ip, ci.IpAddress).Declare(Pseudonymizer.Mac, ci.MacAddress).Declare(Pseudonymizer.Serial, ci.SerialNumber)
            .Declare(Pseudonymizer.Account, ci.OwnerId);
        string Name(int id) => titles.GetValueOrDefault(id, $"CI {id}");
        return new
        {
            id = ci.Id, name = ci.Title, type = ci.CiType, environment = ci.Environment, operatingSystem = ci.OperatingSystem, vendor = ci.Vendor,
            model = ci.Model,
            description = ci.Description is { Length: > DescriptionMax } d ? d[..DescriptionMax] : ci.Description,
            relations = (ci.Outgoing ?? []).Select(r => $"{r.Type} {Name(r.TargetId)}")
                .Concat((ci.Incoming ?? []).Select(r => $"{Name(r.SourceId)} {r.Type} this CI")).ToList(),
        };
    }

    public static string Serialize(object value) =>
        JsonSerializer.Serialize(value, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    /// <summary>
    /// CMA-09 : les propositions d'une réponse valide. Écartée et comptée : un CI hors du lot, une valeur vide, un renommage
    /// d'un type sans convention, une criticité pour un CI qui n'est pas une application sans criticité, une normalisation d'un
    /// champ vide (rien à normaliser : la consigne l'exclut, mesure CMA-11). Ignorée sans compter :
    /// une valeur égale à l'actuelle, un second avis sur le même champ.
    /// </summary>
    public static (List<CmdbProposal> Kept, int Rejected) Read(string task, JsonElement output, IReadOnlyDictionary<int, CiRecord> batch,
        IReadOnlySet<string> namedTypes)
    {
        var kept = new List<CmdbProposal>();
        var rejected = 0;
        var seen = new HashSet<(int, string)>();
        foreach (var p in output.GetProperty("proposals").EnumerateArray())
        {
            var id = p.GetProperty("ci").GetInt32();
            var (field, value) = task switch
            {
                Rename => ("title", p.GetProperty("name").GetString()),
                Reclassify => ("ciType", p.GetProperty("type").GetString()),
                Criticality => ("criticality", p.GetProperty("criticality").GetString()),
                _ => (p.GetProperty("field").GetString()!, p.GetProperty("value").GetString()),
            };
            value = value?.Trim();
            if (!batch.TryGetValue(id, out var ci) || string.IsNullOrEmpty(value) || (task == Rename && !namedTypes.Contains(ci.CiType ?? ""))
                || (task == Criticality && !NeedsCriticality(ci)))
            {
                rejected++;
                continue;
            }
            var current = field switch
            {
                "title" => ci.Title,
                "ciType" => ci.CiType,
                "operatingSystem" => ci.OperatingSystem,
                "vendor" => ci.Vendor,
                "model" => ci.Model,
                "criticality" => ci.Criticality,
                _ => null,
            };
            if (task == Normalize && string.IsNullOrWhiteSpace(current))
            {
                rejected++;
                continue;
            }
            if (value == current?.Trim() || !seen.Add((id, field))) continue;
            kept.Add(new CmdbProposal(id, field, value, p.GetProperty("reason").GetString()?.Trim() ?? ""));
        }
        return (kept, rejected);
    }
}

using System.Text.Json;
using SAloha.Features.Host;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.AssistedCmdb;

/// <summary>A proposal drawn from a model answer, before it is delivered (OPT-14): CI, field, value, reason.</summary>
public record CmdbProposal(int Ci, string Field, string Value, string Reasons);

/// <summary>
/// CMA-02: the Rename, Normalise, Reclassify and Criticality tasks, as pure functions. Each has its versioned instructions
/// (OPT-27), its output schema (OPT-25) and its CI field; the input carries only the useful fields (CMA-07),
/// pseudonymised by the connector; each proposal of the answer is checked (CMA-09).
/// </summary>
public static class CmdbTasks
{
    public const string Rename = "rename", Normalize = "normalize", Reclassify = "reclassify", Criticality = "criticality";
    public const string PromptVersion = "2";   // 2: instructions and schema in English (English edition)
    public const int DescriptionMax = 1000;

    public static readonly string[] CiTypes = ["Application", "Server", "Database", "Network", "Storage", "Workstation", "Software", "Other"];
    public static readonly string[] NormalizedFields = ["operatingSystem", "vendor", "model"];
    /// <summary>CFG-43: criticalities of an application.</summary>
    public static readonly string[] Criticalities = ["Vital", "Major", "Standard", "Minor"];

    /// <summary>CMA-02: the Criticality task targets only the applications that have none.</summary>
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

    /// <summary>CI field the task proposes to change (OPT-14).</summary>
    public static string FieldOf(string task, string? field = null) => task switch
    {
        Rename => "title",
        Reclassify => "ciType",
        Criticality => "criticality",
        Normalize => field ?? "",
        _ => "",
    };

    /// <summary>
    /// CMA-07: only the useful fields of the CIs of a batch (name, type, environment, system, manufacturer, model, bounded
    /// description, existing relationships). No address, no serial number, no account: they are not sent, and if they appear
    /// in a description, the pseudonymiser masks them (they are declared to it).
    /// </summary>
    public static string Input(IReadOnlyList<CiRecord> batch, IReadOnlyDictionary<int, string> titles, Pseudonymizer pseudo) =>
        Serialize(batch.Select(ci => Describe(ci, titles, pseudo)));

    /// <summary>A CI as it goes to the model (CMA-07); its sensitive values are declared to the pseudonymiser.</summary>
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
    /// CMA-09: the proposals of a valid answer. Discarded and counted: a CI outside the batch, an empty value, a renaming
    /// of a type without a convention, a criticality for a CI that is not an application without a criticality, a normalisation of an
    /// empty field (nothing to normalise: the instructions exclude it, CMA-11 measurement). Ignored without counting:
    /// a value equal to the current one, a second opinion on the same field.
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

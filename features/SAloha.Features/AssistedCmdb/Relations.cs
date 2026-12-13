using System.Text.Json;
using SAloha.Features.Host;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.AssistedCmdb;

/// <summary>A source CI and the CIs of the analysis its description cites: the possible targets of its relationships.</summary>
public record RelationSubject(CiRecord Source, IReadOnlyList<CiRecord> Targets);

/// <summary>A relationship drawn from a model answer: source, target, type, reason.</summary>
public record RelationProposal(int Source, int Target, string Type, string Reasons);

/// <summary>
/// CMA-02: the Link task, as pure functions. The dependencies the CMDB lacks are often written in the
/// descriptions ("depends on the DB-PAY database"): the container submits only the CIs whose description cites the name or the
/// reference of another CI of the analysis, with those targets alone; the model never sees the whole CMDB. An answer that
/// links a CI outside the analysis, a CI to itself, or repeats an existing relationship is discarded and counted (CMA-09).
/// </summary>
public static class Relations
{
    public const string Task = "relate";
    /// <summary>Source CIs per request, like the batches of the other tasks.</summary>
    public const int SourcesPerRequest = 20;
    public static readonly string[] Types = ["Depends on", "Hosts", "Part of", "Connects to"];

    /// <summary>A cited name: its normalised name (four characters at least), whole in the normalised description, or its reference.</summary>
    private static bool Cites(string description, string normalized, CiRecord target)
    {
        var name = Duplicates.Normalize(target.Title);
        return (name.Length >= 4 && normalized.Contains($" {name} "))
            || (target.Reference is { Length: > 0 } reference && description.Contains(reference, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The CIs of the analysis whose description cites at least one other CI of the analysis, with those targets.</summary>
    public static List<RelationSubject> Subjects(IReadOnlyList<CiRecord> items) =>
        items.Where(c => !string.IsNullOrWhiteSpace(c.Description)).OrderBy(c => c.Id).Select(source =>
        {
            var normalized = $" {Duplicates.Normalize(source.Description)} ";
            return new RelationSubject(source, items.Where(t => t.Id != source.Id && Cites(source.Description!, normalized, t)).OrderBy(t => t.Id).ToList());
        }).Where(s => s.Targets.Count > 0).ToList();

    public static readonly JsonElement Schema = CmdbTasks.Schema(CmdbTasks.Item(new()
    {
        ["source"] = CmdbTasks.CiId, ["target"] = CmdbTasks.CiId,
        ["relation"] = new Dictionary<string, object> { ["type"] = "string", ["enum"] = Types }, ["reason"] = CmdbTasks.Motif,
    }));

    public const string Instructions =
        "You find the relations missing between the CIs of a CMDB. Each source CI is given with the CIs that its description "
        + "mentions (“targets”). Propose a relation only if the description establishes it, with its direction: “Depends on” (the "
        + "source needs the target to work), “Hosts” (the source runs the target), “Part of” (the source is a component of the "
        + "target), “Connects to” (the source exchanges with the target). Propose neither a relation already listed in “relations” "
        + "nor a relation that is merely possible." + CmdbTasks.Common;

    /// <summary>CMA-07: each source described by its useful fields, pseudonymised; its targets by their name and type.</summary>
    public static string Input(IReadOnlyList<RelationSubject> subjects, IReadOnlyDictionary<int, string> titles, Pseudonymizer pseudo) =>
        CmdbTasks.Serialize(subjects.Select(s => new
        {
            ci = CmdbTasks.Describe(s.Source, titles, pseudo),
            targets = s.Targets.Select(t => new { id = t.Id, name = t.Title, type = t.CiType }).ToList(),
        }));

    /// <summary>
    /// CMA-09: the relationships of a valid answer. Discarded and counted: a source outside the request, a target outside
    /// the analysis, a relationship from a CI to itself or one that already exists. Ignored without counting: the same relationship proposed twice.
    /// </summary>
    public static (List<RelationProposal> Kept, int Rejected) Read(JsonElement output, IReadOnlyList<RelationSubject> subjects,
        IReadOnlySet<int> analysis)
    {
        var sources = subjects.ToDictionary(s => s.Source.Id, s => s.Source);
        var kept = new List<RelationProposal>();
        var seen = new HashSet<(int, int, string)>();
        var rejected = 0;
        foreach (var p in output.GetProperty("proposals").EnumerateArray())
        {
            var (source, target, type) = (p.GetProperty("source").GetInt32(), p.GetProperty("target").GetInt32(), p.GetProperty("relation").GetString() ?? "");
            if (!sources.TryGetValue(source, out var ci) || !analysis.Contains(target) || target == source || !Types.Contains(type)
                || (ci.Outgoing ?? []).Any(r => r.TargetId == target && r.Type == type))
            {
                rejected++;
                continue;
            }
            if (!seen.Add((source, target, type))) continue;
            kept.Add(new RelationProposal(source, target, type, p.GetProperty("reason").GetString()?.Trim() ?? ""));
        }
        return (kept, rejected);
    }
}

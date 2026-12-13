using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using SAloha.Features.Host;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.AssistedCmdb;

/// <summary>A candidate pair, identifiers in ascending order, and the closeness of their names (from 0 to 1).</summary>
public record CandidatePair(int A, int B, double Score);

/// <summary>A merge drawn from a model answer: the duplicate (target of the proposal), the CI to keep, the reason.</summary>
public record MergeProposal(int Duplicate, int Keep, string Reasons);

/// <summary>
/// CMA-06: candidate duplicates, as pure functions. The container preselects the pairs itself (same environment, compatible
/// types, close names once normalised, rejected pairs excluded); the model judges only these pairs, by requests of
/// <see cref="PairsPerRequest"/> at most (fewer if the Admin set it, CMA-12), and never sees the whole CMDB. The CIs of
/// the analysis already belong to a single perimeter (CMA-07).
/// </summary>
public static partial class Duplicates
{
    public const string Task = "merge";
    public const int PairsPerRequest = 50;
    /// <summary>Minimum closeness of the compacted names (edit distance relative to the length).</summary>
    public const double MinSimilarity = 0.8;

    /// <summary>Words too common to bring two names together on their own.</summary>
    private static readonly HashSet<string> Generic =
    [
        "server", "prod", "production", "preprod", "staging", "test", "tests", "development", "virtual", "machine",
        "base", "data", "database", "app", "application", "workstation", "laptop", "desktop", "switch", "router", "storage",
        "software", "site", "headquarters", "linux", "windows", "ubuntu", "debian", "host", "node", "cluster", "main",
        "primary", "secondary", "backup", "internal", "external",
    ];

    /// <summary>Types that often designate the same thing, entered by two sources; "Other" is close to any type.</summary>
    private static readonly HashSet<string> Software = ["Application", "Software"];

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();

    /// <summary>Compared name: lower case, without accents, letters and digits separated by a single space (like ADM-40).</summary>
    public static string Normalize(string? name)
    {
        var sb = new StringBuilder();
        foreach (var ch in (name ?? "").Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ');
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public static bool Compatible(string? a, string? b) =>
        a == b || a == "Other" || b == "Other" || (Software.Contains(a ?? "") && Software.Contains(b ?? ""));

    /// <summary>Numbers of a name, without leading zeros: "01" and "1" are equal.</summary>
    private static string[] Numbers(string normalized) =>
        Digits().Matches(normalized).Select(m => m.Value.TrimStart('0') is { Length: > 0 } n ? n : "0").Order().ToArray();

    private static double Similarity(string a, string b)
    {
        if (a.Length == 0 || b.Length == 0) return 0;
        var previous = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var current = new int[b.Length + 1];
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            previous = current;
        }
        return 1 - (double)previous[b.Length] / Math.Max(a.Length, b.Length);
    }

    /// <summary>
    /// Two close names: their numbers, if both have any, are the same (SRV-PAY-01 and SRV-PAY-02 are two servers);
    /// and their compacted forms are near, or a distinctive word of one (4 letters at least, not a common word) appears in
    /// the other. Closeness: that of the compacted forms, 0.6 at least when a distinctive word is shared; 0: not close.
    /// </summary>
    public static double Closeness(string? a, string? b)
    {
        var (na, nb) = (Normalize(a), Normalize(b));
        if (na == "" || nb == "") return 0;
        var (numbersA, numbersB) = (Numbers(na), Numbers(nb));
        if (numbersA.Length > 0 && numbersB.Length > 0 && !numbersA.SequenceEqual(numbersB)) return 0;
        var (ca, cb) = (na.Replace(" ", ""), nb.Replace(" ", ""));
        var similarity = Similarity(ca, cb);
        if (similarity >= MinSimilarity) return similarity;
        static IEnumerable<string> Words(string n) =>
            n.Split(' ').Select(w => new string(w.Where(char.IsLetter).ToArray())).Where(w => w.Length >= 4 && !Generic.Contains(w));
        var shared = Words(na).Any(cb.Contains) || Words(nb).Any(ca.Contains);
        return shared ? Math.Max(similarity, 0.6) : 0;
    }

    /// <summary>
    /// Pairs to submit among the CIs of the analysis: same environment, compatible types, close names; a rejected pair
    /// (CMA-06) no longer appears. The closest first.
    /// </summary>
    public static List<CandidatePair> Candidates(IReadOnlyList<CiRecord> items, IReadOnlySet<(int, int)> declined)
    {
        var pairs = new List<CandidatePair>();
        var ordered = items.OrderBy(c => c.Id).ToList();
        for (var i = 0; i < ordered.Count; i++)
            for (var j = i + 1; j < ordered.Count; j++)
            {
                var (a, b) = (ordered[i], ordered[j]);
                if (a.Environment != b.Environment || !Compatible(a.CiType, b.CiType) || declined.Contains((a.Id, b.Id))) continue;
                if (Closeness(a.Title, b.Title) is var score and > 0) pairs.Add(new CandidatePair(a.Id, b.Id, score));
            }
        return pairs.OrderByDescending(p => p.Score).ThenBy(p => p.A).ThenBy(p => p.B).ToList();
    }

    public static readonly JsonElement Schema = CmdbTasks.Schema(CmdbTasks.Item(new()
    {
        ["keep"] = CmdbTasks.CiId, ["duplicate"] = CmdbTasks.CiId, ["reason"] = CmdbTasks.Motif,
    }));

    public const string Instructions =
        "You find the duplicates in a CMDB: two records that describe the same item (the same server, the same application, entered "
        + "twice, for example by the import and by discovery). You receive pairs of CIs. For each pair that is a duplicate, give the CI "
        + "to keep (“keep”: the most complete one, or the one whose name follows the convention) and the one to remove (“duplicate”). "
        + "Answer nothing for a pair of distinct CIs, even with close names (two nodes of a cluster, a database and the application "
        + "that uses it)." + CmdbTasks.Common;

    /// <summary>CMA-07: the pairs of a request, each CI described by its useful fields only, pseudonymised.</summary>
    public static string Input(IReadOnlyList<CandidatePair> pairs, IReadOnlyDictionary<int, CiRecord> items, IReadOnlyDictionary<int, string> titles,
        Pseudonymizer pseudo) =>
        CmdbTasks.Serialize(pairs.Select(p => new
        {
            a = CmdbTasks.Describe(items[p.A], titles, pseudo), b = CmdbTasks.Describe(items[p.B], titles, pseudo),
        }));

    /// <summary>
    /// CMA-09: the merges of a valid answer. Discarded and counted: a pair that was not submitted, or a kept CI equal to the
    /// duplicate. Ignored without counting: a second opinion on the same pair.
    /// </summary>
    public static (List<MergeProposal> Kept, int Rejected) Read(JsonElement output, IReadOnlyList<CandidatePair> pairs)
    {
        var submitted = pairs.Select(p => (p.A, p.B)).ToHashSet();
        var kept = new List<MergeProposal>();
        var seen = new HashSet<(int, int)>();
        var rejected = 0;
        foreach (var p in output.GetProperty("proposals").EnumerateArray())
        {
            var (keep, duplicate) = (p.GetProperty("keep").GetInt32(), p.GetProperty("duplicate").GetInt32());
            var pair = (Math.Min(keep, duplicate), Math.Max(keep, duplicate));
            if (keep == duplicate || !submitted.Contains(pair))
            {
                rejected++;
                continue;
            }
            if (!seen.Add(pair)) continue;
            kept.Add(new MergeProposal(duplicate, keep, p.GetProperty("reason").GetString()?.Trim() ?? ""));
        }
        return (kept, rejected);
    }
}

using System.Text.Json;
using SAloha.Features.Host;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.AssistedCmdb;

/// <summary>A staging area asset left unreconciled by CFG-41, as the API hands it over (OPT-13).</summary>
public record StagingAsset(int Id, int PerimeterId, string? Status, string? Hostname, string? IpAddress, string? MacAddress, string? SerialNumber,
    string? Vendor, string? Model, string? DetectedOs, string? DetectedType, string? OpenPorts, string? Sources, bool InDirectory, int? MatchedCiId);
public record StagingJob(int Id, int PerimeterId, bool AssistedCmdb, string? LastStatus);
public record StagingRead(StagingJob Job, List<StagingAsset> Assets);

/// <summary>An asset and its candidate CIs, from the closest to the least close.</summary>
public record StagingSubject(StagingAsset Asset, IReadOnlyList<CiRecord> Candidates);

/// <summary>A staging area assistance proposal: on the asset, a candidate CI (<c>matchedCiId</c>) or a type for the creation (<c>ciType</c>).</summary>
public record StagingProposal(int Asset, string Field, string Value, string Reasons);

/// <summary>
/// CMA-08: staging area assistance, as pure functions. For each asset, the container itself preselects at most
/// <see cref="MaxCandidates"/> candidate CIs of the perimeter (non-retired servers and equipment, with a name close to the host name, or
/// the one CFG-41 found in conflict); the model chooses one of them, or a type to create the CI. Host names, addresses and
/// serial numbers are pseudonymised (CMA-07): a CI that carries the host name receives the same token.
/// </summary>
public static class Staging
{
    public const string Task = "staging";
    public const int AssetsPerRequest = 20, MaxCandidates = 5;
    private static readonly string[] Hardware = ["Server", "Network", "Storage", "Workstation"];

    private static string? Short(string? host) => host?.Split('.')[0];

    public static List<StagingSubject> Subjects(IReadOnlyList<StagingAsset> assets, IReadOnlyList<CiRecord> items) =>
        assets.OrderBy(a => a.Id).Select(asset =>
        {
            var scored = items.Where(c => Hardware.Contains(c.CiType) && c.Status != "Retired" && c.PerimeterId == asset.PerimeterId)
                .Select(c => (Ci: c, Score: c.Id == asset.MatchedCiId ? 2
                    : Math.Max(Duplicates.Closeness(Short(asset.Hostname), c.Title), Duplicates.Closeness(asset.Hostname, c.Title))))
                .Where(x => x.Score > 0).OrderByDescending(x => x.Score).ThenBy(x => x.Ci.Id).Take(MaxCandidates).Select(x => x.Ci).ToList();
            return new StagingSubject(asset, scored);
        }).ToList();

    public static readonly JsonElement Schema = CmdbTasks.Schema(CmdbTasks.Item(new()
    {
        ["asset"] = CmdbTasks.CiId, ["ci"] = CmdbTasks.CiId,
        ["type"] = new Dictionary<string, object> { ["type"] = "string", ["enum"] = CmdbTasks.CiTypes }, ["reason"] = CmdbTasks.Motif,
    }));

    public const string Instructions =
        "You help match equipment discovered on the network with the CIs of a CMDB. Each asset is given with its candidate CIs. "
        + "If one of them describes the same equipment (same name, same system, same vendor and model), answer with its identifier in "
        + "“ci”; otherwise, answer 0 in “ci” and the type of CI to create in “type”. In both cases, “type” is the type of the "
        + "equipment. Host names, addresses and serial numbers are replaced by tokens: two identical tokens stand for the same "
        + "value. Answer for each asset, by its identifier “id”." + CmdbTasks.Common;

    /// <summary>CMA-07: each asset and its candidates, sensitive values declared to the pseudonymiser.</summary>
    public static string Input(IReadOnlyList<StagingSubject> subjects, Pseudonymizer pseudo)
    {
        foreach (var s in subjects)
        {
            pseudo.Declare(Pseudonymizer.Host, s.Asset.Hostname).Declare(Pseudonymizer.Host, Short(s.Asset.Hostname))
                .Declare(Pseudonymizer.Ip, s.Asset.IpAddress).Declare(Pseudonymizer.Mac, s.Asset.MacAddress).Declare(Pseudonymizer.Serial, s.Asset.SerialNumber);
            foreach (var c in s.Candidates)
                pseudo.Declare(Pseudonymizer.Ip, c.IpAddress).Declare(Pseudonymizer.Mac, c.MacAddress).Declare(Pseudonymizer.Serial, c.SerialNumber)
                    .Declare(Pseudonymizer.Account, c.OwnerId);
        }
        return CmdbTasks.Serialize(subjects.Select(s => new
        {
            // The short name: a CI that carries it receives the same token (the domain does not help to match).
            id = s.Asset.Id, name = Short(s.Asset.Hostname), operatingSystem = s.Asset.DetectedOs, vendor = s.Asset.Vendor, model = s.Asset.Model,
            detectedType = s.Asset.DetectedType, ports = s.Asset.OpenPorts, sources = s.Asset.Sources, inDirectory = s.Asset.InDirectory,
            candidates = s.Candidates.Select(c => new
            {
                id = c.Id, name = c.Title, type = c.CiType, operatingSystem = c.OperatingSystem, vendor = c.Vendor, model = c.Model,
            }).ToList(),
        }));
    }

    /// <summary>
    /// CMA-09: the proposals of a valid answer. Discarded and counted: an asset outside the request, a CI that is not one
    /// of its candidates. Ignored without counting: a second opinion on the same asset, a type equal to the detected type without a candidate CI,
    /// the CI that CFG-41 already proposed.
    /// </summary>
    public static (List<StagingProposal> Kept, int Rejected) Read(JsonElement output, IReadOnlyList<StagingSubject> subjects)
    {
        var byId = subjects.ToDictionary(s => s.Asset.Id);
        var kept = new List<StagingProposal>();
        var seen = new HashSet<int>();
        var rejected = 0;
        foreach (var p in output.GetProperty("proposals").EnumerateArray())
        {
            var (asset, ci, type) = (p.GetProperty("asset").GetInt32(), p.GetProperty("ci").GetInt32(), p.GetProperty("type").GetString() ?? "");
            if (!byId.TryGetValue(asset, out var subject) || (ci != 0 && subject.Candidates.All(c => c.Id != ci)))
            {
                rejected++;
                continue;
            }
            if (!seen.Add(asset)) continue;
            var reasons = p.GetProperty("reason").GetString()?.Trim() ?? "";
            if (ci != 0 && ci != subject.Asset.MatchedCiId) kept.Add(new StagingProposal(asset, "matchedCiId", ci.ToString(), reasons));
            else if (ci == 0 && type != subject.Asset.DetectedType) kept.Add(new StagingProposal(asset, "ciType", type, reasons));
        }
        return (kept, rejected);
    }
}

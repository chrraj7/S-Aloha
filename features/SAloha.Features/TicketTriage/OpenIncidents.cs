using SAloha.Features.Host;

namespace SAloha.Features.TicketTriage;

/// <summary>Correlation settings (TRI-05 to TRI-07); adjustable by the Admin with TRI-13.</summary>
public record CorrelationSettings(int WindowMinutes = 60, int OutageThreshold = 3, double MinSimilarity = 0.60);

/// <summary>An open incident of triage's own index (TRI-06): what is needed to correlate it, nothing more.</summary>
public sealed record OpenEntry(int Id, int PerimeterId, int? ServiceId, IReadOnlyList<int> CiIds, DateTime CreatedAt, string Status,
    string Impact, string Text, float[]? Vector)
{
    public static OpenEntry From(IncidentRead read, float[]? vector) => new(read.Incident.Id, read.Incident.PerimeterId, read.Incident.ServiceId,
        read.ConfigurationItemIds, read.Incident.CreatedAt, read.Incident.Status ?? "", read.Incident.Impact ?? "", TextOf(read.Incident), vector);

    /// <summary>TRI-06: title and description, 2,000 characters at most.</summary>
    public static string TextOf(IncidentData i)
    {
        var text = $"{i.Title}\n{i.Description}".Trim();
        return text.Length > 2000 ? text[..2000] : text;
    }
}

/// <summary>Probable outage: linked incidents of the same perimeter, from the oldest to the most recent, and what links them.</summary>
public sealed record OutageGroup(int PerimeterId, IReadOnlyList<int> Members, string Basis, int? ServiceId, string Reasons);

/// <summary>
/// Own index of the open incidents (TRI-06): in memory only (TRI-14), rebuilt at start-up from
/// the API and kept up to date by the event feed; a resolved, closed or deleted incident leaves it. It never
/// serves the search or the similar cases (RAG-01): it does not leave the container.
/// </summary>
public class OpenIncidents
{
    /// <summary>TRI-05: open in the sense of the correlation.</summary>
    public static readonly string[] Open = ["New", "In progress", "On hold"];

    private readonly Dictionary<int, OpenEntry> entries = [];
    public bool Built { get; private set; }
    public DateTime? RebuiltAt { get; private set; }
    public int Count => entries.Count;

    public OpenEntry? Get(int id) => entries.GetValueOrDefault(id);
    public void Upsert(OpenEntry e) => entries[e.Id] = e;
    public bool Remove(int id) => entries.Remove(id);
    public IReadOnlyList<OpenEntry> InPerimeter(int perimeterId) => entries.Values.Where(e => e.PerimeterId == perimeterId).ToList();
    public IReadOnlyList<int> Perimeters => entries.Values.Select(e => e.PerimeterId).Distinct().ToList();

    public void Replace(IEnumerable<OpenEntry> all)
    {
        entries.Clear();
        foreach (var e in all) entries[e.Id] = e;
        Built = true;
        RebuiltAt = DateTime.UtcNow;
    }

    /// <summary>
    /// TRI-05, TRI-06: two open incidents of the same perimeter, created within the interval window, are
    /// probably linked if they carry the same service, are linked to the same CI, or if their similarity reaches the threshold.
    /// </summary>
    public static (bool Service, bool Ci, bool Sens) Links(OpenEntry a, OpenEntry b, CorrelationSettings s)
    {
        if (a.Id == b.Id || a.PerimeterId != b.PerimeterId) return default;
        if ((a.CreatedAt - b.CreatedAt).Duration() > TimeSpan.FromMinutes(s.WindowMinutes)) return default;
        var service = a.ServiceId is not null && a.ServiceId == b.ServiceId;
        var ci = a.CiIds.Intersect(b.CiIds).Any();
        var sens = a.Vector is not null && b.Vector is not null && EmbeddingClient.Cosine(a.Vector, b.Vector) >= s.MinSimilarity;
        return (service, ci, sens);
    }

    public static bool Linked(OpenEntry a, OpenEntry b, CorrelationSettings s) => Links(a, b, s) is var l && (l.Service || l.Ci || l.Sens);

    /// <summary>
    /// TRI-07: incidents linked step by step form a group; a group of at least <c>OutageThreshold</c>
    /// incidents is a probable outage. Never two perimeters (TRI-11): correlation happens only within a perimeter.
    /// </summary>
    public static List<OutageGroup> Outages(IReadOnlyList<OpenEntry> perimeter, CorrelationSettings s, IReadOnlyDictionary<int, string> serviceTitles)
    {
        var groups = new List<OutageGroup>();
        var seen = new HashSet<int>();
        foreach (var start in perimeter.OrderBy(e => e.CreatedAt).ThenBy(e => e.Id))
        {
            if (!seen.Add(start.Id)) continue;
            var members = new List<OpenEntry> { start };
            var kinds = (Service: 0, Ci: 0, Sens: 0);
            for (var i = 0; i < members.Count; i++)
                foreach (var other in perimeter)
                {
                    var l = Links(members[i], other, s);
                    if (!(l.Service || l.Ci || l.Sens)) continue;
                    if (seen.Add(other.Id)) members.Add(other);
                    kinds = (kinds.Service + (l.Service ? 1 : 0), kinds.Ci + (l.Ci ? 1 : 0), kinds.Sens + (l.Sens ? 1 : 0));
                }
            if (members.Count < s.OutageThreshold) continue;
            var ordered = members.OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).ToList();
            var n = ordered.Count;
            var commonService = ordered.Select(m => m.ServiceId).Distinct().Count() == 1 ? ordered[0].ServiceId : null;
            var commonCi = ordered.Skip(1).Aggregate((IEnumerable<int>)ordered[0].CiIds, (acc, m) => acc.Intersect(m.CiIds)).Any();
            var (basis, service, reasons) =
                commonService is { } sid ? ("service", (int?)sid, $"{n} open incidents on the service {serviceTitles.GetValueOrDefault(sid, $"#{sid}")}")
                : commonCi ? ("ci", null, $"{n} open incidents linked to the same CI")
                : kinds.Sens > 0 && kinds.Service == 0 && kinds.Ci == 0 ? ("meaning", null, $"{n} open incidents with similar descriptions")
                : (kinds.Sens >= Math.Max(kinds.Service, kinds.Ci) ? "meaning" : kinds.Ci > kinds.Service ? "ci" : "service", (int?)null,
                   $"{n} open incidents related by their service, a CI or their description");
            groups.Add(new OutageGroup(start.PerimeterId, ordered.Select(m => m.Id).ToList(), basis, service, reasons));
        }
        return groups;
    }
}

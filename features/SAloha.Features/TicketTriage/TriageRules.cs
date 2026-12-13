using SAloha.Features.Host;

namespace SAloha.Features.TicketTriage;

/// <summary>A triage suggestion: proposable field (OPT-14), value, reason in plain words and cited records (TRI-08).</summary>
public record Suggestion(string Field, string Value, string Reasons, IReadOnlyList<CitedRef> Cited, double? Confidence);

/// <summary>
/// Vote settings (TRI-03) and enabled suggestions, set by the Admin (TRI-13): a switched-off suggestion is no longer
/// proposed, neither while typing nor in the background; with the probable outage switched off, none is reported any more.
/// </summary>
public record TriageSettings(int Neighbours = 10, int MinVoters = 3, double MinShare = 0.5, bool Category = true, bool Service = true,
    bool Group = true, bool Impact = true, bool Outage = true);

/// <summary>
/// Rules of assisted ticket triage, without side effects: neighbours' vote (TRI-03), impact through the
/// criticality (TRI-04), reasons (TRI-08). No suggestion applies on its own: they become
/// proposals, which the agent decides (OPT-15).
/// </summary>
public static class TriageRules
{
    /// <summary>TRI-01: a New or In progress incident.</summary>
    public static readonly string[] InScope = ["New", "In progress"];

    public const string InService = "In service";
    private static readonly string[] Impacts = ["Low", "Medium", "High"];

    /// <summary>TRI-04: criticality of a service (Low, Medium, High) and of a CI (CFG-43) as impact.</summary>
    private static readonly Dictionary<string, string> ServiceImpact = new() { ["High"] = "High", ["Medium"] = "Medium", ["Low"] = "Low" };
    private static readonly Dictionary<string, string> CiImpact = new()
    { ["Vital"] = "High", ["Major"] = "High", ["Standard"] = "Medium", ["Minor"] = "Low" };

    public static IReadOnlyList<Suggestion> Suggest(IncidentData incident, SimilarResult similar, IReadOnlyList<ServiceData> services,
        IReadOnlyList<CategoryData> categories, IReadOnlyList<CiData> cis, TriageSettings settings, OutageGroup? outage = null)
    {
        var list = new List<Suggestion>();
        var neighbours = similar.Neighbours.Take(settings.Neighbours).Select(n => n.Incident).ToList();
        var words = similar.Semantic ? "" : " (by words only)";
        var byId = services.ToDictionary(s => s.Id);

        // TRI-03: active category (ADM-51: any category as long as the practice has no active one).
        var active = categories.Where(c => c.Active).Select(c => c.Name).ToList();
        string? CategoryOf(IncidentData n)
        {
            var name = n.Category?.Trim();
            if (string.IsNullOrEmpty(name)) return null;
            return active.Count == 0 ? name : active.FirstOrDefault(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
        }
        if (settings.Category && Vote(neighbours, CategoryOf, incident.Category, settings) is { } category)
            list.Add(new("category", category.Value,
                $"{category.Count} of the {neighbours.Count} closest resolved incidents have the category {category.Value}{words}",
                category.Voters, category.Share));

        // TRI-03: service in service in the catalogue.
        string? ServiceOf(IncidentData n) =>
            n.ServiceId is { } id && byId.TryGetValue(id, out var s) && s.Status == InService ? id.ToString() : null;
        if (settings.Service && Vote(neighbours, ServiceOf, incident.ServiceId?.ToString(), settings) is { } service)
            list.Add(new("serviceId", service.Value,
                $"{service.Count} of the {neighbours.Count} closest resolved incidents have the service {byId[int.Parse(service.Value)].Title}{words}",
                service.Voters, service.Share));

        // TRI-03: owner group; a neighbour assigned to a person does not vote for the group.
        string? GroupOf(IncidentData n) => n.OwnerType == "Group" && !string.IsNullOrWhiteSpace(n.OwnerId) ? n.OwnerId.Trim() : null;
        var currentGroup = incident.OwnerType == "Group" ? incident.OwnerId : null;
        if (settings.Group && Vote(neighbours, GroupOf, currentGroup, settings) is { } group)
        {
            var name = neighbours.Where(n => string.Equals(GroupOf(n), group.Value, StringComparison.OrdinalIgnoreCase))
                .Select(n => n.OwnerDisplayName).FirstOrDefault(d => !string.IsNullOrWhiteSpace(d)) ?? group.Value;
            list.Add(new("owner", group.Value,
                $"{group.Count} of the {neighbours.Count} closest resolved incidents were handled by {name}{words}",
                group.Voters, group.Share));
        }

        if (settings.Impact && Impact(incident, byId, cis, settings.Outage ? outage : null) is { } impact) list.Add(impact);
        return list;
    }

    private sealed record Tally(string Value, int Count, double Share, IReadOnlyList<CitedRef> Voters);

    /// <summary>
    /// TRI-03: a value is suggested only if it gathers at least <c>MinVoters</c> voters and the share
    /// <c>MinShare</c> of the voters, and if it differs from the value entered. Two values tied at the top
    /// settle nothing: no suggestion.
    /// </summary>
    private static Tally? Vote(List<IncidentData> neighbours, Func<IncidentData, string?> valueOf, string? current, TriageSettings settings)
    {
        var votes = neighbours.Select(n => (Neighbour: n, Value: valueOf(n))).Where(v => v.Value is not null).ToList();
        if (votes.Count == 0) return null;
        var ranked = votes.GroupBy(v => v.Value!, StringComparer.OrdinalIgnoreCase)
            .Select(g => (Value: g.First().Value!, Members: g.ToList())).OrderByDescending(g => g.Members.Count).ToList();
        var best = ranked[0];
        if (ranked.Count > 1 && ranked[1].Members.Count == best.Members.Count) return null;
        var count = best.Members.Count;
        if (count < settings.MinVoters || count < settings.MinShare * votes.Count) return null;
        if (string.Equals(best.Value, current?.Trim(), StringComparison.OrdinalIgnoreCase)) return null;
        return new Tally(best.Value, count, Math.Round((double)count / votes.Count, 2),
            best.Members.Select(m => new CitedRef("incident", m.Neighbour.Id)).Take(20).ToList());
    }

    /// <summary>TRI-04: High impact of an incident of a probable outage, justified by it; null if it already is.</summary>
    public static Suggestion? OutageImpact(int incidentId, string? current, OutageGroup outage) =>
        current == "High" ? null : new("impact", "High", $"Probable outage: {outage.Reasons}",
            outage.Members.Where(m => m != incidentId).Take(20).Select(m => new CitedRef("incident", m)).ToList(), null);

    /// <summary>
    /// TRI-04: the highest of the values given by the service's criticality and by that of the linked CIs,
    /// if it differs from the impact entered. The reason names the service, shared by the whole organisation;
    /// a CI is cited without being named, so that a reader who cannot see it does not read it (TRI-11).
    /// </summary>
    public static Suggestion? Impact(IncidentData incident, IReadOnlyDictionary<int, ServiceData> services, IReadOnlyList<CiData> cis,
        OutageGroup? outage = null)
    {
        // TRI-04: a probable outage (TRI-07) suggests High; it is the highest value, it alone justifies.
        if (outage is not null) return OutageImpact(incident.Id, incident.Impact, outage);
        var sources = new List<(string Impact, string Reason, CitedRef Cited)>();
        if (incident.ServiceId is { } id && services.TryGetValue(id, out var service)
            && service.Criticality is { } sc && ServiceImpact.TryGetValue(sc, out var fromService))
            sources.Add((fromService, $"service {service.Title}, criticality {sc}", new CitedRef("service", service.Id)));
        foreach (var ci in cis)
            if (ci.Criticality is { } cc && CiImpact.TryGetValue(cc, out var fromCi))
                sources.Add((fromCi, $"linked CI with criticality {cc}", new CitedRef("ci", ci.Id)));
        if (sources.Count == 0) return null;
        var highest = sources.MaxBy(s => Array.IndexOf(Impacts, s.Impact)).Impact;
        if (highest == incident.Impact) return null;
        var top = sources.Where(s => s.Impact == highest).ToList();
        return new("impact", highest, string.Join("; ", top.Select(s => s.Reason).Distinct()), top.Select(s => s.Cited).Distinct().ToList(), null);
    }
}

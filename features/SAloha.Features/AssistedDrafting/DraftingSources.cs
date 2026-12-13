using System.Globalization;
using System.Text;
using SAloha.Features.Host;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.AssistedDrafting;

/// <summary>
/// The sources of a draft, read with the requester's rights (RED-03): their text sent to the model (before
/// pseudonymisation, the basis of the fact check, RED-07), the citable records (references → cited records) and
/// what must be flagged at review (work notes, RED-08).
/// </summary>
public sealed record DraftSources(string Text, IReadOnlyDictionary<string, CitedRef> Records, bool WorkNotes, int MajorIncidents = 0);

/// <summary>
/// RED-05: what goes to the model, as pure functions. Article: title, description, resolution and its code, category,
/// service, the latest comments (public and work notes), each bounded and in total. Review: for each linked and visible
/// major incident, title, description, impact, service, resolution, timeline drawn from the audit log (dates
/// <c>DD/MM/YYYY HH:mm</c> in the organisation's time zone, named), child incidents (number and services), comments.
/// No attachment and no secret; the accounts and the names of people are declared to the pseudonymiser (OPT-24).
/// </summary>
public static class DraftingSources
{
    /// <summary>Kept length of a free field (description, resolution).</summary>
    public const int FieldMax = 4000;
    /// <summary>Major incidents, and children per incident, at most in a review.</summary>
    public const int MaxMajors = 10, MaxChildrenRead = 20;
    /// <summary>Audit log field of a child that traces its attachment (INC-16): references of the old and the new parent.</summary>
    public const string ParentField = "parent incident";

    public static string Cut(string? text, int max)
    {
        var t = (text ?? "").Trim();
        return t.Length <= max ? t : t[..max].TrimEnd() + " […]";
    }

    /// <summary>Organisation time zone; unknown to the container: UTC, named as such.</summary>
    public static TimeZoneInfo Zone(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id))
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException) { }
        return TimeZoneInfo.Utc;
    }

    public static string ZoneName(TimeZoneInfo zone) => zone == TimeZoneInfo.Utc ? "UTC" : zone.Id;

    /// <summary>RED-06: the required format of dates and times, which the fact check compares.</summary>
    public static string Stamp(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>The people named by a record, declared to the pseudonymiser as accounts (never restored in an article).</summary>
    public static void DeclarePeople(Pseudonymizer pseudo, DraftIncident i)
    {
        foreach (var v in new[] { i.OwnerId, i.OwnerDisplayName, i.CallerId, i.CallerDisplayName, i.CreatedBy, i.CreatedByDisplayName })
            pseudo.Declare(Pseudonymizer.Account, v);
    }

    /// <summary>RED-05: the latest comments, from the oldest to the most recent, each bounded and in total; work notes marked.</summary>
    public static (string Text, bool WorkNotes) Comments(IReadOnlyList<DraftComment> comments, DraftingLimits limits, Pseudonymizer pseudo)
    {
        var kept = new List<string>();
        var total = 0;
        var notes = false;
        foreach (var c in comments.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id).Take(limits.Comments))
        {
            var body = Cut(c.Body, limits.CommentChars);
            if (total + body.Length > limits.CommentsChars) break;
            total += body.Length;
            pseudo.Declare(Pseudonymizer.Account, c.Author).Declare(Pseudonymizer.Account, c.AuthorDisplayName);
            var note = c.Visibility == "Note";
            notes |= note;
            kept.Add($"- {(note ? "[work note] " : "")}{body.Replace("\n", "\n  ")}");
        }
        kept.Reverse();
        return (kept.Count == 0 ? "(none)" : string.Join("\n", kept), notes);
    }

    /// <summary>RED-05, Article task: the resolved incident and its latest comments.</summary>
    public static DraftSources Article(DraftIncident i, IReadOnlyList<DraftComment> comments, DraftingLimits limits, Pseudonymizer pseudo)
    {
        DeclarePeople(pseudo, i);
        var (text, notes) = Comments(comments, limits, pseudo);
        var b = new StringBuilder();
        b.AppendLine($"Incident {i.Reference} ({i.Status})");
        b.AppendLine($"Title: {i.Title}");
        b.AppendLine($"Service: {Or(i.AffectedService)}");
        b.AppendLine($"Category: {Or(i.Category)}");
        b.AppendLine("Description:").AppendLine(Or(Cut(i.Description, FieldMax)));
        b.AppendLine($"Resolution ({Or(i.ResolutionCode)}):").AppendLine(Or(Cut(i.Resolution, FieldMax)));
        b.AppendLine("Comments, from oldest to most recent:").Append(text);
        return new DraftSources(b.ToString(), new Dictionary<string, CitedRef> { [i.Reference ?? ""] = new("incident", i.Id) }, notes);
    }

    /// <summary>A major incident of the review, read with its sources.</summary>
    public sealed record Major(DraftIncident Incident, IReadOnlyList<DraftHistoryEntry> History, IReadOnlyList<DraftIncident> Children,
        IReadOnlyDictionary<int, DateTime> AttachedAt, IReadOnlyList<DraftComment> Comments);

    /// <summary>
    /// RED-05: the timeline of a major incident, drawn from its audit log — creation, major declaration,
    /// owner and status changes, resolution — and from the attachment of its visible children.
    /// </summary>
    public static List<(DateTime At, string Line)> Chronology(Major m)
    {
        var lines = new List<(DateTime, string)>();
        foreach (var h in m.History)
        {
            var line = (h.Action, h.Field) switch
            {
                ("Creation", _) => $"creation of {m.Incident.Reference}" + (h.NewValue is { Length: > 0 } s ? $" (status {s})" : ""),
                ("Transition" or "Forced transition", "status") => $"status {h.OldValue} → {h.NewValue}",
                ("Modification", "isMajor") when h.NewValue is "True" or "true" => "declared a major incident",
                ("Modification", "isMajor") => "no longer a major incident",
                ("Modification", "ownerDisplayName") => $"owner: {Or(h.NewValue)}",
                ("Modification", "resolution") when !string.IsNullOrWhiteSpace(h.NewValue) => "resolution filled in",
                _ => null,
            };
            if (line is not null) lines.Add((h.At, line));
        }
        foreach (var c in m.Children)
            if (m.AttachedAt.TryGetValue(c.Id, out var at))
                lines.Add((at, $"attachment of {c.Reference} ({Or(c.AffectedService)})"));
        return lines.OrderBy(l => l.Item1).ToList();
    }

    /// <summary>RED-05, Review task: the problem and its visible major incidents.</summary>
    public static DraftSources Review(DraftProblem problem, IReadOnlyList<Major> majors, DraftingLimits limits, TimeZoneInfo zone, Pseudonymizer pseudo)
    {
        var records = new Dictionary<string, CitedRef> { [problem.Reference ?? ""] = new("problem", problem.Id) };
        var notes = false;
        var b = new StringBuilder();
        b.AppendLine($"Problem {problem.Reference}: {problem.Title}");
        b.AppendLine($"Dates and times in the {ZoneName(zone)} time zone, in the DD/MM/YYYY HH:mm format.");
        foreach (var m in majors)
        {
            var i = m.Incident;
            DeclarePeople(pseudo, i);
            records[i.Reference ?? ""] = new("incident", i.Id);
            b.AppendLine().AppendLine($"Major incident {i.Reference}: {i.Title}");
            b.AppendLine($"Impact: {Or(i.Impact)} · Service: {Or(i.AffectedService)} · Status: {i.Status}");
            b.AppendLine("Description:").AppendLine(Or(Cut(i.Description, FieldMax)));
            b.AppendLine($"Resolution ({Or(i.ResolutionCode)}):").AppendLine(Or(Cut(i.Resolution, FieldMax)));
            b.AppendLine("Timeline:");
            foreach (var (at, line) in Chronology(m)) b.AppendLine($"- {Stamp(at, zone)} — {line}");
            var services = m.Children.Select(c => Or(c.AffectedService)).Distinct().Order().ToList();
            b.AppendLine($"Child incidents: {m.Children.Count}" + (services.Count > 0 ? $" ({string.Join(", ", services)})" : ""));
            foreach (var c in m.Children) records[c.Reference ?? ""] = new("incident", c.Id);
            var (text, workNotes) = Comments(m.Comments, limits, pseudo);
            notes |= workNotes;
            b.AppendLine("Comments, from oldest to most recent:").AppendLine(text);
        }
        return new DraftSources(b.ToString().TrimEnd(), records, notes, majors.Count);
    }

    private static string Or(string? v) => string.IsNullOrWhiteSpace(v) ? "—" : v.Trim();
}

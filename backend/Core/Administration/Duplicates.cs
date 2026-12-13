using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Records;
using SAloha.Api.Modules.ChangeEnablement;
using SAloha.Api.Modules.ContinualImprovement;
using SAloha.Api.Modules.IncidentManagement;
using SAloha.Api.Modules.KnowledgeManagement;
using SAloha.Api.Modules.ProblemManagement;
using SAloha.Api.Modules.ServiceRequestManagement;

namespace SAloha.Api.Core.Administration;

/// <summary>ADM-42: pair set aside by the Admin ("not a duplicate"), identifiers in increasing order.</summary>
public class DuplicateDismissal
{
    public int Id { get; set; }
    [MaxLength(20)] public string Type { get; set; } = "";
    public int FirstId { get; set; }
    public int SecondId { get; set; }
    [MaxLength(100)] public string DismissedBy { get; set; } = "";
    public DateTime DismissedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// ADM-40, ADM-41: probable duplicates (same practice, same perimeter, identical normalised title,
/// created at most 7 days apart) and merge of a duplicate into the record kept.
/// </summary>
public class Duplicates(AppDbContext db)
{
    public static readonly TimeSpan Window = TimeSpan.FromDays(7);

    /// <summary>Practices examined: CIs, services, agreements, assessments and projects are excluded (registers kept by hand).</summary>
    private static readonly Dictionary<string, (Func<AppDbContext, IQueryable<Record>> Set, Func<AppDbContext, int, Task<List<Deletion.Impact>>> Cascade)> Practices = new()
    {
        ["incident"] = (d => d.Incidents, (d, id) => Deletion.CascadeAsync<Incident>(d, id)),
        ["request"] = (d => d.ServiceRequests, (d, id) => Deletion.CascadeAsync<ServiceRequest>(d, id)),
        ["problem"] = (d => d.Problems, (d, id) => Deletion.CascadeAsync<Problem>(d, id)),
        ["change"] = (d => d.Changes, (d, id) => Deletion.CascadeAsync<Change>(d, id)),
        ["article"] = (d => d.KnowledgeArticles, (d, id) => Deletion.CascadeAsync<KnowledgeArticle>(d, id)),
        ["improvement"] = (d => d.Improvements, (d, id) => Deletion.CascadeAsync<Improvement>(d, id)),
    };

    public static bool Supports(string type) => Practices.ContainsKey(type);

    /// <summary>Title compared: lower case, without accents, letters and digits separated by a single space.</summary>
    public static string Normalize(string title)
    {
        var decomposed = title.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ');
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public record Side(int Id, string Reference, string Title, string Status, DateTime CreatedAt, int PerimeterId);
    public record Pair(string Type, Side First, Side Second);

    /// <summary>Probable pairs, all practices examined, newest first, 200 at most.</summary>
    public async Task<List<Pair>> FindAsync()
    {
        var dismissed = (await db.DuplicateDismissals.AsNoTracking().Select(d => new { d.Type, d.FirstId, d.SecondId }).ToListAsync())
            .Select(d => (d.Type, d.FirstId, d.SecondId)).ToHashSet();
        var pairs = new List<Pair>();
        foreach (var (type, practice) in Practices)
        {
            var rows = await practice.Set(db).AsNoTracking()
                .Select(r => new Side(r.Id, r.Reference, r.Title, r.Status, r.CreatedAt, r.PerimeterId)).ToListAsync();
            foreach (var group in rows.GroupBy(r => (r.PerimeterId, Key: Normalize(r.Title))).Where(g => g.Key.Key != "" && g.Count() > 1))
            {
                var ordered = group.OrderBy(r => r.CreatedAt).ToList();
                for (var i = 0; i < ordered.Count; i++)
                    for (var j = i + 1; j < ordered.Count && ordered[j].CreatedAt - ordered[i].CreatedAt <= Window; j++)
                    {
                        var (a, b) = ordered[i].Id < ordered[j].Id ? (ordered[i], ordered[j]) : (ordered[j], ordered[i]);
                        if (!dismissed.Contains((type, a.Id, b.Id))) pairs.Add(new Pair(type, a, b));
                    }
            }
        }
        return pairs.OrderByDescending(p => p.Second.CreatedAt).Take(200).ToList();
    }

    public async Task DismissAsync(string type, int a, int b, string by)
    {
        var (first, second) = a < b ? (a, b) : (b, a);
        if (!await db.DuplicateDismissals.AnyAsync(d => d.Type == type && d.FirstId == first && d.SecondId == second))
        {
            db.DuplicateDismissals.Add(new DuplicateDismissal { Type = type, FirstId = first, SecondId = second, DismissedBy = by });
            await db.SaveChangesAsync();
        }
    }

    public record MergeResult(string? Error, int LinksMoved, int CommentsMoved);

    /// <summary>
    /// ADM-41: carries the duplicate's links and comments over to the record kept, then deletes the
    /// duplicate; refused if the duplicate carries elements specific to its practice.
    /// </summary>
    public async Task<MergeResult> MergeAsync(string type, int keepId, int removeId, string author, string authorDisplay)
    {
        var practice = Practices[type];
        if (keepId == removeId) return new("Choose two different records.", 0, 0);
        var keep = await practice.Set(db).FirstOrDefaultAsync(r => r.Id == keepId);
        var remove = await practice.Set(db).FirstOrDefaultAsync(r => r.Id == removeId);
        if (keep is null || remove is null) return new("Record not found.", 0, 0);
        if (keep.PerimeterId != remove.PerimeterId) return new("The two records are not in the same perimeter.", 0, 0);
        var own = await practice.Cascade(db, removeId);
        if (own.Count > 0)
            return new($"{remove.Reference} carries {string.Join(", ", own.Select(i => $"{i.Count} {i.Label}"))}: to handle by hand before the merge.", 0, 0);

        await using var tx = await db.Database.BeginTransactionAsync();
        var keepLinks = await db.ItemLinks.Where(l => (l.FromType == type && l.FromId == keepId) || (l.ToType == type && l.ToId == keepId))
            .Select(l => l.FromType == type && l.FromId == keepId ? new { T = l.ToType, I = l.ToId } : new { T = l.FromType, I = l.FromId }).ToListAsync();
        var linked = keepLinks.Select(x => (x.T, x.I)).ToHashSet();
        var moved = 0;
        foreach (var link in await db.ItemLinks.Where(l => (l.FromType == type && l.FromId == removeId) || (l.ToType == type && l.ToId == removeId)).ToListAsync())
        {
            var fromRemoved = link.FromType == type && link.FromId == removeId;
            var other = fromRemoved ? (link.ToType, link.ToId) : (link.FromType, link.FromId);
            // Without a link to itself or a duplicate link (SOC-12).
            if (other == (type, keepId) || !linked.Add(other)) { db.ItemLinks.Remove(link); continue; }
            if (fromRemoved) link.FromId = keepId; else link.ToId = keepId;
            moved++;
        }
        var comments = await db.Comments.Where(c => c.TargetType == type && c.TargetId == removeId).ToListAsync();
        foreach (var c in comments) c.TargetId = keepId;
        // SOC-25: the duplicate's attachments follow its comments (the storage objects stay in place).
        foreach (var a in await db.Attachments.Where(a => a.TargetType == type && a.TargetId == removeId).ToListAsync()) a.TargetId = keepId;
        // Alerts of the duplicate: they would lead to a record that has gone (like SOC-14).
        var notifications = db.Notifications.Where(n => n.TargetType == type && n.TargetId == removeId);
        db.NotificationReads.RemoveRange(db.NotificationReads.Where(r => notifications.Any(n => n.Id == r.NotificationId)));
        db.Notifications.RemoveRange(notifications);
        var now = DateTime.UtcNow;
        AuditEntry Trace(Record r, string text) => new()
        {
            EntityType = type, EntityId = r.Id, Reference = r.Reference, Action = "Merge", NewValue = text,
            Author = author, AuthorDisplayName = authorDisplay, At = now
        };
        db.AuditEntries.Add(Trace(keep, $"{remove.Reference} “{remove.Title}” merged here: {moved} link(s), {comments.Count} comment(s) carried over."));
        db.AuditEntries.Add(Trace(remove, $"Merged into {keep.Reference}, then deleted."));
        db.Remove(remove);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(null, moved, comments.Count);
    }
}

using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.ChangeEnablement;
using SAloha.Api.Modules.ComplianceAssessment;
using SAloha.Api.Modules.ContinualImprovement;
using SAloha.Api.Modules.IncidentManagement;
using SAloha.Api.Modules.KnowledgeManagement;
using SAloha.Api.Modules.ProblemManagement;
using SAloha.Api.Modules.ServiceConfigurationManagement;
using SAloha.Api.Modules.ServiceLevelManagement;
using SAloha.Api.Modules.ServiceRequestManagement;

namespace SAloha.Api.Core.Audit;

/// <summary>
/// Audit log (SOC-20) kept at each EF save: creations, fields changed (old and new value),
/// transitions, deletions, links and relationships. The lines are written once the save has
/// succeeded (the identifier of a creation is only known afterwards).
/// </summary>
public class AuditInterceptor(IHttpContextAccessor http, ILogger<AuditInterceptor> logger) : SaveChangesInterceptor
{
    /// <summary>HttpContext.Items key: reason of a transition forced by an Admin.</summary>
    public const string ForcedReasonKey = "audit.forced-reason";
    /// <summary>HttpContext.Items key: reason of the request's transitions, without forcing (CI merge, CMA-05).</summary>
    public const string ReasonKey = "audit.reason";
    private const int MaxValue = 2000;

    /// <summary>Pending line; <c>Entity</c> gives the identifier of a creation after the save.</summary>
    private sealed record Draft(string Type, object? Entity, int? Id, string? Reference, string Action, string? Field,
        string? Old, string? New, string? Reason, (string Type, int Id)? Other = null);

    private readonly ConditionalWeakTable<DbContext, List<Draft>> _pending = new();

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData e, InterceptionResult<int> result, CancellationToken ct = default)
    {
        Collect(e.Context);
        return base.SavingChangesAsync(e, result, ct);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData e, InterceptionResult<int> result)
    {
        Collect(e.Context);
        return base.SavingChanges(e, result);
    }

    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData e, int result, CancellationToken ct = default)
    {
        await FlushAsync(e.Context, ct);
        return await base.SavedChangesAsync(e, result, ct);
    }

    public override int SavedChanges(SaveChangesCompletedEventData e, int result)
    {
        FlushAsync(e.Context, CancellationToken.None).GetAwaiter().GetResult();
        return base.SavedChanges(e, result);
    }

    /// <summary>Type of a record in links and the log (incident, change…), or null.</summary>
    private static string? TypeOf(object entity) => entity switch
    {
        Problem => "problem",
        Incident => "incident",
        ServiceRequest => "request",
        Change => "change",
        ConfigurationItem => "ci",
        ItService => "service",
        ServiceLevelAgreement => "agreement",
        KnowledgeArticle => "article",
        Improvement => "improvement",
        Assessment => "assessment",
        Modules.RegulatoryNotifications.RegulatoryNotification => "notification",
        _ => null
    };

    private void Collect(DbContext? context)
    {
        if (context is null) return;
        var reason = http.HttpContext?.Items[ForcedReasonKey] as string;
        var motive = http.HttpContext?.Items[ReasonKey] as string;
        var drafts = new List<Draft>();
        foreach (var entry in context.ChangeTracker.Entries()
                     .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            switch (entry.Entity)
            {
                case ItemLink l:
                    var linkAction = entry.State == EntityState.Deleted ? AuditEntry.LinkRemoved
                        : entry.State == EntityState.Added ? AuditEntry.LinkAdded : null;
                    if (linkAction is null) break;
                    drafts.Add(new Draft(l.FromType, null, l.FromId, null, linkAction, null, null, null, null, (l.ToType, l.ToId)));
                    drafts.Add(new Draft(l.ToType, null, l.ToId, null, linkAction, null, null, null, null, (l.FromType, l.FromId)));
                    break;
                case CiRelationship r:
                    var relAction = entry.State == EntityState.Deleted ? AuditEntry.LinkRemoved
                        : entry.State == EntityState.Added ? AuditEntry.LinkAdded : null;
                    if (relAction is null) break;
                    drafts.Add(new Draft("ci", null, r.SourceId, null, relAction, r.Type, null, null, null, ("ci", r.TargetId)));
                    break;
                case CorrectiveAction a:
                    drafts.AddRange(Child(entry, "problem", a.ProblemId, $"action “{Cut(a.Title, 60)}”"));
                    break;
                case RcaAnalysis an:
                    drafts.AddRange(Child(entry, "problem", an.ProblemId, $"analyse {an.Method}"));
                    break;
                case Perimeter p:
                    drafts.AddRange(OwnPerimeter(entry, p));
                    break;
                case PerimeterAssignment pa:
                    drafts.AddRange(Child(entry, "perimeter", pa.PerimeterId,
                        Cut($"assignment {pa.Role} of {pa.PrincipalDisplayName} ({(pa.PrincipalType == "Group" ? "group" : "user")})", 100)));
                    break;
                default:
                    var type = TypeOf(entry.Entity);
                    if (type is not null) drafts.AddRange(Own(entry, type, reason, motive));
                    break;
            }
        }
        drafts.AddRange(Raci(context));
        if (drafts.Count > 0) _pending.AddOrUpdate(context, drafts);
    }

    /// <summary>
    /// RACI assignments of an action (SOC-20, R5): a single line on the problem, RACI before and
    /// after. Changing an action replaces all its assignments: tracing each line removed then
    /// created again would drown the history, and a RACI sent back identical is not a change. The
    /// creation and deletion of the action are already traced.
    /// </summary>
    private static IEnumerable<Draft> Raci(DbContext context)
    {
        var entries = context.ChangeTracker.Entries<RaciAssignment>().ToList();
        var touched = entries.Where(e => e.State is EntityState.Added or EntityState.Deleted or EntityState.Modified)
            .Select(ActionId).Distinct().ToList();
        foreach (var actionId in touched)
        {
            var action = context.ChangeTracker.Entries<CorrectiveAction>().FirstOrDefault(x => x.Entity.Id == actionId);
            if (action is null || action.State is EntityState.Added or EntityState.Deleted) continue;
            var mine = entries.Where(e => ActionId(e) == actionId).ToList();
            var before = Describe(mine.Where(e => e.State != EntityState.Added).Select(e => e.OriginalValues.ToObject() as RaciAssignment));
            var after = Describe(mine.Where(e => e.State != EntityState.Deleted).Select(e => e.Entity));
            if (before == after) continue;
            yield return new Draft("problem", null, action.Entity.ProblemId, null, AuditEntry.Modification,
                Cut($"action “{Cut(action.Entity.Title, 60)}” · RACI", 100), before, after, null);
        }
    }

    private static int ActionId(EntityEntry<RaciAssignment> e) =>
        e.State == EntityState.Deleted ? (int)e.Property(x => x.CorrectiveActionId).OriginalValue
            : e.Entity.Action?.Id is int id and > 0 ? id : e.Entity.CorrectiveActionId;

    /// <summary>"R Fara Rasoa, A Lova Rabe, I Support N2 (group)", in the order R, A, C, I.</summary>
    private static string? Describe(IEnumerable<RaciAssignment?> raci)
    {
        var text = string.Join(", ", raci.OfType<RaciAssignment>()
            .OrderBy(r => "RACI".IndexOf(r.Role, StringComparison.Ordinal)).ThenBy(r => r.AssigneeDisplayName, StringComparer.Ordinal)
            .ThenBy(r => r.AssigneeId, StringComparer.Ordinal)
            .Select(r => $"{r.Role} {(string.IsNullOrEmpty(r.AssigneeDisplayName) ? r.AssigneeId : r.AssigneeDisplayName)}"
                         + (r.AssigneeType == "Group" ? " (group)" : "")));
        return text.Length == 0 ? null : Cut(text, MaxValue);
    }

    /// <summary>Record of a practice: creation, deletion, transition, fields changed.</summary>
    private static IEnumerable<Draft> Own(EntityEntry entry, string type, string? forcedReason, string? motive)
    {
        var reference = entry.Property("Reference").CurrentValue as string;
        var id = entry.State == EntityState.Added ? (int?)null : (int)entry.Property("Id").CurrentValue!;
        if (entry.State == EntityState.Added)
        {
            yield return new Draft(type, entry.Entity, null, null, AuditEntry.Creation, null, null,
                entry.Property("Status").CurrentValue as string, null);
            yield break;
        }
        if (entry.State == EntityState.Deleted)
        {
            yield return new Draft(type, null, id, reference, AuditEntry.Deletion, null,
                entry.Property("Status").OriginalValue as string, null, null);
            yield break;
        }
        foreach (var (name, old, now) in Changes(entry))
            yield return name == "status"
                ? new Draft(type, null, id, reference, forcedReason is null ? AuditEntry.Transition : AuditEntry.ForcedTransition,
                    name, old, now, forcedReason ?? motive)
                : new Draft(type, null, id, reference, AuditEntry.Modification, name, old, now, null);
    }

    /// <summary>
    /// Perimeter (PER-11): creation, renaming, description, soft deletion and restoration,
    /// permanent deletion; the "reference" is its name.
    /// </summary>
    private static IEnumerable<Draft> OwnPerimeter(EntityEntry entry, Perimeter p)
    {
        if (entry.State == EntityState.Added)
        {
            yield return new Draft("perimeter", p, null, p.Name, AuditEntry.Creation, null, null, null, null);
            yield break;
        }
        if (entry.State == EntityState.Deleted)
        {
            yield return new Draft("perimeter", null, p.Id, p.Name, AuditEntry.Deletion, "permanent", null, null, null);
            yield break;
        }
        var deleted = entry.Property(nameof(Perimeter.DeletedAt));
        if (deleted.IsModified && (deleted.OriginalValue is null) != (deleted.CurrentValue is null))
            yield return deleted.CurrentValue is null
                ? new Draft("perimeter", null, p.Id, p.Name, AuditEntry.Modification, "restoration", null, null, null)
                : new Draft("perimeter", null, p.Id, p.Name, AuditEntry.Deletion, "soft", null, null, null);
        foreach (var (name, old, now) in Changes(entry))
            yield return new Draft("perimeter", null, p.Id, p.Name, AuditEntry.Modification, name, old, now, null);
    }

    /// <summary>Element attached to a record (action, analysis): traced on the parent record.</summary>
    private static IEnumerable<Draft> Child(EntityEntry entry, string type, int parentId, string subject)
    {
        if (entry.State == EntityState.Added)
            yield return new Draft(type, null, parentId, null, AuditEntry.Creation, subject, null, null, null);
        else if (entry.State == EntityState.Deleted)
            yield return new Draft(type, null, parentId, null, AuditEntry.Deletion, subject, null, null, null);
        else
            foreach (var (name, old, now) in Changes(entry))
                yield return new Draft(type, null, parentId, null, AuditEntry.Modification, Cut($"{subject} · {name}", 100),
                    old, now, null);
    }

    /// <summary>
    /// Fields actually changed, excluding technical fields and automatic effects (*At timestamps,
    /// *By authors, *Id identifiers, technical owner).
    /// </summary>
    private static IEnumerable<(string Name, string? Old, string? New)> Changes(EntityEntry entry)
    {
        foreach (var p in entry.Properties.Where(p => p.IsModified))
        {
            var name = p.Metadata.Name;
            // PER-07: the change of perimeter is traced, unlike the other identifiers.
            if (name is "Reference" or "DataJson" or "OwnerType" || name.EndsWith("At") || name.EndsWith("By")
                || (name.EndsWith("Id") && name != "PerimeterId") || name.EndsWith("ByDisplayName")) continue;
            var (old, now) = (Format(p.OriginalValue), Format(p.CurrentValue));
            if (old == now) continue;
            yield return (char.ToLowerInvariant(name[0]) + name[1..], old, now);
        }
    }

    private static string? Format(object? value) => value switch
    {
        null => null,
        DateTime d => d.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture),
        bool b => b ? "yes" : "no",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => string.IsNullOrEmpty(value.ToString()) ? null : Cut(value.ToString()!, MaxValue)
    };

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

    private async Task FlushAsync(DbContext? context, CancellationToken ct)
    {
        if (context is not AppDbContext db || !_pending.TryGetValue(context, out var drafts)) return;
        _pending.Remove(context);
        try
        {
            var user = http.HttpContext?.User;
            var author = user?.Identity?.Name ?? "system";
            var authorDisplay = user?.FindFirst("displayName")?.Value ?? author;

            var resolved = drafts.Select(d => d with
            {
                Id = d.Id ?? (int?)context.Entry(d.Entity!).Property("Id").CurrentValue,
                Reference = d.Reference ?? (d.Entity is null ? null : context.Entry(d.Entity).Property("Reference").CurrentValue as string)
            }).ToList();
            // Missing references (parent of an action, ends of a link): read from the database.
            var wanted = resolved.Where(d => d.Reference is null).Select(d => (d.Type, d.Id!.Value))
                .Concat(resolved.Where(d => d.Other is not null).Select(d => d.Other!.Value)).Distinct().ToList();
            var refs = new Dictionary<(string, int), string>();
            foreach (var group in wanted.GroupBy(w => w.Item1))
            {
                var kind = ItemLinks.ByType(group.Key);
                if (kind is null) continue;
                var ids = group.Select(g => g.Item2).ToList();
                foreach (var t in await kind.Query(db).Where(t => ids.Contains(t.Id)).ToListAsync(ct))
                    refs[(group.Key, t.Id)] = t.Reference;
            }

            db.AuditEntries.AddRange(resolved.Select(d =>
            {
                var other = d.Other is null ? null : refs.GetValueOrDefault(d.Other.Value, $"{d.Other.Value.Type} #{d.Other.Value.Id}");
                var removed = d.Action == AuditEntry.LinkRemoved;
                return new AuditEntry
                {
                    EntityType = d.Type, EntityId = d.Id!.Value,
                    Reference = d.Reference ?? refs.GetValueOrDefault((d.Type, d.Id.Value), ""),
                    Action = d.Action, Field = d.Field,
                    OldValue = removed ? other : d.Old, NewValue = removed ? d.New : other ?? d.New,
                    Reason = d.Reason, Author = author, AuthorDisplayName = authorDisplay, Origin = AuditOrigin.Current
                };
            }));
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The business save is already done: a failure of the log is reported, not propagated.
            logger.LogError(ex, "Audit log: write failed.");
        }
    }
}

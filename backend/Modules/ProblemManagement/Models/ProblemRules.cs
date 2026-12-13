using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ProblemManagement;

/// <summary>Closed values (PRB-02) and RACI rules (PRB-17) of the Problems module.</summary>
public static class ProblemRules
{
    public static readonly string[] ClosureCodes = ["Fixed", "Known error accepted", "Duplicate", "Not pursued"];
    public static readonly string[] ActionStatuses = ["To do", "In progress", "Done", "Cancelled"];
    public static readonly string[] OpenActionStatuses = ["To do", "In progress"];
    public static readonly string[] Methods = ["FIVE_WHYS", "ISHIKAWA", "FTA"];
    public static readonly string[] RaciRoles = ["R", "A", "C", "I"];
    public static readonly string[] AssigneeTypes = ["User", "Group"];

    /// <summary>PRB-32: days without activity after which an open problem comes up to the managers.</summary>
    public const int IdleDays = 30;

    /// <summary>
    /// PRB-32: last activity of each open problem (neither Resolved nor Closed) — update of the
    /// problem, analysis, action created or done, comment, audit log line —, for those
    /// without any for <see cref="IdleDays"/> days.
    /// </summary>
    public static async Task<List<(Problem Problem, DateTime LastActivity)>> IdleAsync(AppDbContext db, DateTime now, Func<int, bool> inScope)
    {
        var limit = now.AddDays(-IdleDays);
        var candidates = (await db.Problems.AsNoTracking()
            .Where(p => p.Status != "Resolved" && p.Status != "Closed" && p.UpdatedAt < limit).ToListAsync()).Where(p => inScope(p.PerimeterId)).ToList();
        if (candidates.Count == 0) return [];
        var ids = candidates.Select(p => p.Id).ToList();
        var dates = new List<(int Id, DateTime At)>();
        dates.AddRange((await db.Analyses.AsNoTracking().Where(a => ids.Contains(a.ProblemId)).Select(a => new { a.ProblemId, a.UpdatedAt }).ToListAsync())
            .Select(a => (a.ProblemId, a.UpdatedAt)));
        dates.AddRange((await db.Actions.AsNoTracking().Where(a => ids.Contains(a.ProblemId)).Select(a => new { a.ProblemId, a.CreatedAt, a.CompletedAt }).ToListAsync())
            .Select(a => (a.ProblemId, a.CompletedAt ?? a.CreatedAt)));
        dates.AddRange((await db.Comments.AsNoTracking().Where(c => c.TargetType == "problem" && ids.Contains(c.TargetId)).Select(c => new { c.TargetId, c.CreatedAt }).ToListAsync())
            .Select(c => (c.TargetId, c.CreatedAt)));
        dates.AddRange((await db.AuditEntries.AsNoTracking().Where(a => a.EntityType == "problem" && ids.Contains(a.EntityId)).GroupBy(a => a.EntityId)
                .Select(g => new { Id = g.Key, At = g.Max(a => a.At) }).ToListAsync())
            .Select(a => (a.Id, a.At)));
        var latest = dates.GroupBy(d => d.Id).ToDictionary(g => g.Key, g => g.Max(d => d.At));
        return candidates.Select(p => (p, Last: latest.TryGetValue(p.Id, out var at) && at > p.UpdatedAt ? at : p.UpdatedAt))
            .Where(x => x.Last < limit).OrderBy(x => x.Last).ToList();
    }

    /// <summary>
    /// Closure codes allowed according to the status of origin (PRB-13): Fixed from
    /// Resolved, Known error accepted from Known error, Duplicate or Not pursued
    /// from New. A forced transition from elsewhere accepts every code.
    /// </summary>
    public static string[] ClosureCodesFrom(string from) => from switch
    {
        "Resolved" => ["Fixed"],
        "Known error" => ["Known error accepted"],
        "New" => ["Duplicate", "Not pursued"],
        _ => ClosureCodes
    };

    /// <summary>RACI matrix of an action, at creation as on update (PRB-17).</summary>
    public static string? CheckRaci(IReadOnlyCollection<RaciDto> raci)
    {
        foreach (var r in raci)
        {
            var error = Allowed.Check("RACI role", r.Role, RaciRoles)
                        ?? Allowed.Check("Assignment type", r.AssigneeType, AssigneeTypes);
            if (error is not null) return error;
        }
        if (!raci.Any(r => r.Role == "R")) return "Each action must have at least one Responsible (R).";
        if (raci.Count(r => r.Role == "A") != 1) return "Each action must have exactly one Approver (A).";
        return null;
    }
}

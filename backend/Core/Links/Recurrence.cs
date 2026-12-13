using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Notifications;
using SAloha.Api.Modules.ContinualImprovement;
using SAloha.Api.Modules.ProblemManagement;

namespace SAloha.Api.Core.Links;

/// <summary>
/// PRB-23 and CSI-20: a Resolved or Closed problem that receives a new linked incident is a **recurrence after a
/// fix**. The managers of the perimeter are alerted, and an improvement is proposed (source "Problem", linked to the
/// problem), unless an open improvement is already linked to it. Lives in the base of links: the Problems and
/// Improvement modules do not call each other.
/// </summary>
public static class Recurrence
{
    public static async Task OnLinkAsync(AppDbContext db, Notifier notify, ItemLink link, string actor, string actorDisplay)
    {
        var (problemId, incidentId) = link switch
        {
            { FromType: "problem", ToType: "incident" } => (link.FromId, link.ToId),
            { FromType: "incident", ToType: "problem" } => (link.ToId, link.FromId),
            _ => (0, 0)
        };
        if (problemId == 0) return;
        var problem = await db.Problems.AsNoTracking().FirstOrDefaultAsync(p => p.Id == problemId);
        if (problem is null || problem.Status is not ("Resolved" or "Closed")) return;
        var incident = await db.Incidents.AsNoTracking().Where(i => i.Id == incidentId).Select(i => i.Reference).FirstAsync();

        notify.ToManagers(problem, "problem", $"Recurrence after fix: {incident}");

        // An open improvement already linked to the problem is enough.
        var linked = await db.ItemLinks.Where(l => (l.FromType == "problem" && l.FromId == problemId && l.ToType == "improvement")
                                                   || (l.ToType == "problem" && l.ToId == problemId && l.FromType == "improvement"))
            .Select(l => l.FromType == "improvement" ? l.FromId : l.ToId).ToListAsync();
        if (await db.Improvements.AnyAsync(i => linked.Contains(i.Id) && !Improvement.Done.Contains(i.Status)))
        {
            await notify.SaveAsync();
            return;
        }

        var title = $"Recurrence of {problem.Reference}: {problem.Title}";
        var improvement = await References.CreateAsync(db, "AMI", () => new Improvement
        {
            Title = title.Length > 200 ? title[..200] : title,
            Description = $"Problem {problem.Reference}, {problem.Status.ToLower()}, received a new linked incident ({incident}): "
                          + "the fix does not hold, or the cause is broader. Proposed automatically (CSI-20).",
            Status = "Proposed", Step = 2, Priority = "Medium", Source = "Problem", PerimeterId = problem.PerimeterId,
            CreatedBy = actor, CreatedByDisplayName = actorDisplay
        });
        db.ItemLinks.Add(new ItemLink { FromType = "improvement", FromId = improvement.Id, ToType = "problem", ToId = problemId, CreatedBy = actor });
        await db.SaveChangesAsync();
        notify.ToManagers(improvement, "improvement", "Improvement proposed");
        await notify.SaveAsync();
    }
}

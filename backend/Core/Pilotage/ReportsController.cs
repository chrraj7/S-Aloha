using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;
using Tafarina.Api.Modules.IncidentManagement;

namespace Tafarina.Api.Core.Pilotage;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = "User")]
public class ReportsController(AppDbContext db, PerimeterAccess access, Tafarina.Api.Core.Organisation.OrganisationClock clock) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] int? perimeter)
    {
        var scope = await ReportScope.ForAsync(access, perimeter);   // PER-09
        var today = clock.Today; // en retard à partir du lendemain de l'échéance (M6), jour de l'organisation (ORG-12)
        var problems = await scope.In(db.Problems.AsNoTracking()).ToListAsync();
        var problemIds = problems.Select(p => p.Id).ToList();
        var actions = await db.Actions.AsNoTracking().Include(a => a.Raci).Where(a => problemIds.Contains(a.ProblemId)).ToListAsync();

        var closed = problems.Where(p => p.ClosedAt != null).ToList();
        double? mttrDays = closed.Count > 0
            ? Math.Round(closed.Average(p => (p.ClosedAt!.Value - p.CreatedAt).TotalDays), 1)
            : null;

        var resolved = await scope.In(db.Incidents.AsNoTracking()).Where(i => i.ResolvedAt != null)
            .Select(i => new { i.CreatedAt, i.ResolvedAt }).ToListAsync();
        double? incidentMttrHours = resolved.Count > 0
            ? Math.Round(resolved.Average(i => (i.ResolvedAt!.Value - i.CreatedAt).TotalHours), 1)
            : null;
        var outcomes = await scope.In(db.Changes.AsNoTracking()).Where(c => c.Outcome != null)
            .Select(c => c.Outcome).ToListAsync();
        double? changeSuccessRate = outcomes.Count > 0
            ? Math.Round(100.0 * outcomes.Count(o => o == "Réussi") / outcomes.Count)
            : null;

        // Volumétrie par processus, dans l'ordre du cycle de vie du service.
        var processes = new[]
        {
            await Breakdown(scope.In(db.Incidents.AsNoTracking()), "Incidents"),
            await Breakdown(scope.In(db.ServiceRequests.AsNoTracking()), "Demandes"),
            await Breakdown(scope.In(db.Changes.AsNoTracking()), "Changements"),
            await Breakdown(scope.In(db.ConfigurationItems.AsNoTracking()), "Configuration"),
            await Breakdown(scope.In(db.Agreements.AsNoTracking()), "Niveaux de service (SLA)"),
            await Breakdown(scope.In(db.KnowledgeArticles.AsNoTracking()), "Connaissances"),
            await Breakdown(scope.In(db.Improvements.AsNoTracking()), "Amélioration continue"),
        };

        return Ok(new
        {
            IncidentMttrHours = incidentMttrHours,
            ChangeSuccessRate = changeSuccessRate,
            MajorIncidentsOpen = await scope.In(db.Incidents.AsNoTracking()).CountAsync(i => i.IsMajor && !Incident.Done.Contains(i.Status)),
            Processes = processes,
            ProblemsByStatus = problems.GroupBy(p => p.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() }),
            ProblemsByPriority = problems.GroupBy(p => p.Priority).OrderBy(g => g.Key)
                .Select(g => new { Priority = g.Key, Count = g.Count() }),
            ProblemsByCategory = problems.GroupBy(p => p.Category)
                .Select(g => new { Category = g.Key, Count = g.Count() }),
            ActionsByStatus = actions.GroupBy(a => a.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() }),
            OverdueActions = actions
                .Where(a => a.Status != "Terminée" && a.Status != "Annulée"
                            && a.DueDate != null && a.DueDate < today)
                .Select(a => new
                {
                    a.Id, a.Title, a.DueDate,
                    Responsibles = a.Raci.Where(r => r.Role == "R").Select(r => r.AssigneeDisplayName)
                }),
            MttrDays = mttrDays,
            OpenProblems = problems.Count(p => p.Status != "Clos"),
            KnownErrors = problems.Count(p => p.Status == "Erreur connue"),
            TotalProblems = problems.Count,
            TotalActions = actions.Count,
            TotalAnalyses = await db.Analyses.CountAsync(a => problemIds.Contains(a.ProblemId)),
            Contributors = problems.Select(p => p.CreatedBy).Distinct().Count(),
            LastActivity = problems.Count > 0 ? problems.Max(p => p.UpdatedAt) : (DateTime?)null
        });
    }

    private static async Task<object> Breakdown<T>(IQueryable<T> set, string label) where T : Record
    {
        var byStatus = await set.GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
        return new { Process = label, Total = byStatus.Sum(s => s.Count), ByStatus = byStatus };
    }
}

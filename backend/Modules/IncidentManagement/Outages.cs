using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;
using SAloha.Api.Core.Notifications;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.IncidentManagement;

/// <summary>
/// TRI-07: probable outage flagged by assisted triage. The group is computed in the <c>features</c>
/// container (TRI-05, TRI-06); the API keeps it, checks its rules (a single perimeter, open
/// incidents), notifies the managers when it forms, once, and serves the banner of the records.
/// </summary>
public class ProbableOutage : IHasPerimeter
{
    public const int MinMembers = 2;
    /// <summary>Link between the incidents of the group: same service, same linked CI, or close meaning.</summary>
    public static readonly string[] Bases = ["service", "ci", "meaning"];

    public int Id { get; set; }
    [MaxLength(40)] public string Feature { get; set; } = FeatureCatalog.AssistedTriage;
    public int PerimeterId { get; set; }
    [MaxLength(10)] public string Basis { get; set; } = "service";
    public int? ServiceId { get; set; }
    [MaxLength(500)] public string Reasons { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    /// <summary>The group has broken up (fewer than two open incidents); null while it lasts.</summary>
    public DateTime? ClosedAt { get; set; }
    public List<ProbableOutageMember> Members { get; set; } = [];
}

public class ProbableOutageMember
{
    public int OutageId { get; set; }
    public int IncidentId { get; set; }
}

/// <summary>Group as the container sees it: its members, what links them; <c>Closed</c>: it has broken up.</summary>
public record OutageInput(string? Feature, int[]? Members, string? Basis, int? ServiceId, string? Reasons, bool Closed = false);

/// <summary>
/// TRI-07: second write allowed to the container, after the proposals (OPT-14, decision of 2026-11-23).
/// The group is identified by its members: a report that shares an incident with an open group updates it
/// (two groups that meet become one); otherwise it forms one, and only then are the managers of the
/// perimeter notified. Incidents that are no longer open are set aside; below two open incidents, or on
/// <c>closed</c>, the group closes.
/// </summary>
[ApiController]
[Route("internal/outages")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
[InternalFeature(FeatureCatalog.AssistedTriage)]
public class InternalOutagesController(AppDbContext db, Notifier notify) : ControllerBase
{
    public const int MaxMembers = 200;
    /// <summary>TRI-05: open in the sense of correlation (New, In progress, On hold).</summary>
    public static readonly string[] Open = ["New", "In progress", "On hold"];

    [HttpPost]
    public async Task<IActionResult> Signal(OutageInput input)
    {
        if (input.Feature != FeatureCatalog.AssistedTriage) return BadRequest(new { message = "Only assisted triage flags a probable outage." });
        var ids = (input.Members ?? []).Distinct().ToList();
        if (ids.Count == 0 || ids.Count > MaxMembers) return BadRequest(new { message = $"From 1 to {MaxMembers} incidents." });
        if (!input.Closed && !ProbableOutage.Bases.Contains(input.Basis))
            return BadRequest(new { message = $"Unknown link: “{input.Basis}”. Values: {string.Join(", ", ProbableOutage.Bases)}." });
        var reasons = input.Reasons?.Trim() ?? "";
        if (reasons.Length > 500) return BadRequest(new { message = "Reason: 500 characters at most." });

        var incidents = await db.Incidents.AsNoTracking().Where(i => ids.Contains(i.Id))
            .Select(i => new { i.Id, i.PerimeterId, i.Status, i.CreatedAt, i.Reference, i.Title }).ToListAsync();
        // TRI-11: a probable outage never groups two perimeters.
        if (incidents.Select(i => i.PerimeterId).Distinct().Count() > 1)
            return BadRequest(new { message = "A probable outage never spans two perimeters." });
        var open = incidents.Where(i => Open.Contains(i.Status)).OrderBy(i => i.CreatedAt).ThenBy(i => i.Id).ToList();
        var known = await db.ProbableOutages.Include(o => o.Members)
            .Where(o => o.ClosedAt == null && o.Members.Any(m => ids.Contains(m.IncidentId))).OrderBy(o => o.Id).ToListAsync();

        if (input.Closed || open.Count < ProbableOutage.MinMembers)
        {
            foreach (var o in known) o.ClosedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Ok(new { Id = known.FirstOrDefault()?.Id, Closed = true });
        }

        var outage = known.FirstOrDefault();
        var created = outage is null;
        if (outage is null)
        {
            outage = new ProbableOutage { PerimeterId = open[0].PerimeterId };
            db.ProbableOutages.Add(outage);
        }
        // Two groups that meet: the oldest keeps the group, the others close.
        foreach (var other in known.Skip(1)) other.ClosedAt = DateTime.UtcNow;
        outage.Basis = input.Basis!;
        outage.ServiceId = input.Basis == "service" ? input.ServiceId : null;
        outage.Reasons = reasons;
        outage.UpdatedAt = DateTime.UtcNow;
        outage.Members.RemoveAll(m => !open.Any(i => i.Id == m.IncidentId));
        foreach (var i in open.Where(i => outage.Members.All(m => m.IncidentId != i.Id)))
            outage.Members.Add(new ProbableOutageMember { IncidentId = i.Id });

        if (created)
        {
            // TRI-07: when the group forms, a single notification, on the oldest incident.
            var anchor = await db.Incidents.AsNoTracking().FirstAsync(i => i.Id == open[0].Id);
            notify.AsSystem = true;
            notify.ToManagers(anchor, "incident", $"Probable outage: {(reasons == "" ? $"{open.Count} open incidents" : reasons)}");
        }
        await db.SaveChangesAsync();
        if (created) await notify.SaveAsync();
        return created ? StatusCode(StatusCodes.Status201Created, new { outage.Id, Created = true }) : Ok(new { outage.Id, Created = false });
    }
}

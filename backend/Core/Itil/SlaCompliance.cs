using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Notifications;
using SAloha.Api.Modules.ContinualImprovement;
using SAloha.Api.Modules.ServiceLevelManagement;

namespace SAloha.Api.Core.Itil;

/// <summary>
/// SLM-20: measured compliance of an SLA, per month (UTC). Counts the incidents of the service created during the
/// validity of the agreement and given a due date (INC-21, in service hours and excluding holds, INC-22). Each one
/// counts once: in the month of its resolution (on time or not); still open, in the month where its due date passed
/// (late). Incidents do not carry a customer: an SLA measures its whole service. SLM-23: a finished month below the
/// target (<see cref="ServiceLevelAgreement.ComplianceTarget"/>) alerts the managers and proposes a linked
/// improvement (CSI-20). Lives in the base: Service levels, Incidents and Improvement do not call each other.
/// </summary>
public static class SlaCompliance
{
    public record Measure(int Total, int OnTime, double? Percent);
    public record Month(string Period, int Total, int OnTime, double? Percent, decimal? Target, bool? Met,
        IReadOnlyList<PriorityMeasure> ByPriority, Availability? Availability = null);
    /// <summary>SLM-21: measured availability of the month, in service hours.</summary>
    public record Availability(double ServiceHours, double DowntimeHours, double? Percent, decimal? Target, bool? Met, int MajorIncidents);
    public record PriorityMeasure(string Priority, int Total, int OnTime, double? Percent);

    private static double? Percent(int onTime, int total) => total == 0 ? null : Math.Round(onTime * 100.0 / total, 1);

    public static async Task<Month> MonthAsync(AppDbContext db, ServiceLevelAgreement sla, DateTime monthStart, DateTime now)
    {
        var start = new DateTime(monthStart.Year, monthStart.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);
        var cutoff = end < now ? end : now;
        var from = sla.ValidFrom ?? DateTime.MinValue;
        var rows = await db.Incidents.AsNoTracking()
            .Where(i => i.ServiceId == sla.ServiceId && i.ResolutionDueAt != null && i.CreatedAt >= from
                        && ((i.ResolvedAt != null && i.ResolvedAt >= start && i.ResolvedAt < end)
                            || (i.ResolvedAt == null && i.ResolutionDueAt >= start && i.ResolutionDueAt < cutoff)))
            .Select(i => new { i.Priority, OnTime = i.ResolvedAt != null && i.ResolvedAt <= i.ResolutionDueAt })
            .ToListAsync();
        var availability = await AvailabilityAsync(db, sla, start, cutoff);
        var onTime = rows.Count(r => r.OnTime);
        var percent = Percent(onTime, rows.Count);
        var target = sla.ComplianceTarget;
        return new Month(start.ToString("yyyy-MM"), rows.Count, onTime, percent, target,
            percent is null || target is null ? null : (decimal)percent.Value >= target.Value,
            rows.GroupBy(r => r.Priority).OrderBy(g => g.Key)
                .Select(g => new PriorityMeasure(g.Key, g.Count(), g.Count(r => r.OnTime), Percent(g.Count(r => r.OnTime), g.Count()))).ToList(),
            availability);
    }

    /// <summary>
    /// SLM-21: 100 % minus the cumulated duration of the service's major incidents (creation → resolution, or until now
    /// if they are open), counted in service hours and related to the service hours of the month (until now for the
    /// current month). Simultaneous major incidents only count once.
    /// </summary>
    public static async Task<Availability?> AvailabilityAsync(AppDbContext db, ServiceLevelAgreement sla, DateTime start, DateTime cutoff)
    {
        if (cutoff <= start) return null;
        var calendar = await Modules.IncidentManagement.IncidentSla.CalendarAsync(db, sla.ServiceId);
        var serviceHours = calendar.Between(start, cutoff).TotalHours;
        var spans = (await db.Incidents.AsNoTracking()
                .Where(i => i.ServiceId == sla.ServiceId && i.IsMajor && i.CreatedAt < cutoff && (i.ResolvedAt == null || i.ResolvedAt > start))
                .Select(i => new { i.CreatedAt, i.ResolvedAt }).ToListAsync())
            .Select(i => (From: i.CreatedAt < start ? start : i.CreatedAt, To: i.ResolvedAt is { } r && r < cutoff ? r : cutoff))
            .OrderBy(s => s.From).ToList();
        var merged = new List<(DateTime From, DateTime To)>();
        foreach (var s in spans)
            if (merged.Count > 0 && s.From <= merged[^1].To) merged[^1] = (merged[^1].From, s.To > merged[^1].To ? s.To : merged[^1].To);
            else merged.Add(s);
        var down = merged.Sum(s => calendar.Between(s.From, s.To).TotalHours);
        double? percent = serviceHours <= 0 ? null : Math.Round(Math.Max(0, 100 - down * 100 / serviceHours), 2);
        var target = sla.AvailabilityTarget;
        return new Availability(Math.Round(serviceHours, 1), Math.Round(down, 2), percent, target,
            percent is null || target is null ? null : (decimal)percent.Value >= target.Value, spans.Count);
    }

    /// <summary>
    /// SLM-23, CSI-20: at the periodic reading, the previous month of each Active SLA given a target is assessed once;
    /// below the target, managers alerted and a Proposed improvement (source "SLA") linked to the SLA. Returns the
    /// number of alerts.
    /// </summary>
    public static async Task<int> AlertAsync(AppDbContext db, Notifier notify, DateTime now, Func<string, int, string, bool> fresh)
    {
        var count = 0;
        var previous = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-1);
        foreach (var sla in await db.Agreements.AsNoTracking()
                     .Where(a => a.Status == "Active" && (a.ComplianceTarget != null || a.AvailabilityTarget != null)).ToListAsync())
        {
            if (sla.ValidFrom is { } vf && vf >= previous.AddMonths(1)) continue;   // agreement not yet active that month
            var m = await MonthAsync(db, sla, previous, now);
            if (m.Met is false)
                count += await RaiseAsync(db, notify, fresh, sla, $"SLA below target ({m.Period}: {m.Percent:0.#}% for {sla.ComplianceTarget:0.#}%)",
                    $"{sla.Reference} below target in {m.Period}: {sla.Title}",
                    $"SLA {sla.Reference} met {m.OnTime} incident(s) out of {m.Total} on time in {m.Period} "
                    + $"({m.Percent:0.#}%), below its target of {sla.ComplianceTarget:0.#}%. Proposed automatically (SLM-23, CSI-20).",
                    $"{m.Percent:0.#}% on time ({m.Period})", $"{sla.ComplianceTarget:0.#}% on time");
            // SLM-21, SLM-23: measured availability below its target.
            if (m.Availability is { Met: false } a)
                count += await RaiseAsync(db, notify, fresh, sla, $"Availability below target ({m.Period}: {a.Percent:0.##}% for {a.Target:0.##}%)",
                    $"{sla.Reference}: availability below target in {m.Period}: {sla.Title}",
                    $"The service of SLA {sla.Reference} was unavailable {a.DowntimeHours:0.##} service hours out of {a.ServiceHours:0.#} in {m.Period} "
                    + $"({a.MajorIncidents} major incident(s)): {a.Percent:0.##}% availability, below the target of {a.Target:0.##}%. Proposed automatically (SLM-21, SLM-23, CSI-20).",
                    $"{a.Percent:0.##}% availability ({m.Period})", $"{a.Target:0.##}% availability");
        }
        return count;
    }

    /// <summary>Alert to the managers and Proposed improvement (source "SLA") linked to the SLA, once per event.</summary>
    private static async Task<int> RaiseAsync(AppDbContext db, Notifier notify, Func<string, int, string, bool> fresh, ServiceLevelAgreement sla,
        string ev, string title, string description, string baseline, string target)
    {
        if (!fresh("agreement", sla.Id, ev)) return 0;
        notify.ToManagers(sla, "agreement", ev);
        var improvement = await References.CreateAsync(db, "AMI", () => new Improvement
        {
            Title = title.Length > 200 ? title[..200] : title, Description = description,
            Status = "Proposed", Step = 2, Priority = "Medium", Source = "SLA", PerimeterId = sla.PerimeterId,
            Baseline = baseline, Target = target, CreatedBy = "system", CreatedByDisplayName = "Operating system"
        });
        db.ItemLinks.Add(new ItemLink { FromType = "improvement", FromId = improvement.Id, ToType = "agreement", ToId = sla.Id, CreatedBy = "system" });
        await db.SaveChangesAsync();
        notify.ToManagers(improvement, "improvement", "Improvement proposed");
        return 1;
    }
}

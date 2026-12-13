using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Itil;

namespace SAloha.Api.Modules.IncidentManagement;

/// <summary>
/// INC-21: resolution due date of an incident (and response due date, SLM-13) = report + resolution time of
/// its priority in the Active SLA of its service.
/// The service is the one from the catalogue (INC-20, `ServiceId`); a label unknown to the catalogue has no
/// SLA. Times in service hours of the service (SLM-14), excluding the time On hold (INC-22). Without an
/// applicable SLA: no due date.
/// </summary>
public static class IncidentSla
{
    public const string None = "No SLA", Breached = "SLA breached", AtRisk = "SLA at risk", Within = "Within SLA",
        Suspended = "SLA suspended", Met = "SLA met", Missed = "SLA missed";

    /// <summary>
    /// INC-24: SLA state of an incident. Open: breached, at risk (less than 25 % of the time
    /// left), within the time, or suspended On hold (INC-22). Resolved: met or not.
    /// </summary>
    public static string State(Incident i, DateTime now)
    {
        if (i.ResolutionDueAt is not { } due) return None;
        if (i.ResolvedAt is { } resolved) return resolved <= due ? Met : Missed;
        if (i.Status == "On hold") return Suspended;
        if (now > due) return Breached;
        var window = (due - i.CreatedAt).TotalMinutes;
        return window > 0 && (due - now).TotalMinutes < window * 0.25 ? AtRisk : Within;
    }

    public static Task<DateTime?> DueAsync(AppDbContext db, Incident e) => DeadlineAsync(db, e, response: false);

    /// <summary>SLM-13: response due date, according to the response times of the same SLA.</summary>
    public static Task<DateTime?> ResponseDueAsync(AppDbContext db, Incident e) => DeadlineAsync(db, e, response: true);

    private static async Task<DateTime?> DeadlineAsync(AppDbContext db, Incident e, bool response)
    {
        if (e.ServiceId is not int serviceId) return null;
        var at = e.CreatedAt;
        var agreements = db.Agreements.AsNoTracking()
            .Where(a => a.Status == "Active" && a.ServiceId == serviceId
                        && (a.ValidFrom == null || a.ValidFrom <= at) && (a.ValidTo == null || a.ValidTo >= at));
        var hours = response
            ? await agreements.Select(a => e.Priority == "P1" ? a.ResponseHoursP1 : e.Priority == "P2" ? a.ResponseHoursP2
                       : e.Priority == "P3" ? a.ResponseHoursP3 : a.ResponseHoursP4)
                .Where(h => h != null).MinAsync(h => (int?)h)
            : await agreements.Select(a => e.Priority == "P1" ? a.ResolutionHoursP1 : e.Priority == "P2" ? a.ResolutionHoursP2
                       : e.Priority == "P3" ? a.ResolutionHoursP3 : a.ResolutionHoursP4)
                .Where(h => h != null).MinAsync(h => (int?)h);
        if (hours is null) return null;
        // INC-22: time counted in service hours (SLM-14), extended by the time spent On hold.
        var calendar = await CalendarAsync(db, serviceId);
        return calendar.Add(at, TimeSpan.FromHours(hours.Value) + TimeSpan.FromMinutes(e.HeldMinutes));
    }

    /// <summary>
    /// SLM-14: service hours of the service; 24 hours a day without a service or calendar. A service without a time
    /// zone counts in the organisation's (ORG-15).
    /// </summary>
    public static async Task<ServiceCalendar> CalendarAsync(AppDbContext db, int? serviceId)
    {
        if (serviceId is null || await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId) is not { } service)
            return ServiceCalendar.AlwaysOpen;
        var zone = string.IsNullOrWhiteSpace(service.TimeZone) ? await Core.Organisation.OrganisationClock.ZoneAsync(db) : TimeZoneInfo.Utc;
        return service.Calendar(zone);
    }

    /// <summary>At start-up: due date of incidents earlier than INC-21 (or whose SLA appeared since).</summary>
    /// <summary>Missing due dates computed; returns the number of incidents updated.</summary>
    public static async Task<int> BackfillAsync(AppDbContext db)
    {
        var pending = await db.Incidents.Where(i => i.ResolutionDueAt == null && i.ServiceId != null).ToListAsync();
        foreach (var i in pending) { i.ResolutionDueAt = await DueAsync(db, i); i.ResponseDueAt = await ResponseDueAsync(db, i); }
        // SLM-13: open incidents not yet taken, whose SLA has received response times.
        var waiting = await db.Incidents.Where(i => i.ResponseDueAt == null && i.FirstResponseAt == null
                                                    && i.ServiceId != null && !Incident.Done.Contains(i.Status)).ToListAsync();
        foreach (var i in waiting.Except(pending)) i.ResponseDueAt = await ResponseDueAsync(db, i);
        if (pending.Count > 0 || waiting.Count > 0) await db.SaveChangesAsync();
        return pending.Count + waiting.Except(pending).Count();
    }
}

/// <summary>
/// O1: catching up the SLA due dates (INC-21, SLM-13) once, in the background after start-up: a
/// large database no longer delays listening, and a failure no longer stops the API from
/// starting. The result appears in Administration › Health.
/// </summary>
public class SlaBackfill(IServiceScopeFactory scopes, Core.Administration.Heartbeats heartbeats, ILogger<SlaBackfill> logger)
    : BackgroundService
{
    public const string Task = "sla-backfill";

    protected override async System.Threading.Tasks.Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var updated = await IncidentSla.BackfillAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
            heartbeats.Record(Task, true, $"{updated} incident(s) updated.");
            if (updated > 0) logger.LogInformation("SLA due dates backfilled: {Count} incident(s).", updated);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "SLA due date backfill failed.");
            heartbeats.Record(Task, false, ex.Message.Split('\n')[0]);
        }
    }
}

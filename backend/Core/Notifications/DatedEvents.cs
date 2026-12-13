using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Organisation;
using SAloha.Api.Modules.ChangeEnablement;
using SAloha.Api.Modules.IncidentManagement;
using SAloha.Api.Modules.ProblemManagement;
using SAloha.Api.Modules.ServiceLevelManagement;
using SAloha.Api.Modules.ServiceConfigurationManagement;
using SAloha.Api.Modules.ServiceRequestManagement;

namespace SAloha.Api.Core.Notifications;

/// <summary>
/// Dated events (SOC-21): those that no action triggers, picked up by a periodic task. Each event is only notified
/// once per record (its label carries the deadline when it can change).
/// </summary>
public class DatedEvents(AppDbContext db, Notifier notify, MailDispatch mail, OrganisationClock clock)
{
    private static string Day(DateTime d) => d.ToString("dd/MM/yyyy");
    /// <summary>ORG-13: the date of an instant is the organisation's; a calendar date is written through <see cref="Day"/> (#529).</summary>
    private string DayOf(DateTime instant) => Day(clock.Local(instant));

    public async Task<int> RunAsync(DateTime now)
    {
        notify.AsSystem = true;
        // ORG-12: the organisation's date of the day, at midnight UTC like calendar dates.
        var today = OrganisationClock.TodayIn(clock.Zone, now);
        var startOfToday = OrganisationClock.StartOfDayIn(clock.Zone, today);
        // Already notified (events of the task, author "system"): the same event is not repeated.
        var since = now.AddDays(-400);
        var done = (await db.Notifications.AsNoTracking().Where(n => n.Actor == "system" && n.CreatedAt >= since)
                .Select(n => new { n.TargetType, n.TargetId, n.Event }).Distinct().ToListAsync())
            .Select(n => (n.TargetType, n.TargetId, n.Event)).ToHashSet();
        var count = 0;
        bool Fresh(string type, int id, string ev)
        {
            if (!done.Add((type, id, ev))) return false;
            count++;
            return true;
        }

        // INC-24, INC-25: SLA at risk (less than 25 % of the time) → owner;
        // INC-18: SLA breached, or open P1 incident → owner and managers.
        foreach (var i in await db.Incidents.AsNoTracking().Where(i => !Incident.Done.Contains(i.Status)).ToListAsync())
        {
            // INC-22: clock stopped On hold: neither risk nor breach picked up during the hold.
            if (i.Status != "On hold" && i.ResolutionDueAt is { } due)
            {
                if (now > due && Fresh("incident", i.Id, "SLA breached"))
                {
                    notify.ToOwner(i, "incident", "SLA breached");
                    notify.ToManagers(i, "incident", "SLA breached");
                }
                else if (now <= due && (due - now).TotalMinutes < (due - i.CreatedAt).TotalMinutes * 0.25
                         && Fresh("incident", i.Id, "SLA at risk"))
                    notify.ToOwner(i, "incident", "SLA at risk");
            }
            if (i.Priority == "P1" && Fresh("incident", i.Id, "P1 incident open"))
                notify.ToManagers(i, "incident", "P1 incident open");
            // INC-26: On hold for more than 5 working days → owner, once per hold.
            if (i.HoldFollowUp(now) is { } held && Fresh("incident", i.Id, held))
                notify.ToOwner(i, "incident", held);
        }

        // DRG-13: legal deadline less than 6 h away → owner and managers; passed → the same,
        // every hour until the submission (the label carries the time of the reminder).
        foreach (var d in await db.RegulatoryNotifications.AsNoTracking()
                     .Where(d => !Modules.RegulatoryNotifications.RegulatoryNotification.Done.Contains(d.Status)).ToListAsync())
        {
            if (d.NextDue() is not { } next) continue;
            var ev = next.Due < now
                ? $"{next.Step}: deadline passed (reminder of {now.ToLocalTime():dd/MM HH}:00)"
                : next.Due - now < TimeSpan.FromHours(6) ? $"{next.Step}: deadline in less than 6 h ({next.Due.ToLocalTime():dd/MM HH:mm})" : null;
            if (ev is null || !Fresh("notification", d.Id, ev)) continue;
            notify.ToOwner(d, "notification", ev);
            notify.ToManagers(d, "notification", ev);
        }

        // CHG-30, CHG-31: change to follow up → owner (once per reason).
        foreach (var c in await db.Changes.AsNoTracking().Where(c => c.Status == "Scheduled" || c.Status == "Implemented").ToListAsync())
            if (c.FollowUp(now) is { } reason && Fresh("change", c.Id, reason))
                notify.ToOwner(c, "change", reason);

        // CHG-24: the day before the implementation → owner.
        foreach (var c in await db.Changes.AsNoTracking()
                     .Where(c => (c.Status == "Authorised" || c.Status == "Scheduled") && c.PlannedStart > now && c.PlannedStart <= now.AddDays(1))
                     .ToListAsync())
        {
            var ev = $"Implementation on {DayOf(c.PlannedStart!.Value)}";
            if (Fresh("change", c.Id, ev)) notify.ToOwner(c, "change", ev);
        }

        // CSI-15: durability check reached its date → owner, once.
        foreach (var x in await db.Improvements.AsNoTracking()
                     .Where(x => x.Status == "Completed" && x.FollowUpDate != null && x.FollowUpDate <= today && x.FollowUpDoneAt == null).ToListAsync())
        {
            var ev = $"Sustainability check due (planned on {Day(x.FollowUpDate!.Value)})";
            if (Fresh("improvement", x.Id, ev)) notify.ToOwner(x, "improvement", ev);
        }

        // PRB-32: open problem without activity for 30 days → managers, once per period of inactivity.
        foreach (var (p, last) in await ProblemRules.IdleAsync(db, now, _ => true))
        {
            var ev = $"No activity since {DayOf(last)}";
            if (Fresh("problem", p.Id, ev)) notify.ToManagers(p, "problem", ev);
        }

        // PRB-31: overdue action → R, A and managers of the problem.
        foreach (var a in await db.Actions.AsNoTracking().Include(a => a.Raci).Include(a => a.Problem)
                     .Where(a => a.Status != "Done" && a.Status != "Cancelled" && a.DueDate != null && a.DueDate < today)
                     .ToListAsync())
        {
            var ev = $"Overdue action: {a.Title} (due {Day(a.DueDate!.Value)})";
            ev = ev.Length > 200 ? ev[..200] : ev;
            if (!Fresh("problem", a.ProblemId, ev)) continue;
            foreach (var r in a.Raci.Where(r => r.Role is "R" or "A"))
                notify.ToPrincipal(a.Problem!, "problem", r.AssigneeType, r.AssigneeId, ev);
            notify.ToManagers(a.Problem!, "problem", ev);
        }

        // KB-20: review due → owner of the article (failing that, its author).
        foreach (var k in await db.KnowledgeArticles.AsNoTracking()
                     .Where(k => k.Status == "Published" && k.ReviewDate != null && k.ReviewDate < today).ToListAsync())
        {
            var ev = $"Article review overdue ({Day(k.ReviewDate!.Value)})";
            if (!Fresh("article", k.Id, ev)) continue;
            if (!string.IsNullOrWhiteSpace(k.OwnerId)) notify.ToOwner(k, "article", ev);
            else notify.ToCreator(k, "article", ev);
        }

        // CSI-21: In progress improvement whose due date has passed → owner (failing that, proposer).
        foreach (var i in await db.Improvements.AsNoTracking()
                     .Where(i => i.Status == "In progress" && i.DueDate != null && i.DueDate < today).ToListAsync())
        {
            var ev = $"Overdue improvement (due {Day(i.DueDate!.Value)})";
            if (!Fresh("improvement", i.Id, ev)) continue;
            if (!string.IsNullOrWhiteSpace(i.OwnerId)) notify.ToOwner(i, "improvement", ev);
            else notify.ToCreator(i, "improvement", ev);
        }

        // CFG-15: In service CI not checked for 12 months → owner.
        var limit = today.AddMonths(-12);
        foreach (var c in await db.ConfigurationItems.AsNoTracking()
                     .Where(c => c.Status == "In service" && (c.LastVerifiedAt ?? c.CreatedAt) < limit).ToListAsync())
        {
            var ev = $"Record to verify (last verification: {DayOf(c.LastVerifiedAt ?? c.CreatedAt)})";
            if (Fresh("ci", c.Id, ev)) notify.ToOwner(c, "ci", ev);
        }

        // CFG-53, F15 finding 75: SSH host key or hypervisor certificate changed, the connection refused
        // while waiting for the Admin. A security signal (possible interception), not a setting:
        // managers of the perimeter and Admin, once per new fingerprint.
        foreach (var k in await db.SshHostKeys.AsNoTracking().Where(k => k.PendingFingerprint != null).ToListAsync())
        {
            var ev = HostKeyChange.Event(k);
            if (Fresh(HostKeyChange.Type, k.Id, ev))
                notify.ToManagers(k.PerimeterId, HostKeyChange.Type, k.Id, HostKeyChange.Reference(k), HostKeyChange.Title(k), ev);
        }

        // NIS-16: validated assessment reached the date of the next assessment → lead.
        foreach (var a in await db.Assessments.AsNoTracking()
                     .Where(a => a.Status == "Validated" && a.NextAssessmentDate != null && a.NextAssessmentDate <= today).ToListAsync())
        {
            var ev = $"Assessment to renew (due: {Day(a.NextAssessmentDate!.Value)})";
            if (Fresh("assessment", a.Id, ev)) notify.ToOwner(a, "assessment", ev);
        }

        // REQ-30: overdue request (the day after the due date) → owner and managers.
        var latest = startOfToday > today ? startOfToday : today;
        foreach (var r in (await db.ServiceRequests.AsNoTracking()
                     .Where(r => r.DueDate != null && r.DueDate < latest && !ServiceRequest.Done.Contains(r.Status)).ToListAsync())
                 .Where(r => r.IsOverdue(today, startOfToday)))
        {
            var ev = $"Overdue request (due: {(ServiceRequest.IsDay(r.DueDate!.Value) ? Day(r.DueDate.Value) : DayOf(r.DueDate.Value))})";
            if (!Fresh("request", r.Id, ev)) continue;
            notify.ToOwner(r, "request", ev);
            notify.ToManagers(r, "request", ev);
        }

        // SLM-04: an Active SLA becomes Expired the day after the end of its validity → managers.
        // The audit log traces the change of status (author: system, or the Admin who runs the reading).
        var expired = await db.Agreements.Where(s => s.Status == "Active" && s.ValidTo != null && s.ValidTo < today).ToListAsync();
        foreach (var s in expired)
        {
            s.Status = "Expired"; s.UpdatedAt = now;
            notify.ToManagers(s, "agreement", $"SLA expired (end of validity: {Day(s.ValidTo!.Value)})");
            count++;
        }
        if (expired.Count > 0) await db.SaveChangesAsync();

        // SLM-24: SLA expiring within 30 days → managers; review due → owner of the service.
        foreach (var s in await db.Agreements.AsNoTracking().Include(s => s.Service).Where(s => s.Status == "Active").ToListAsync())
        {
            if (s.ValidTo is { } end && end >= today && end <= today.AddDays(30))
            {
                var ev = $"SLA expiring on {Day(end)}";
                if (Fresh("agreement", s.Id, ev)) notify.ToManagers(s, "agreement", ev);
            }
            if (s.ReviewDate is { } review && review < today)
            {
                var ev = $"SLA review overdue ({Day(review)})";
                if (Fresh("agreement", s.Id, ev)) notify.ToPrincipal(s, "agreement", s.Service?.OwnerType, s.Service?.OwnerId, ev);
            }
        }

        // REQ-11: automatic closure of the requests fulfilled without a dispute for 5 working days.
        count += await Modules.ServiceRequestManagement.RequestAutoClose.RunAsync(db, notify, now);

        // INC-10: automatic closure of the resolved incidents at the end of the reopening window (INC-11).
        count += await Modules.IncidentManagement.IncidentAutoClose.RunAsync(db, notify, now);

        // SLM-23, CSI-20: previous month below the target → managers, improvement proposed.
        count += await SAloha.Api.Core.Itil.SlaCompliance.AlertAsync(db, notify, now, (t, id, ev) => done.Add((t, id, ev)));

        await notify.SaveAsync();
        // SOC-22: the alerts of the reading, and those of the actions since the previous one, are sent by email.
        await mail.RunAsync(now);
        return count;
    }
}

/// <summary>Picks up the dated events at a regular interval (Notifications:IntervalMinutes, 15 by default; 0: never).</summary>
public class DatedEventsWorker(IServiceScopeFactory scopes, IConfiguration config, Administration.Heartbeats heartbeats, ILogger<DatedEventsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var minutes = config.GetValue("Notifications:IntervalMinutes", 15);
        if (minutes <= 0) return;
        var every = TimeSpan.FromMinutes(minutes);
        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(every, ct);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var n = await scope.ServiceProvider.GetRequiredService<DatedEvents>().RunAsync(DateTime.UtcNow);
                if (n > 0) logger.LogInformation("Dated notifications: {Count} event(s).", n);
                heartbeats.Record("notifications", true);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Dated notifications: scan failed.");
                heartbeats.Record("notifications", false, ex.Message.Split('\n')[0]);
            }
        }
    }
}

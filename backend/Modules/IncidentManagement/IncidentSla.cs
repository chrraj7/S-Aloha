using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Itil;

namespace Tafarina.Api.Modules.IncidentManagement;

/// <summary>
/// INC-21 : échéance de résolution d'un incident (et de prise en charge, SLM-13) = déclaration + délai de
/// résolution de sa priorité dans le SLA En vigueur de son service.
/// Le service est celui du catalogue (INC-20, `ServiceId`) ; un libellé inconnu du
/// catalogue n'a pas de SLA. Délais en heures
/// de service du service (SLM-14), hors temps En attente (INC-22). Sans SLA applicable : pas d'échéance.
/// </summary>
public static class IncidentSla
{
    public const string None = "Sans SLA", Breached = "SLA dépassé", AtRisk = "SLA en risque", Within = "Dans le SLA",
        Suspended = "SLA suspendu", Met = "SLA respecté", Missed = "SLA non respecté";

    /// <summary>
    /// INC-24 : état SLA d'un incident. Ouvert : dépassé, en risque (moins de 25 % du délai
    /// restant), dans le délai, ou suspendu En attente (INC-22). Résolu : respecté ou non.
    /// </summary>
    public static string State(Incident i, DateTime now)
    {
        if (i.ResolutionDueAt is not { } due) return None;
        if (i.ResolvedAt is { } resolved) return resolved <= due ? Met : Missed;
        if (i.Status == "En attente") return Suspended;
        if (now > due) return Breached;
        var window = (due - i.CreatedAt).TotalMinutes;
        return window > 0 && (due - now).TotalMinutes < window * 0.25 ? AtRisk : Within;
    }

    public static Task<DateTime?> DueAsync(AppDbContext db, Incident e) => DeadlineAsync(db, e, response: false);

    /// <summary>SLM-13 : échéance de prise en charge, selon les délais de prise en charge du même SLA.</summary>
    public static Task<DateTime?> ResponseDueAsync(AppDbContext db, Incident e) => DeadlineAsync(db, e, response: true);

    private static async Task<DateTime?> DeadlineAsync(AppDbContext db, Incident e, bool response)
    {
        if (e.ServiceId is not int serviceId) return null;
        var zone = await Core.Organisation.OrganisationClock.ZoneAsync(db);
        var agreements = await db.Agreements.AsNoTracking().Where(a => a.Status == "En vigueur" && a.ServiceId == serviceId).ToListAsync();
        if (agreements.Count == 0) return null;
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId);
        return Deadline(e, agreements, CalendarOf(service, zone), zone, response);
    }

    /// <summary>
    /// Échéance d'après les SLA En vigueur du service déjà lus : le plus court délai de la priorité parmi ceux valides
    /// le jour de la déclaration. Partagé par le calcul d'un incident et par le rattrapage, qui lit les SLA une fois (#961).
    /// </summary>
    private static DateTime? Deadline(Incident e, IEnumerable<ServiceLevelManagement.ServiceLevelAgreement> agreements,
        ServiceCalendar calendar, TimeZoneInfo zone, bool response)
    {
        var at = e.CreatedAt;
        // SLM-04 : les bornes de validité sont des jours, inclus ; elles se comparent au jour de la
        // déclaration dans le fuseau de l'organisation, comme l'expiration (le lendemain de ValidTo).
        var day = Core.Organisation.OrganisationClock.TodayIn(zone, at);
        var hours = agreements
            .Where(a => a.Status == "En vigueur" && a.ServiceId == e.ServiceId
                        && (a.ValidFrom == null || a.ValidFrom <= day) && (a.ValidTo == null || a.ValidTo >= day))
            .Select(a => response
                ? e.Priority == "P1" ? a.ResponseHoursP1 : e.Priority == "P2" ? a.ResponseHoursP2 : e.Priority == "P3" ? a.ResponseHoursP3 : a.ResponseHoursP4
                : e.Priority == "P1" ? a.ResolutionHoursP1 : e.Priority == "P2" ? a.ResolutionHoursP2 : e.Priority == "P3" ? a.ResolutionHoursP3 : a.ResolutionHoursP4)
            .Where(h => h != null).Min();
        if (hours is null) return null;
        // INC-22 : délai compté en heures de service (SLM-14), prolongé du temps passé En attente.
        return calendar.Add(at, TimeSpan.FromHours(hours.Value) + TimeSpan.FromMinutes(e.HeldMinutes));
    }

    /// <summary>
    /// SLM-14 : heures de service du service ; 24 h/24 sans service ni calendrier. Un service sans fuseau compte
    /// dans celui de l'organisation (ORG-15).
    /// </summary>
    public static async Task<ServiceCalendar> CalendarAsync(AppDbContext db, int? serviceId)
    {
        if (serviceId is null || await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId) is not { } service)
            return ServiceCalendar.AlwaysOpen;
        return CalendarOf(service, await Core.Organisation.OrganisationClock.ZoneAsync(db));
    }

    private static ServiceCalendar CalendarOf(ServiceLevelManagement.ItService? service, TimeZoneInfo organisationZone) =>
        service is null ? ServiceCalendar.AlwaysOpen
        : service.Calendar(string.IsNullOrWhiteSpace(service.TimeZone) ? organisationZone : TimeZoneInfo.Utc);

    /// <summary>Au démarrage : échéance des incidents antérieurs à INC-21 (ou dont le SLA est apparu depuis).</summary>
    /// <summary>Échéances manquantes calculées ; renvoie le nombre d'incidents mis à jour.</summary>
    public static async Task<int> BackfillAsync(AppDbContext db)
    {
        // #961 : seul un service qui a un SLA En vigueur peut donner une échéance ; les incidents des autres
        // restaient sans échéance et se recalculaient à chaque démarrage.
        var covered = db.Agreements.Where(a => a.Status == "En vigueur").Select(a => (int?)a.ServiceId);
        // #961 : les SLA En vigueur, leurs services et le fuseau de l'organisation lus une fois pour tous les incidents,
        // au lieu de quatre lectures par échéance.
        var zone = await Core.Organisation.OrganisationClock.ZoneAsync(db);
        var agreements = (await db.Agreements.AsNoTracking().Where(a => a.Status == "En vigueur").ToListAsync())
            .ToLookup(a => a.ServiceId);
        var calendars = (await db.Services.AsNoTracking().Where(s => covered.Contains(s.Id)).ToListAsync())
            .ToDictionary(s => s.Id, s => CalendarOf(s, zone));
        DateTime? Due(Incident i, bool response) => i.ServiceId is int id
            ? Deadline(i, agreements[id], calendars.GetValueOrDefault(id, ServiceCalendar.AlwaysOpen), zone, response)
            : null;
        var updated = new HashSet<int>();
        var pending = await db.Incidents.Where(i => i.ResolutionDueAt == null && i.ServiceId != null && covered.Contains(i.ServiceId)).ToListAsync();
        foreach (var i in pending)
        {
            var response = i.ResponseDueAt;
            (i.ResolutionDueAt, i.ResponseDueAt) = (Due(i, false), Due(i, true));
            if (i.ResolutionDueAt is not null || i.ResponseDueAt != response) updated.Add(i.Id);
        }
        // SLM-13 : incidents ouverts pas encore pris en charge, dont le SLA a reçu des délais de prise en charge.
        var waiting = await db.Incidents.Where(i => i.ResponseDueAt == null && i.FirstResponseAt == null && i.ServiceId != null
                                                    && covered.Contains(i.ServiceId) && !Incident.Done.Contains(i.Status)).ToListAsync();
        foreach (var i in waiting.Except(pending))
            if ((i.ResponseDueAt = Due(i, true)) is not null) updated.Add(i.Id);
        // Le nombre annoncé (journal, Santé) est celui des incidents qui ont reçu une échéance, pas celui des incidents relus.
        if (updated.Count > 0) await db.SaveChangesAsync();
        return updated.Count;
    }
}

/// <summary>
/// O1 : rattrapage des échéances SLA (INC-21, SLM-13) une fois, en tâche de fond après le
/// démarrage : une grosse base ne retarde plus l'écoute, et un échec n'empêche plus l'API de
/// démarrer. Le résultat paraît dans Administration › Santé.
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
            heartbeats.Record(Task, true, $"{updated} incident(s) mis à jour.");
            if (updated > 0) logger.LogInformation("Échéances SLA rattrapées : {Count} incident(s).", updated);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Rattrapage des échéances SLA en échec.");
            heartbeats.Record(Task, false, ex.Message.Split('\n')[0]);
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Notifications;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.RegulatoryNotifications;

/// <summary>
/// Déclarations réglementaires (DRG) : registre lu par tous ; qualifier, décider, enregistrer
/// un envoi et clore sont des décisions de gestionnaire (DRG-02) ; le contenu se complète
/// par tous tant que la déclaration n'est pas close (DRG-07).
/// </summary>
[Route("api/regulatory-notifications")]
public class RegulatoryNotificationsController(AppDbContext db)
    : RecordController<RegulatoryNotification, RegulatoryNotificationDto, RegulatoryNotificationView>(db)
{
    protected override RegulatoryNotificationView View(RegulatoryNotification e) => RegulatoryNotificationView.From(e);
    protected override string Code => "DRG";
    protected override string LinkType => "notification";
    protected override string[] Statuses => RegulatoryNotification.Statuses;
    protected override IReadOnlyDictionary<string, string[]> Transitions => RegulatoryNotification.Transitions;

    // DRG-02 : créer une déclaration et en changer le statut sont des décisions de gestionnaire.
    protected override bool CanCreate() => IsManager;
    protected override bool RequiresManager(string from, string to) => true;

    protected override IQueryable<RegulatoryNotification> WithDetails(IQueryable<RegulatoryNotification> q) => q.Include(x => x.Incident);

    protected override IQueryable<RegulatoryNotification> Filter(IQueryable<RegulatoryNotification> q)
    {
        q = q.Include(x => x.Incident);
        if (int.TryParse(Request.Query["incident"], out var incident)) q = q.Where(x => x.IncidentId == incident);
        if (Request.Query["regime"].ToString() is { Length: > 0 } regime) q = q.Where(x => x.Regime == regime);
        return q;
    }

    protected override string? Apply(RegulatoryNotification e, RegulatoryNotificationDto dto, bool creating)
    {
        if (creating)
        {
            if (Allowed.Check("Regime", dto.Regime, RegulatoryNotification.Regimes) is { } regimeError) return regimeError;
            (e.IncidentId, e.Regime) = (dto.IncidentId, dto.Regime!);
        }
        else if (dto.IncidentId != e.IncidentId || (dto.Regime is not null && dto.Regime != e.Regime))
            return "A notification changes neither incident nor regime: create another one.";

        // DRG-07 : le contenu se complète tant que la déclaration n'est pas close.
        var content = (dto.Summary, dto.Impact, dto.MeasuresTaken, dto.SuspectedMalicious, dto.CrossBorderImpact,
            dto.PersonalDataCategories, dto.DataSubjectsCount, dto.LateReason);
        var before = (e.Summary, e.Impact, e.MeasuresTaken, e.SuspectedMalicious, e.CrossBorderImpact,
            e.PersonalDataCategories, e.DataSubjectsCount, e.LateReason);
        var rubrics = (Text(dto.Severity), Text(dto.CompromiseIndicators), Text(dto.BreachNature), Text(dto.LikelyConsequences));
        if (!creating && RegulatoryNotification.Done.Contains(e.Status)
            && (Clean(content) != Clean(before) || rubrics != (e.Severity, e.CompromiseIndicators, e.BreachNature, e.LikelyConsequences)))
            return $"Notification {e.Status.ToLowerInvariant()}: its content can no longer be changed.";
        // DRG-08 : rubriques du modèle de contenu, valeurs fermées pour la gravité et la nature.
        if (Allowed.Check("Severity", rubrics.Item1, RegulatoryNotification.Severities, optional: true) is { } severityError) return severityError;
        if (Allowed.Check("Nature of the breach", rubrics.Item3, RegulatoryNotification.BreachNatures, optional: true) is { } natureError) return natureError;
        (e.Severity, e.CompromiseIndicators, e.BreachNature, e.LikelyConsequences) = rubrics;
        if (dto.DataSubjectsCount is < 0) return "The number of people concerned cannot be negative.";
        e.Summary = Text(dto.Summary); e.Impact = Text(dto.Impact); e.MeasuresTaken = Text(dto.MeasuresTaken);
        e.SuspectedMalicious = dto.SuspectedMalicious; e.CrossBorderImpact = dto.CrossBorderImpact;
        e.PersonalDataCategories = Text(dto.PersonalDataCategories); e.DataSubjectsCount = dto.DataSubjectsCount;
        e.LateReason = Text(dto.LateReason);

        // DRG-02 : autorité, prise de connaissance, envois, motif de non-déclaration : gestionnaire.
        var authority = Text(dto.Authority) ?? (creating ? RegulatoryNotification.AuthorityOf(e.Regime) : e.Authority);
        var awareAt = Dates.Utc(dto.AwareAt) ?? (creating ? default : e.AwareAt);
        var sent = (Dates.Utc(dto.EarlyWarningSentAt), Dates.Utc(dto.NotificationSentAt), Dates.Utc(dto.FinalReportSentAt));
        var managed = (authority, awareAt, sent, Text(dto.AuthorityCaseRef), Text(dto.NotRequiredReason));
        var current = (e.Authority, e.AwareAt, (e.EarlyWarningSentAt, e.NotificationSentAt, e.FinalReportSentAt), e.AuthorityCaseRef, e.NotRequiredReason);
        if (!creating && managed != current && !IsManager)
            return "Only a manager changes the authority, the awareness time, the submissions or the reason for not notifying.";
        if (!creating && awareAt != e.AwareAt && string.IsNullOrWhiteSpace(dto.AwareAtReason))
            return "Give a reason for changing the awareness time: it moves the legal deadlines.";

        // DRG-05 : un envoi a sa date réelle, ni avant la prise de connaissance ni dans le futur.
        var reference = awareAt == default ? (DateTime?)null : awareAt;
        foreach (var (label, at) in new[] { ("of the early warning", sent.Item1), ("of the notification", sent.Item2), ("of the final report", sent.Item3) })
        {
            if (at is null) continue;
            if (at > DateTime.UtcNow.AddMinutes(5)) return $"The submission date {label} cannot be in the future.";
            if (reference is { } r && at < r) return $"The submission date {label} cannot come before awareness.";
        }
        e.Authority = authority;
        if (awareAt != default)
        {
            if (!creating && awareAt != e.AwareAt) e.AwareAtReason = dto.AwareAtReason!.Trim();
            e.AwareAt = awareAt;
        }
        (e.EarlyWarningSentAt, e.NotificationSentAt, e.FinalReportSentAt) = sent;
        e.AuthorityCaseRef = Text(dto.AuthorityCaseRef);
        e.NotRequiredReason = Text(dto.NotRequiredReason);
        return null;
    }

    private static string? Text(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static (string?, string?, string?, bool?, bool?, string?, int?, string?) Clean(
        (string?, string?, string?, bool?, bool?, string?, int?, string?) c) =>
        (Text(c.Item1), Text(c.Item2), Text(c.Item3), c.Item4, c.Item5, Text(c.Item6), c.Item7, Text(c.Item8));

    /// <summary>DRG-01 : l'incident existe, l'utilisateur le voit, il est de nature cyber (INC-40), même périmètre.</summary>
    protected override async Task<string?> ValidateAsync(RegulatoryNotification e)
    {
        var incident = await Db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == e.IncidentId);
        if (incident is null || !(await ScopeAsync()).Sees(incident.PerimeterId)) return "No incident with this identifier.";
        if (!incident.IsSecurity) return $"{incident.Reference} is not marked as a security incident: a regulatory notification concerns a cyber incident.";
        if (incident.PerimeterId != e.PerimeterId) return "A notification is in the perimeter of its incident.";
        return null;
    }

    /// <summary>
    /// DRG-01, PER-07 : une déclaration ne quitte pas seule le périmètre de son incident ; elle le
    /// suit quand l'incident change de périmètre. (La validation ci-dessus lit le périmètre d'avant.)
    /// </summary>
    protected override async Task<string?> CheckMoveAsync(RegulatoryNotification e, int to) =>
        await Db.Incidents.AnyAsync(i => i.Id == e.IncidentId && i.PerimeterId != to)
            ? "A notification is in the perimeter of its incident: move the incident, its notifications follow it." : null;

    /// <summary>DRG-03 : une déclaration par régime et par incident.</summary>
    protected override async Task<string?> ConflictAsync(RegulatoryNotification e) =>
        await Db.RegulatoryNotifications.AnyAsync(x => x.Id != e.Id && x.IncidentId == e.IncidentId && x.Regime == e.Regime)
            ? $"This incident already has a {e.Regime} notification." : null;

    protected override string? CheckStatus(RegulatoryNotification e, string status)
    {
        var nis2 = e.Regime == RegulatoryNotification.Nis2;
        switch (status)
        {
            case RegulatoryNotification.NotRequired when e.NotRequiredReason is null:
                return "Give a reason for the decision not to notify (e.g. incident not significant within the meaning of NIS 2).";   // DRG-04
            case RegulatoryNotification.EarlyWarningSent when e.Status != status:
                if (!nis2) return "The early warning is a NIS 2 step: a GDPR notification goes directly to the notification.";
                if (e.EarlyWarningSentAt is null) return "Fill in the submission date of the early warning.";
                if (e.SuspectedMalicious is null || e.CrossBorderImpact is null)
                    return "The early warning states whether the cause is suspected to be malicious and whether the incident has cross-border effects.";
                break;
            case RegulatoryNotification.NotificationSent when e.Status != status:
                if (nis2 && e.EarlyWarningSentAt is null) return "NIS 2: send the early warning first.";   // DRG-06
                if (e.NotificationSentAt is null) return "Fill in the submission date of the notification.";
                if (e.Summary is null || e.Impact is null || e.MeasuresTaken is null)
                    return "The notification carries a summary, the impact and the measures taken.";
                if (!nis2 && (e.PersonalDataCategories is null || e.DataSubjectsCount is null))
                    return "GDPR: fill in the categories of data and the approximate number of people concerned.";
                if (!nis2 && e.NotificationSentAt > e.AwareAt.AddHours(72) && e.LateReason is null)
                    return "GDPR: notification sent after 72 h, give the reasons for the delay.";   // DRG-12
                break;
            case RegulatoryNotification.FinalReportSent when e.Status != status:
                if (!nis2) return "The final report is a NIS 2 step.";
                if (e.FinalReportSentAt is null) return "Fill in the submission date of the final report.";
                break;
            case RegulatoryNotification.Closed when e.Status == RegulatoryNotification.NotificationSent && nis2:
                return "NIS 2: send the final report before closing the notification.";
        }
        return null;
    }

    /// <summary>DRG-07 : le contenu est figé à chaque envoi (version conservée).</summary>
    protected override void OnStatusChanged(RegulatoryNotification e, string from)
    {
        switch (e.Status)
        {
            case RegulatoryNotification.EarlyWarningSent: e.Freeze("Early warning", e.EarlyWarningSentAt!.Value); break;
            case RegulatoryNotification.NotificationSent: e.Freeze("Notification", e.NotificationSentAt!.Value); break;
            case RegulatoryNotification.FinalReportSent: e.Freeze("Rapport final", e.FinalReportSentAt!.Value); break;
        }
    }

    /// <summary>Prise de connaissance par défaut : la création de l'incident ; DRG-10 : échéances.</summary>
    protected override async Task BeforeSaveAsync(RegulatoryNotification e, bool creating)
    {
        if (e.AwareAt == default)
            e.AwareAt = await Db.Incidents.Where(i => i.Id == e.IncidentId).Select(i => i.CreatedAt).FirstAsync();
        if (creating && string.IsNullOrWhiteSpace(e.Title))
            e.Title = $"{e.Regime} — " + await Db.Incidents.Where(i => i.Id == e.IncidentId).Select(i => i.Reference + " " + i.Title).FirstAsync();
        e.ComputeDueDates();
    }

    /// <summary>DRG-13 : déclaration créée → tous les gestionnaires.</summary>
    protected override void OnNotify(RegulatoryNotification e, string? from, Notifier n)
    {
        if (from is null) n.ToManagers(e, LinkType, "Regulatory notification created");
    }

    /// <summary>La déclaration est reliée à son incident (onglet Liens des deux fiches).</summary>
    protected override async Task OnCreatedAsync(RegulatoryNotification e)
    {
        Db.ItemLinks.Add(new Core.Links.ItemLink { FromType = LinkType, FromId = e.Id, ToType = "incident", ToId = e.IncidentId, CreatedBy = Me });
        await Db.SaveChangesAsync();
    }
}

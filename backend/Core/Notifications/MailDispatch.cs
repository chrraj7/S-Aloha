using System.Text;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Core.Platform;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Core.Notifications;

/// <summary>
/// SOC-22: sending the alerts by email, at the periodic reading. "Immediate": the new alerts since the last sending,
/// at each reading; "Daily summary": once a day, at the first reading after the time set by the Admin, organisation
/// time (ORG-18). Same alerts as the bell (SOC-21, SOC-23), one per event, 24 hours back at most. SMTP not enabled:
/// nothing is sent, nothing is lost. A failed sending is retried at the next reading.
/// </summary>
public class MailDispatch(AppDbContext db, MailSender mail, ILogger<MailDispatch> logger, Organisation.OrganisationClock clock)
{
    public const int MaxItems = 50;

    public async Task<int> RunAsync(DateTime now)
    {
        var settings = await mail.SettingsAsync();
        if (!MailSender.Ready(settings)) return 0;
        var sent = 0;
        // ORG-18: the day's summary goes at the first reading after the set time, in the organisation's time zone.
        var digestTime = await db.OrganisationSettings.AsNoTracking().Select(s => s.DigestTime).FirstOrDefaultAsync();
        var at = TimeSpan.TryParseExact(digestTime, @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture, out var t) ? t : new TimeSpan(7, 30, 0);
        var lastDigest = Organisation.OrganisationClock.LastOccurrenceIn(clock.Zone, at, now);
        // ORG-03, ORG-06: the subject starts with the organisation's short name; the footer names S-Aloha and the support.
        var organisation = await db.OrganisationSettings.AsNoTracking().FirstOrDefaultAsync();
        var prefix = organisation is null || Organisation.OrganisationController.ShortOf(organisation) == "" ? "S-Aloha"
            : Organisation.OrganisationController.ShortOf(organisation);
        var support = Organisation.OrganisationController.SupportLine(organisation);
        foreach (var p in await db.MailPreferences.Where(x => x.Mode != MailPreference.None && x.Address != null).ToListAsync())
        {
            if (p.Mode == MailPreference.Daily && p.SentUntil >= lastDigest) continue;
            var since = p.SentUntil > now.AddHours(-24) ? p.SentUntil : now.AddHours(-24);
            var groups = p.GroupList();
            var all = p.Role == "Admin";
            var roles = all ? new Dictionary<int, string>() : await PerimeterAccess.RolesAsync(db, p.Username, groups, p.Role == "Manager" ? "Manager" : "User");
            var rows = await Notification.VisibleTo(db, p.Username, groups, all, roles.Keys.ToList(),
                    roles.Where(r => r.Value == "Manager").Select(r => r.Key).ToList(), since)
                .Where(n => n.CreatedAt < now).OrderBy(n => n.CreatedAt).ToListAsync();
            var items = rows.GroupBy(n => (n.TargetType, n.TargetId, n.Event)).Select(g => g.First()).ToList();
            if (items.Count == 0) { if (p.Mode == MailPreference.Daily) p.SentUntil = now; continue; }
            try
            {
                await mail.SendAsync(settings!, [p.Address!], Subject(prefix, p, items.Count), Body(settings!, p, items, clock, support));
                p.SentUntil = now;
                sent++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // MailKit's error message does not carry the password; the recipient's address is not logged.
                logger.LogWarning("Notification email not sent ({Mode}): {Error}", p.Mode, ex.Message.Split('\n')[0]);
            }
        }
        await db.SaveChangesAsync();
        return sent;
    }

    private static string Subject(string prefix, MailPreference p, int count) => p.Mode == MailPreference.Daily
        ? $"{prefix}: daily digest, {count} notification(s)"
        : $"{prefix}: {count} new notification(s)";

    private static readonly Dictionary<string, string> Paths = new()
    {
        ["incident"] = "incidents", ["request"] = "requests", ["problem"] = "problems", ["change"] = "changes", ["ci"] = "configuration",
        ["agreement"] = "agreements", ["article"] = "knowledge", ["improvement"] = "improvements", ["assessment"] = "assessments",
        ["project"] = "projects", ["notification"] = "regulatory-notifications", ["service"] = "services",
    };

    /// <summary>
    /// Link of an alert in the email: the record, or the page of an object without a record (changed host key,
    /// CFG-53); none without a public address or a known page.
    /// </summary>
    public static string? LinkOf(string? publicUrl, Notification n) =>
        string.IsNullOrEmpty(publicUrl) ? null
        : n.TargetType == HostKeyChange.Type ? $"{publicUrl}/{HostKeyChange.Page}"
        : Paths.TryGetValue(n.TargetType, out var path) ? $"{publicUrl}/{path}/{n.TargetId}" : null;

    private static string Body(MailSettings s, MailPreference p, List<Notification> items, Organisation.OrganisationClock clock, string? support)
    {
        var b = new StringBuilder();
        b.AppendLine($"Hello {p.DisplayName},").AppendLine();
        b.AppendLine(p.Mode == MailPreference.Daily ? "Your notifications of the last 24 hours:" : "Your new notifications:").AppendLine();
        foreach (var n in items.Take(MaxItems))
        {
            // ORG-13: the organisation's time, its time zone named.
            b.AppendLine($"- {n.Reference} “{n.Title}”: {n.Event} ({n.ActorDisplayName}, {clock.Local(n.CreatedAt):dd/MM/yyyy HH:mm} {clock.ZoneId})");
            if (LinkOf(s.PublicUrl, n) is { } link) b.AppendLine($"  {link}");
        }
        if (items.Count > MaxItems) b.AppendLine($"… and {items.Count - MaxItems} more, in the application.");
        b.AppendLine().AppendLine("These emails are set in S-Aloha, menu “My preferences”.");
        if (support is not null) b.AppendLine(support);
        return b.ToString();
    }
}

using System.Text;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Platform;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Core.Notifications;

/// <summary>
/// SOC-22 : envoi par courriel des notifications, au relevé périodique. « Immédiat » : les
/// nouvelles notifications depuis le dernier envoi, à chaque relevé ; « Résumé quotidien » :
/// une fois par jour, au premier relevé après l'heure réglée par l'Admin, heure de l'organisation (ORG-18). Mêmes notifications que la cloche (SOC-21, SOC-23), une par
/// événement, 24 heures au plus en arrière. SMTP non activé : rien ne part, rien n'est perdu.
/// Un envoi en échec est réessayé au relevé suivant. Une seule connexion SMTP et une seule lecture des affectations
/// par relevé (#1016).
/// </summary>
public class MailDispatch(AppDbContext db, MailSender mail, ILogger<MailDispatch> logger, Organisation.OrganisationClock clock)
{
    public const int MaxItems = 50;

    public async Task<int> RunAsync(DateTime now)
    {
        var settings = await mail.SettingsAsync();
        if (!MailSender.Ready(settings)) return 0;
        var sent = 0;
        // ORG-18 : le résumé du jour part au premier relevé qui suit l'heure réglée, dans le fuseau de l'organisation.
        var digestTime = await db.OrganisationSettings.AsNoTracking().Select(s => s.DigestTime).FirstOrDefaultAsync();
        var at = TimeSpan.TryParseExact(digestTime, @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture, out var t) ? t : new TimeSpan(7, 30, 0);
        var lastDigest = Organisation.OrganisationClock.LastOccurrenceIn(clock.Zone, at, now);
        // ORG-03, ORG-06 : l'objet commence par le nom court de l'organisation ; le pied nomme Tafarina et le support.
        var organisation = await db.OrganisationSettings.AsNoTracking().FirstOrDefaultAsync();
        var prefix = organisation is null || Organisation.OrganisationController.ShortOf(organisation) == "" ? "Tafarina"
            : Organisation.OrganisationController.ShortOf(organisation);
        var support = Organisation.OrganisationController.SupportLine(organisation);
        var subscribers = await db.MailPreferences.Where(x => x.Mode != MailPreference.None && x.Address != null).ToListAsync();
        // #1016 : les affectations de périmètres lues une fois pour tous les abonnés, mêmes droits que PerimeterAccess.RolesAsync.
        var assignments = subscribers.Any(p => p.Role != "Admin")
            ? await db.PerimeterAssignments.AsNoTracking().Where(a => a.Perimeter!.DeletedAt == null).ToListAsync()
            : [];
        await using var smtp = mail.Open(settings!);
        foreach (var p in subscribers)
        {
            if (p.Mode == MailPreference.Daily && p.SentUntil >= lastDigest) continue;
            var since = p.SentUntil > now.AddHours(-24) ? p.SentUntil : now.AddHours(-24);
            var groups = p.GroupList();
            var all = p.Role == "Admin";
            var roles = all ? new Dictionary<int, string>() : PerimeterAccess.RolesFromAssignments(assignments, p.Username, groups, p.Role == "Manager" ? "Manager" : "User");
            var rows = await Notification.VisibleTo(db, p.Username, groups, all, roles.Keys.ToList(),
                    roles.Where(r => r.Value == "Manager").Select(r => r.Key).ToList(), since)
                .Where(n => n.CreatedAt < now).OrderBy(n => n.CreatedAt).ToListAsync();
            var items = rows.GroupBy(n => (n.TargetType, n.TargetId, n.Event)).Select(g => g.First()).ToList();
            if (items.Count == 0) { if (p.Mode == MailPreference.Daily) p.SentUntil = now; continue; }
            try
            {
                await smtp.SendAsync([p.Address!], Subject(prefix, p, items.Count), Body(settings!, p, items, clock, support));
                p.SentUntil = now;
                sent++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Le message d'erreur de MailKit ne porte pas le mot de passe ; l'adresse du destinataire n'est pas journalisée.
                logger.LogWarning("Courriel de notifications non envoyé ({Mode}) : {Error}", p.Mode, ex.Message.Split('\n')[0]);
            }
        }
        await db.SaveChangesAsync();
        return sent;
    }

    private static string Subject(string prefix, MailPreference p, int count) => p.Mode == MailPreference.Daily
        ? $"{prefix} : résumé du jour, {count} notification(s)"
        : $"{prefix} : {count} nouvelle(s) notification(s)";

    private static readonly Dictionary<string, string> Paths = new()
    {
        ["incident"] = "incidents", ["request"] = "requests", ["problem"] = "problems", ["change"] = "changes", ["ci"] = "configuration",
        ["agreement"] = "agreements", ["article"] = "knowledge", ["improvement"] = "improvements", ["assessment"] = "assessments",
        ["project"] = "projects", ["notification"] = "regulatory-notifications", ["service"] = "services",
        ["exercise"] = "continuity/exercises",
    };

    /// <summary>
    /// Lien d'une notification dans le courriel : la fiche de l'enregistrement, ou la page d'un objet
    /// sans fiche (clé d'hôte changée, CFG-53) ; aucun sans adresse publique ni page connue.
    /// </summary>
    public static string? LinkOf(string? publicUrl, Notification n) =>
        string.IsNullOrEmpty(publicUrl) ? null
        : n.TargetType == HostKeyChange.Type ? $"{publicUrl}/{HostKeyChange.Page}"
        : Paths.TryGetValue(n.TargetType, out var path) ? $"{publicUrl}/{path}/{n.TargetId}" : null;

    private static string Body(MailSettings s, MailPreference p, List<Notification> items, Organisation.OrganisationClock clock, string? support)
    {
        var b = new StringBuilder();
        b.AppendLine($"Bonjour {p.DisplayName},").AppendLine();
        b.AppendLine(p.Mode == MailPreference.Daily ? "Vos notifications des dernières 24 heures :" : "Vos nouvelles notifications :").AppendLine();
        foreach (var n in items.Take(MaxItems))
        {
            // ORG-13 : l'heure de l'organisation, son fuseau nommé.
            b.AppendLine($"- {n.Reference} « {n.Title} » : {n.Event} ({n.ActorDisplayName}, {clock.Local(n.CreatedAt):dd/MM/yyyy HH:mm} {clock.ZoneId})");
            if (LinkOf(s.PublicUrl, n) is { } link) b.AppendLine($"  {link}");
        }
        if (items.Count > MaxItems) b.AppendLine($"… et {items.Count - MaxItems} autre(s), dans l'application.");
        b.AppendLine().AppendLine("Ces courriels se règlent dans Tafarina, menu « Mes préférences ».");
        if (support is not null) b.AppendLine(support);
        return b.ToString();
    }
}

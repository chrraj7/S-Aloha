using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Notifications;

/// <summary>
/// Alert in the application (SOC-21). The recipient is a principal — an account, an AD group, or the managers of a
/// perimeter — resolved when read: group membership and assignments stay those of the moment. It carries the
/// reference, the title, the event and the link to the record (SOC-23).
/// </summary>
public class Notification
{
    public const string ToUser = "User";
    public const string ToGroup = "Group";
    public const string ToManagers = "Managers";

    /// <summary>
    /// SOC-21, SOC-23: alerts of an account since <paramref name="since"/> — addressed to it, to one of its groups, or to
    /// the managers of a perimeter it manages — within its perimeters, never its own. Shared by the bell and the emails (SOC-22).
    /// </summary>
    public static IQueryable<Notification> VisibleTo(AppDbContext db, string me, IReadOnlyCollection<string> groups, bool all,
        IReadOnlyCollection<int> seen, IReadOnlyCollection<int> managed, DateTime since) =>
        db.Notifications.AsNoTracking().Where(n => n.CreatedAt >= since && n.Actor != me
            && (all || seen.Contains(n.PerimeterId))
            && ((n.RecipientType == ToUser && n.RecipientId == me)
                || (n.RecipientType == ToGroup && groups.Contains(n.RecipientId))
                || (n.RecipientType == ToManagers && (all || managed.Contains(n.PerimeterId)))));

    public long Id { get; set; }
    [MaxLength(10)] public string RecipientType { get; set; } = ToUser;
    [MaxLength(200)] public string RecipientId { get; set; } = "";     // account or CN of the group, in lower case; empty for Managers
    public int PerimeterId { get; set; }                               // perimeter of the record (SOC-23, managers)
    [MaxLength(20)] public string TargetType { get; set; } = "";
    public int TargetId { get; set; }
    [MaxLength(20)] public string Reference { get; set; } = "";
    [MaxLength(200)] public string Title { get; set; } = "";
    [MaxLength(200)] public string Event { get; set; } = "";
    [MaxLength(100)] public string Actor { get; set; } = "";           // author of the event: never notified
    [MaxLength(200)] public string ActorDisplayName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Reading of an alert by an account (a group alert is read member by member).</summary>
public class NotificationRead
{
    public long NotificationId { get; set; }
    [MaxLength(100)] public string User { get; set; } = "";
    public DateTime ReadAt { get; set; } = DateTime.UtcNow;
}

using System.Security.Claims;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Core.Notifications;

/// <summary>
/// Issuing alerts (SOC-21). The events pile up during the request and are saved with <see cref="SaveAsync"/>; the
/// author of the event is never notified, and two identical alerts for the same recipient make only one.
/// </summary>
public class Notifier(AppDbContext db, IHttpContextAccessor http)
{
    private readonly List<Notification> _pending = [];
    private ClaimsPrincipal? User => http.HttpContext?.User;
    /// <summary>Events of the periodic task: the author is "system", even when triggered by an Admin.</summary>
    public bool AsSystem { get; set; }
    private string Actor => AsSystem ? "system" : (User?.Identity?.Name ?? "system").ToLowerInvariant();

    private void Add(string type, string id, int perimeterId, string targetType, int targetId, string reference, string title, string ev)
    {
        id = id.Trim().ToLowerInvariant();
        if (type != Notification.ToManagers && (id == "" || (type == Notification.ToUser && id == Actor))) return;
        if (_pending.Any(n => n.RecipientType == type && n.RecipientId == id && n.TargetType == targetType && n.TargetId == targetId && n.Event == ev))
            return;
        _pending.Add(new Notification
        {
            RecipientType = type, RecipientId = id, PerimeterId = perimeterId, TargetType = targetType, TargetId = targetId,
            Reference = reference, Title = title.Length > 200 ? title[..200] : title, Event = ev,
            Actor = Actor, ActorDisplayName = AsSystem ? "S-Aloha" : User?.FindFirst("displayName")?.Value ?? User?.Identity?.Name ?? "system"
        });
    }

    /// <summary>An account (sAMAccountName).</summary>
    public void ToUser(Record r, string type, string? account, string ev)
    {
        if (!string.IsNullOrWhiteSpace(account)) Add(Notification.ToUser, account, r.PerimeterId, type, r.Id, r.Reference, r.Title, ev);
    }

    /// <summary>A named user or AD group (owner, RACI).</summary>
    public void ToPrincipal(Record r, string type, string? principalType, string? principalId, string ev)
    {
        if (string.IsNullOrWhiteSpace(principalId)) return;
        Add(principalType == "Group" ? Notification.ToGroup : Notification.ToUser, principalId, r.PerimeterId, type, r.Id, r.Reference, r.Title, ev);
    }

    /// <summary>The owner of the record (user or group).</summary>
    public void ToOwner(Record r, string type, string ev) => ToPrincipal(r, type, r.OwnerType, r.OwnerId, ev);

    /// <summary>The reporter (creator) of the record.</summary>
    public void ToCreator(Record r, string type, string ev) => ToUser(r, type, r.CreatedBy, ev);

    /// <summary>The managers of the record's perimeter (and the Admins).</summary>
    public void ToManagers(Record r, string type, string ev) =>
        Add(Notification.ToManagers, "", r.PerimeterId, type, r.Id, r.Reference, r.Title, ev);

    /// <summary>
    /// The managers of a perimeter (and the Admins), for an object that is not a record: a changed host key (CFG-53).
    /// </summary>
    public void ToManagers(int perimeterId, string type, int id, string reference, string title, string ev) =>
        Add(Notification.ToManagers, "", perimeterId, type, id, reference, title, ev);

    public async Task SaveAsync()
    {
        if (_pending.Count == 0) return;
        db.Notifications.AddRange(_pending);
        Observability.Telemetry.Notifications.Add(_pending.Count);
        _pending.Clear();
        await db.SaveChangesAsync();
    }
}

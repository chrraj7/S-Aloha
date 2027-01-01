using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Perimeters;

namespace Tafarina.Api.Core.Notifications;

/// <summary>
/// Mes notifications (SOC-21) : celles adressées à mon compte, à l'un de mes groupes AD, ou
/// aux gestionnaires d'un périmètre que je gère ; jamais pour un enregistrement que je ne
/// vois pas (SOC-23). Les 30 derniers jours, 50 au plus.
/// </summary>
[ApiController]
[Route("api/notifications")]
[Authorize(Policy = "User")]
public class NotificationsController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    private async Task<IQueryable<Notification>> MineAsync()
    {
        var me = User.MeKey();
        var groups = User.GroupKeys();
        var scope = await access.GetAsync();
        var all = scope.Global;
        var seen = scope.Ids.ToList();
        var managed = scope.ManagedIds.ToList();
        return Notification.VisibleTo(db, me, groups, all, seen, managed, DateTime.UtcNow.AddDays(-30));
    }

    /// <summary>
    /// Mes notifications, une par événement : reçue à plusieurs titres (comme A d'une action
    /// et comme gestionnaire), elle ne s'affiche et ne se compte qu'une fois.
    /// </summary>
    private async Task<List<(Notification N, bool Read)>> DistinctAsync()
    {
        var me = User.MeKey();
        var rows = await (await MineAsync()).OrderByDescending(n => n.CreatedAt).Take(300)
            .Select(n => new { N = n, Read = db.NotificationReads.Any(r => r.NotificationId == n.Id && r.User == me) })
            .ToListAsync();
        return rows.GroupBy(x => (x.N.TargetType, x.N.TargetId, x.N.Event))
            .Select(g => (g.First().N, g.Any(x => x.Read))).ToList();
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var mine = await DistinctAsync();
        return Ok(new
        {
            Unread = mine.Count(x => !x.Read),
            Items = mine.Take(50).Select(x => new
            {
                x.N.Id, x.N.TargetType, x.N.TargetId, x.N.Reference, x.N.Title, x.N.Event, x.N.ActorDisplayName, x.N.CreatedAt, x.Read
            })
        });
    }

    [HttpPost("{id:long}/read")]
    public async Task<IActionResult> Read(long id)
    {
        var me = User.MeKey();
        var mine = await MineAsync();
        var n = await mine.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.TargetType, x.TargetId, x.Event })
            .FirstOrDefaultAsync();
        if (n is null) return NotFound();
        // Le même événement reçu à plusieurs titres se lit d'un coup, sans charger 30 jours d'entités.
        var unreadIds = await mine
            .Where(x => x.TargetType == n.TargetType && x.TargetId == n.TargetId && x.Event == n.Event
                        && !db.NotificationReads.Any(r => r.NotificationId == x.Id && r.User == me))
            .Select(x => x.Id).ToListAsync();
        if (unreadIds.Count > 0)
        {
            db.NotificationReads.AddRange(unreadIds.Select(nid => new NotificationRead { NotificationId = nid, User = me }));
            await db.SaveChangesAsync();
        }
        return NoContent();
    }

    /// <summary>Relève tout de suite les événements datés (Admin ; la tâche périodique le fait seule).</summary>
    [HttpPost("run")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Run([FromServices] DatedEvents events) =>
        Ok(new { Events = await events.RunAsync(DateTime.UtcNow) });

    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll()
    {
        var me = User.MeKey();
        var mine = await MineAsync();
        var unreadIds = await mine
            .Where(n => !db.NotificationReads.Any(r => r.NotificationId == n.Id && r.User == me))
            .Select(n => n.Id).ToListAsync();
        foreach (var batch in unreadIds.Chunk(500))
        {
            db.NotificationReads.AddRange(batch.Select(id => new NotificationRead { NotificationId = id, User = me }));
            await db.SaveChangesAsync();
        }
        return NoContent();
    }
}

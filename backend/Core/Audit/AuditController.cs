using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Links;
using Tafarina.Api.Core.Perimeters;

namespace Tafarina.Api.Core.Audit;

/// <summary>
/// Historique d'un enregistrement (SOC-20), du plus récent au plus ancien. Il suit la
/// visibilité de la fiche (PER-05) : hors de ses périmètres, 404. Les types qui ne sont pas
/// des enregistrements (périmètres, paramètres) relèvent de l'Admin.
/// </summary>
[ApiController]
[Route("api/audit")]
[Authorize(Policy = "User")]
public class AuditController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    public const int DefaultPageSize = 100;
    public const int MaxPageSize = 500;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string type, [FromQuery] int id, [FromQuery] int page = 1, [FromQuery] int size = DefaultPageSize)
    {
        var scope = await access.GetAsync();
        if (!scope.Global)
        {
            var kind = ItemLinks.ByType(type);
            var target = kind is null ? null : await kind.Query(db).FirstOrDefaultAsync(t => t.Id == id);
            if (target is null || !scope.Sees(target)) return NotFound();
        }
        page = Math.Max(1, page);
        size = Math.Clamp(size, 1, MaxPageSize);
        var query = db.AuditEntries.AsNoTracking().Where(a => a.EntityType == type && a.EntityId == id);
        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();
        var entries = await query
            .OrderByDescending(a => a.At).ThenByDescending(a => a.Id)
            .Skip((page - 1) * size).Take(size)
            .Select(a => AuditEntryView.From(a)).ToListAsync();
        return Ok(await MaskLinksAsync(db, scope, entries));
    }

    /// <summary>Libellé d'une extrémité de lien que l'utilisateur ne voit pas, comme dans la liste des liens.</summary>
    public const string HiddenRecord = "Enregistrement d'un autre périmètre";

    /// <summary>
    /// PER-08 : une ligne « Lien ajouté » ou « Lien retiré » (lien inter-processus ou relation de CI) cite l'autre
    /// extrémité par sa référence ; d'un autre périmètre, elle ne la nomme pas. Une référence qui ne désigne plus aucun
    /// enregistrement reste telle quelle. Partagé avec la chronologie de la rédaction assistée, aux droits du demandeur (RED-05).
    /// </summary>
    public static async Task<List<AuditEntryView>> MaskLinksAsync(AppDbContext db, PerimeterScope scope, List<AuditEntryView> entries)
    {
        if (scope.Global) return entries;
        static bool IsLink(AuditEntryView a) => a.Action is AuditEntry.LinkAdded or AuditEntry.LinkRemoved;
        static string? Cited(AuditEntryView a) => a.Action == AuditEntry.LinkRemoved ? a.OldValue : a.NewValue;
        var hidden = new HashSet<string>();
        foreach (var group in entries.Where(IsLink).Select(Cited).OfType<string>().Distinct()
                     .GroupBy(r => ItemLinks.ByReference(r)))
        {
            if (group.Key is not { } kind) continue;
            var refs = group.ToList();
            foreach (var t in await kind.Query(db).Where(t => refs.Contains(t.Reference)).ToListAsync())
                if (!scope.Sees(t)) hidden.Add(t.Reference);
        }
        if (hidden.Count == 0) return entries;
        return entries.Select(a => !IsLink(a) || Cited(a) is not { } r || !hidden.Contains(r) ? a
            : a.Action == AuditEntry.LinkRemoved ? a with { OldValue = HiddenRecord } : a with { NewValue = HiddenRecord }).ToList();
    }
}

/// <summary>Conservation du journal : 3 ans par défaut (Audit:RetentionYears), purge quotidienne.</summary>
public class AuditRetention(IServiceScopeFactory scopes, IConfiguration config, ILogger<AuditRetention> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var years = config.GetValue("Audit:RetentionYears", 3);
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var limit = DateTime.UtcNow.AddYears(-years);
                var purged = await db.AuditEntries.Where(a => a.At < limit).ExecuteDeleteAsync(ct);
                if (purged > 0) logger.LogInformation("Journal d'audit : {Count} lignes de plus de {Years} ans purgées.", purged, years);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Journal d'audit : purge en échec.");
            }
            await Task.Delay(TimeSpan.FromDays(1), ct);
        }
    }
}

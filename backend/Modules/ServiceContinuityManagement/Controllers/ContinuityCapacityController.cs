using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Organisation;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Pilotage de la capacité de reconstruction (SCM-30, étapes 1a et 1b : SCM-34 et SCM-35) : gestionnaires, sur leurs
/// périmètres ; Admin, sur tous ou sur l'un d'eux. Calculé à chaque lecture.
/// </summary>
[ApiController]
[Route("api/continuity/capacity")]
[Authorize(Policy = "User")]
public class ContinuityCapacityController(AppDbContext db, PerimeterAccess access, OrganisationClock clock) : ControllerBase
{
    public const string Formula = "100 × Σ (poids × niveau) / (5 × Σ poids) ; poids 3 (Élevée), 2 (Moyenne), 1 (Faible)";

    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;

    /// <summary>
    /// Niveau de chaque service En service du champ : ceux qui sont rattachés à l'un des périmètres ou que supporte l'un de
    /// leurs CI (comme CAR-19) ; tous quand <paramref name="perimeters"/> est null.
    /// </summary>
    private async Task<List<ServiceReadiness>> RowsAsync(PerimeterScope scope, List<int>? perimeters)
    {
        var services = await db.Services.AsNoTracking().Where(s => s.Status == "En service").OrderBy(s => s.Title).ToListAsync();
        var preparations = await Resilience.PreparationAsync(db, scope, services, clock.Today);
        return services.Zip(preparations)
            .Where(x => perimeters is null || perimeters.Contains(x.First.PerimeterId) || x.Second.Perimeters.Overlaps(perimeters))
            .Select(x => ReconstructionCapacity.Of(x.First, x.Second)).ToList();
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? perimeter)
    {
        var scope = await access.GetAsync();
        // Gestionnaires seulement (PER-09) ; l'Admin sans périmètre choisi voit l'ensemble.
        List<int>? managed = scope.Global && perimeter is null ? null
            : (perimeter is { } only ? (scope.ManagerOn(only) ? [only] : []) : scope.ManagedIds).ToList();
        if (managed is { Count: 0 }) return Forbid();

        var rows = await RowsAsync(scope, managed);
        var index = ReconstructionCapacity.Index(rows);
        // SCM-35 : l'objectif est celui d'un périmètre ; l'ensemble ou plusieurs périmètres n'en ont pas.
        var target = managed is [var one]
            ? await db.ReconstructionCapacityTargets.AsNoTracking().FirstOrDefaultAsync(t => t.PerimeterId == one) : null;

        return Ok(new
        {
            Index = index,
            WeightedLevel = ReconstructionCapacity.WeightedLevel(rows),
            HighIndex = ReconstructionCapacity.Index(rows.Where(r => r.Criticality == "Élevée")),
            Formula,
            Target = target is null ? null : CapacityTargetView.From(target, index, clock.Today),
            ByLevel = Enumerable.Range(0, 6).Select(l => new { Level = l, Name = ReconstructionCapacity.LevelNames[l], Count = rows.Count(r => r.Level == l) }),
            ByCriticality = new[] { "Élevée", "Moyenne", "Faible" }.Select(c => new
            {
                Criticality = c, Counts = Enumerable.Range(0, 6).Select(l => rows.Count(r => r.Criticality == c && r.Level == l)),
            }),
            Services = rows.OrderByDescending(r => ReconstructionCapacity.Weight(r.Criticality)).ThenBy(r => r.Level)
                .ThenBy(r => r.RtoHours ?? int.MaxValue).ThenBy(r => r.Title),
        });
    }

    /// <summary>
    /// Le périmètre visé par une écriture de l'objectif : à nommer (400), géré par le demandeur (403 sinon ; l'Admin les
    /// gère tous), existant et non supprimé (404).
    /// </summary>
    private async Task<(PerimeterScope Scope, IActionResult? Refusal)> TargetPerimeterAsync(int? perimeter)
    {
        var scope = await access.GetAsync();
        if (perimeter is not { } id) return (scope, BadRequest(new { message = "Choisir le périmètre de l'objectif." }));
        if (!scope.ManagerOn(id)) return (scope, Forbid());
        if (!await db.Perimeters.AnyAsync(p => p.Id == id && p.DeletedAt == null)) return (scope, NotFound());
        return (scope, null);
    }

    /// <summary>
    /// SCM-35 : un gestionnaire fixe l'objectif de son périmètre, un indice visé de 1 à 100 et une échéance, aujourd'hui au
    /// plus tôt (heure de l'organisation, ORG-11). Un nouvel objectif remplace le précédent.
    /// </summary>
    [HttpPut("target")]
    public async Task<IActionResult> PutTarget([FromQuery] int? perimeter, CapacityTargetDto dto)
    {
        var (scope, refusal) = await TargetPerimeterAsync(perimeter);
        if (refusal is not null) return refusal;
        if (dto.Index is not { } index || index is < 1 or > 100)
            return BadRequest(new { message = "Indice visé : un entier de 1 à 100." });
        if (dto.DueOn is not { } dueOn) return BadRequest(new { message = "Donner l'échéance de l'objectif." });
        var day = DateTime.SpecifyKind(dueOn.Date, DateTimeKind.Utc);
        if (day < clock.Today) return BadRequest(new { message = "L'échéance de l'objectif ne peut pas être dans le passé." });

        var target = await db.ReconstructionCapacityTargets.FirstOrDefaultAsync(t => t.PerimeterId == perimeter);
        if (target is null) db.ReconstructionCapacityTargets.Add(target = new ReconstructionCapacityTarget { PerimeterId = perimeter!.Value });
        (target.Index, target.DueOn) = (index, day);
        (target.UpdatedBy, target.UpdatedByDisplayName, target.UpdatedAt) = (Me, MyDisplay, DateTime.UtcNow);
        await db.SaveChangesAsync();

        var current = ReconstructionCapacity.Index(await RowsAsync(scope, [perimeter!.Value]));
        return Ok(CapacityTargetView.From(target, current, clock.Today));
    }

    /// <summary>SCM-35 : retirer l'objectif d'un périmètre ; sans objectif, rien à faire (204 aussi).</summary>
    [HttpDelete("target")]
    public async Task<IActionResult> DeleteTarget([FromQuery] int? perimeter)
    {
        var (_, refusal) = await TargetPerimeterAsync(perimeter);
        if (refusal is not null) return refusal;
        await db.ReconstructionCapacityTargets.Where(t => t.PerimeterId == perimeter).ExecuteDeleteAsync();
        return NoContent();
    }
}

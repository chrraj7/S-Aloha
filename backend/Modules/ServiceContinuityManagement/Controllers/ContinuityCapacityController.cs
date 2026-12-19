using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Organisation;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Pilotage de la capacité de reconstruction (SCM-30, étape 1a : SCM-34 et SCM-35) : gestionnaires, sur leurs périmètres ;
/// Admin, sur tous ou sur l'un d'eux. Calculé à chaque lecture.
/// </summary>
[ApiController]
[Route("api/continuity/capacity")]
[Authorize(Policy = "User")]
public class ContinuityCapacityController(AppDbContext db, PerimeterAccess access, OrganisationClock clock) : ControllerBase
{
    public const string Formula = "100 × Σ (poids × niveau) / (5 × Σ poids) ; poids 3 (Élevée), 2 (Moyenne), 1 (Faible)";

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? perimeter)
    {
        var scope = await access.GetAsync();
        // Gestionnaires seulement (PER-09) ; l'Admin sans périmètre choisi voit l'ensemble.
        List<int>? managed = scope.Global && perimeter is null ? null
            : (perimeter is { } only ? (scope.ManagerOn(only) ? [only] : []) : scope.ManagedIds).ToList();
        if (managed is { Count: 0 }) return Forbid();

        var services = await db.Services.AsNoTracking().Where(s => s.Status == "En service").OrderBy(s => s.Title).ToListAsync();
        var preparations = await Resilience.PreparationAsync(db, scope, services, clock.Today);
        // Les services d'un périmètre : ceux qui lui sont rattachés ou que supporte l'un de ses CI (comme CAR-19).
        var rows = services.Zip(preparations)
            .Where(x => managed is null || managed.Contains(x.First.PerimeterId) || x.Second.Perimeters.Overlaps(managed))
            .Select(x => ReconstructionCapacity.Of(x.First, x.Second)).ToList();

        return Ok(new
        {
            Index = ReconstructionCapacity.Index(rows),
            WeightedLevel = ReconstructionCapacity.WeightedLevel(rows),
            HighIndex = ReconstructionCapacity.Index(rows.Where(r => r.Criticality == "Élevée")),
            Formula,
            ByLevel = Enumerable.Range(0, 6).Select(l => new { Level = l, Name = ReconstructionCapacity.LevelNames[l], Count = rows.Count(r => r.Level == l) }),
            ByCriticality = new[] { "Élevée", "Moyenne", "Faible" }.Select(c => new
            {
                Criticality = c, Counts = Enumerable.Range(0, 6).Select(l => rows.Count(r => r.Criticality == c && r.Level == l)),
            }),
            Services = rows.OrderByDescending(r => ReconstructionCapacity.Weight(r.Criticality)).ThenBy(r => r.Level)
                .ThenBy(r => r.RtoHours ?? int.MaxValue).ThenBy(r => r.Title),
        });
    }
}

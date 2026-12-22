using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Organisation;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Core.Records;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Pilotage de la capacité de reconstruction (SCM-30, étapes 1a à 1f : SCM-31, SCM-32, SCM-34 à SCM-36) : gestionnaires, sur leurs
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
    /// Niveau de chaque service En service du champ, avec le gain d'indice de son prochain niveau (SCM-36) : ceux qui sont rattachés à l'un des périmètres ou que supporte l'un de
    /// leurs CI (comme CAR-19) ; tous quand <paramref name="perimeters"/> est null.
    /// </summary>
    private async Task<List<ServiceReadiness>> RowsAsync(PerimeterScope scope, List<int>? perimeters)
    {
        var services = await db.Services.AsNoTracking().Where(s => s.Status == "En service").OrderBy(s => s.Title).ToListAsync();
        var preparations = await Resilience.PreparationAsync(db, scope, services, clock.Today);
        var inField = services.Zip(preparations)
            .Where(x => perimeters is null || perimeters.Contains(x.First.PerimeterId) || x.Second.Perimeters.Overlaps(perimeters)).ToList();
        // SCM-34, SCM-37 : la dernière épreuve de chaque service, et ce qui est survenu depuis.
        var proofs = await ExerciseProofs.LastAsync(db, inField.Select(x => x.First.Id).ToList());
        var causes = await ExerciseProofs.CausesAsync(db, proofs);
        return ReconstructionCapacity.WithGains(inField.Select(x => ReconstructionCapacity.Of(x.First, x.Second, proofs.GetValueOrDefault(x.First.Id),
            clock.Today, causes.GetValueOrDefault(x.First.Id) is { Count: > 0 })).ToList());
    }

    /// <summary>
    /// Champ d'une lecture : gestionnaires seulement (PER-09), sur leurs périmètres ou sur celui qu'ils nomment ; l'Admin sans
    /// périmètre choisi voit l'ensemble (null). Une liste vide : rien à lire, 403.
    /// </summary>
    private static List<int>? Field(PerimeterScope scope, int? perimeter) => scope.Global && perimeter is null ? null
        : (perimeter is { } only ? (scope.ManagerOn(only) ? [only] : []) : scope.ManagedIds).ToList();

    /// <summary>SCM-36 : par criticité, puis du niveau le plus bas au plus haut, puis par RTO cible le plus court.</summary>
    private static IEnumerable<ServiceReadiness> Ordered(IEnumerable<ServiceReadiness> rows) =>
        rows.OrderByDescending(r => ReconstructionCapacity.Weight(r.Criticality)).ThenBy(r => r.Level)
            .ThenBy(r => r.RtoHours ?? int.MaxValue).ThenBy(r => r.Title);

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? perimeter)
    {
        var scope = await access.GetAsync();
        var managed = Field(scope, perimeter);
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
            Services = Ordered(rows),
        });
    }

    /// <summary>
    /// SCM-31 : les services En service du champ, avec leur niveau et ce qui leur manque, filtrés par criticité et par
    /// niveau ; <c>?format=csv</c> : le même tableau, ouvert tel quel par Excel. Le dernier temps de reprise mesuré et les
    /// écarts attendent les exercices.
    /// </summary>
    [HttpGet("services")]
    public async Task<IActionResult> Services([FromQuery] int? perimeter, [FromQuery] string? criticality, [FromQuery] int? level,
        [FromQuery] string? format)
    {
        var scope = await access.GetAsync();
        var managed = Field(scope, perimeter);
        if (managed is { Count: 0 }) return Forbid();
        if (criticality is not null && criticality is not ("Élevée" or "Moyenne" or "Faible"))
            return BadRequest(new { message = "Criticité inconnue : Élevée, Moyenne ou Faible." });
        if (level is < 0 or > 5) return BadRequest(new { message = "Niveau inconnu : de 0 à 5." });

        var all = await RowsAsync(scope, managed);
        var rows = Ordered(all.Where(r => (criticality is null || r.Criticality == criticality) && (level is null || r.Level == level))).ToList();
        if (format != "csv") return Ok(new { Total = all.Count, Services = rows });

        static string Number(int? v) => v?.ToString(CultureInfo.InvariantCulture) ?? "";
        var csv = new StringBuilder().Line("Référence", "Service", "Criticité", "Niveau", "Nom du niveau", "RTO cible (heures)", "RPO cible (heures)",
            "Durée estimée (heures)", "Ce qui manque pour le niveau suivant", "Gain d'indice du niveau suivant", "Dernière épreuve",
            "Temps de reprise mesuré (heures)", "Écarts", "Preuve à confirmer");
        foreach (var r in rows)
            csv.Line(CsvExport.Cell(r.Reference), CsvExport.Cell(r.Title), CsvExport.Cell(r.Criticality), Number(r.Level), CsvExport.Cell(r.LevelName),
                Number(r.RtoHours), Number(r.RpoHours), r.EstimatedHours?.ToString("0.#", CultureInfo.GetCultureInfo("fr-FR")) ?? "",
                CsvExport.Cell(string.Join(" ", r.Missing)), r.NextLevelGain?.ToString("0.#", CultureInfo.GetCultureInfo("fr-FR")) ?? "",
                r.LastProofOn is { } on ? $"{on:dd/MM/yyyy} ({r.LastProofFormat})" : "", r.LastRecoveryHours?.ToString("0.#", CultureInfo.GetCultureInfo("fr-FR")) ?? "",
                CsvExport.Cell(string.Join(" ", r.Gaps)), r.ProofToConfirm ? "oui" : "");
        return File(CsvExport.Bytes(csv), CsvExport.ContentType, "s-aloha-capacite-de-reconstruction.csv");
    }

    /// <summary>
    /// SCM-32 : l'évolution du champ, relevé par relevé, sur <paramref name="months"/> mois : l'indice de chaque semaine,
    /// recalculé depuis ses lignes, sa répartition par niveau, le niveau de chaque service semaine après semaine, et l'écart
    /// entre le dernier relevé et celui d'au moins trois mois plus tôt. Le passé d'avant le premier relevé ne se reconstitue pas.
    /// </summary>
    [HttpGet("history")]
    public async Task<IActionResult> History([FromQuery] int? perimeter, [FromQuery] int months = 12)
    {
        var scope = await access.GetAsync();
        var managed = Field(scope, perimeter);
        if (managed is { Count: 0 }) return Forbid();
        if (months is < 1 or > 60) return BadRequest(new { message = "Période : de 1 à 60 mois." });

        var from = CapacitySnapshots.WeekOf(clock.Today).AddMonths(-months);
        var rows = (await db.ReconstructionCapacitySnapshots.AsNoTracking().Where(s => s.WeekOf >= from).OrderBy(s => s.WeekOf).ToListAsync())
            .Where(s => managed is null || s.Perimeters.Any(managed.Contains)).ToList();
        var weeks = rows.GroupBy(s => s.WeekOf).OrderBy(g => g.Key).Select(g =>
        {
            var services = g.Select(s => s.AsReadiness()).ToList();
            return new
            {
                WeekOf = g.Key, Index = ReconstructionCapacity.Index(services), WeightedLevel = ReconstructionCapacity.WeightedLevel(services),
                Services = services.Count, ByLevel = Enumerable.Range(0, 6).Select(l => services.Count(s => s.Level == l)).ToList(),
                FormulaVersion = g.Max(s => s.FormulaVersion),
            };
        }).ToList();
        var latest = weeks.LastOrDefault();
        var earlier = latest is null ? null : weeks.LastOrDefault(w => w.WeekOf <= latest.WeekOf.AddMonths(-3));
        var target = managed is [var one]
            ? await db.ReconstructionCapacityTargets.AsNoTracking().FirstOrDefaultAsync(t => t.PerimeterId == one) : null;

        return Ok(new
        {
            Weeks = weeks,
            Comparison = earlier is null ? null : new { earlier.WeekOf, earlier.Index, Gap = latest!.Index - earlier.Index },
            Target = target is null ? null : new { target.Index, target.DueOn },
            // Chaque service sous son dernier nom relevé, un niveau par semaine de « weeks », null quand il n'y figurait pas.
            Services = rows.GroupBy(s => s.ServiceId).Select(g => new
            {
                Id = g.Key, Reference = g.Last().ServiceReference, Title = g.Last().ServiceTitle, g.Last().Criticality,
                Levels = weeks.Select(w => g.FirstOrDefault(s => s.WeekOf == w.WeekOf)?.Level).ToList(),
            }).OrderByDescending(s => ReconstructionCapacity.Weight(s.Criticality)).ThenBy(s => s.Title).ToList(),
        });
    }

    /// <summary>
    /// SCM-36 : l'indice qu'on obtiendrait en portant un ou plusieurs services du champ à un niveau choisi, et l'écart à
    /// l'objectif du périmètre s'il en a un. Un calcul : rien n'est enregistré.
    /// </summary>
    [HttpPost("simulation")]
    public async Task<IActionResult> Simulate([FromQuery] int? perimeter, CapacitySimulationDto dto)
    {
        var scope = await access.GetAsync();
        var managed = Field(scope, perimeter);
        if (managed is { Count: 0 }) return Forbid();
        if (dto.Levels is not { Count: > 0 } asked) return BadRequest(new { message = "Donner au moins un service et son niveau simulé." });
        if (asked.Any(l => l.ServiceId is null || l.Level is not (>= 0 and <= 5)))
            return BadRequest(new { message = "Chaque ligne donne un service et un niveau de 0 à 5." });
        if (asked.GroupBy(l => l.ServiceId).Any(g => g.Count() > 1)) return BadRequest(new { message = "Un service ne se simule qu'à un seul niveau." });

        var rows = await RowsAsync(scope, managed);
        var levels = asked.ToDictionary(l => l.ServiceId!.Value, l => l.Level!.Value);
        if (levels.Keys.Except(rows.Select(r => r.Id)).Any())
            return BadRequest(new { message = "Un service simulé n'est pas En service dans ce champ." });

        var index = ReconstructionCapacity.Index(rows);
        var simulated = ReconstructionCapacity.Simulate(rows, levels);
        var simulatedIndex = ReconstructionCapacity.Index(simulated);
        var target = managed is [var one]
            ? await db.ReconstructionCapacityTargets.AsNoTracking().FirstOrDefaultAsync(t => t.PerimeterId == one) : null;
        return Ok(new
        {
            Index = index,
            SimulatedIndex = simulatedIndex,
            Gain = simulatedIndex - index,
            SimulatedWeightedLevel = ReconstructionCapacity.WeightedLevel(simulated),
            Target = target is null ? null : new { target.Index, target.DueOn, Gap = index - target.Index, SimulatedGap = simulatedIndex - target.Index },
            Services = rows.Where(r => levels.ContainsKey(r.Id))
                .Select(r => new { r.Id, r.Reference, r.Title, r.Criticality, r.Level, SimulatedLevel = levels[r.Id] }),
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

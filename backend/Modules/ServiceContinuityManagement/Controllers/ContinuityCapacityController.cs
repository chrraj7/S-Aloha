using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;
using Tafarina.Api.Modules.ComplianceAssessment;
using Tafarina.Api.Modules.ContinualImprovement;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Pilotage de la capacité de reconstruction (SCM-30, étapes 1a à 1f : SCM-31, SCM-32, SCM-34 à SCM-36 ; opérations en cours, SCM-25 ; preuves, SCM-37 ; périmètres exercés en crise, SCM-21 ; constats sans suite et suites en retard, SCM-07 ; déclaré de la dernière évaluation NIS 2 validée, NIS-10) : gestionnaires, sur leurs
/// périmètres ; Admin, sur tous ou sur l'un d'eux. Calculé à chaque lecture.
/// </summary>
[ApiController]
[Route("api/continuity/capacity")]
[Authorize(Policy = "User")]
public class ContinuityCapacityController(AppDbContext db, PerimeterAccess access, OrganisationClock clock) : ControllerBase
{
    /// <summary>PER-08 : une suite en retard d'un périmètre que le lecteur ne voit pas, comptée sans être nommée.</summary>
    public const string HiddenImprovement = "Amélioration d'un autre périmètre";

    public const string Formula = "100 × Σ (poids × niveau) / (5 × Σ poids) ; poids 3 (Élevée), 2 (Moyenne), 1 (Faible)";

    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;

    /// <summary>Les services du champ et leur niveau, à la date du jour de l'organisation.</summary>
    private Task<List<ServiceReadiness>> RowsAsync(PerimeterScope scope, List<int>? perimeters) => ReconstructionCapacity.RowsAsync(db, scope, perimeters, clock.Today);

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

    /// <summary>
    /// SCM-30, SCM-41 : le taux de préparation du périmètre lu, sur l'état qu'il tient ou qu'il suit ; pour l'ensemble, celui
    /// de l'organisation ; null sur plusieurs périmètres.
    /// </summary>
    private async Task<object?> PreparationAsync(List<int>? managed)
    {
        if (managed is { Count: not 1 }) return null;
        var perimeter = managed is [var one] ? one : Perimeter.DefaultId;
        var holder = PreparationStates.Holder(perimeter, await ContinuitySettings.ReadAsync(db));
        var points = await PreparationStates.ReadAsync(db, holder, clock.Today, false);
        return new { Rate = PreparationStates.Rate(points), ToReview = points.Count(p => p.Effective == PreparationState.ToReview), Follows = holder != perimeter };
    }

    /// <summary>
    /// SCM-30, SCM-25 : les opérations en cours du champ, exercices et activations réelles, de la plus ancienne partie à la plus
    /// récente : avancement (étapes faites sur celles du plan), services repris sur ceux visés, et reprise projetée, celle du
    /// dernier service visé encore à reprendre, calculée comme au tableau de conduite. <c>Incomplete</c> : une étape restante n'a
    /// pas de durée, la reprise projetée est un minimum.
    /// </summary>
    private async Task<List<object>> OperationsAsync(PerimeterScope scope, List<int>? managed)
    {
        var exercises = await db.ContinuityExercises.AsNoTracking().Include(x => x.Services).ThenInclude(s => s.Service)
            .Where(x => x.Status == "En cours" && (managed == null || managed.Contains(x.PerimeterId)))
            .OrderBy(x => x.StartedAt).ThenBy(x => x.Id).ToListAsync();
        var ids = exercises.Select(x => x.Id).ToList();
        var steps = (await db.ExerciseSteps.AsNoTracking().Where(s => ids.Contains(s.ExerciseId)).ToListAsync()).ToLookup(s => s.ExerciseId);
        var now = clock.UtcNow;
        return exercises.Select(e =>
        {
            var table = ExerciseConductTable.Of(e, steps[e.Id].ToList(), now, scope);
            var pending = table.Services.Where(s => s.ProjectedAt is not null).ToList();
            return (object)new
            {
                e.Id, e.Reference, e.Title, e.Format, Real = e.Format == ContinuityExercise.RealActivation, e.StartedAt, table.Done, table.Total,
                Aimed = table.Services.Count, Recovered = table.Services.Count(s => s.RecoveredAt is not null),
                AtRisk = table.Services.Count(s => s.State is "en risque" or "dépassé"),
                ProjectedAt = pending.Count == 0 ? null : pending.Max(s => s.ProjectedAt), Incomplete = pending.Any(s => s.Incomplete),
            };
        }).ToList();
    }

    /// <summary>
    /// SCM-30, SCM-37 : les preuves du champ — les services qu'on attend éprouvés (un RTO cible, SCM-21), ceux dont la dernière
    /// épreuve date de moins de 12 mois, ceux dont elle a tenu le RTO cible, et ceux dont la preuve est à confirmer. Un
    /// comptage des lignes déjà calculées : rien n'est relu. Les éprouvés se comptent parmi les attendus, comme la
    /// couverture des indicateurs (SCM-33, <c>Proven</c>).
    /// </summary>
    private static object Proofs(List<ServiceReadiness> rows, DateTime today)
    {
        var recent = rows.Where(r => r.RtoHours is not null && r.LastProofOn > today.AddMonths(-12)).ToList();
        return new
        {
            Expected = rows.Count(r => r.RtoHours is not null), Proven = recent.Count,
            WithinRto = recent.Count(r => r.LastRecoveryHours <= r.RtoHours), ToConfirm = rows.Count(r => r.ProofToConfirm),
        };
    }

    /// <summary>
    /// SCM-30, SCM-21 : les périmètres du champ exercés en crise depuis 12 mois — une Crise Réalisée ou Close, tout format
    /// confondu, comptée à sa date de réalisation, comme la relance « Crise à exercer » de SCM-21 — et ceux qui ne l'ont pas
    /// été, chacun avec la date de sa dernière Crise (null : jamais).
    /// </summary>
    private async Task<object> CrisesAsync(List<int>? managed)
    {
        var year = clock.Today.AddMonths(-12);
        var perimeters = await db.Perimeters.AsNoTracking().Where(p => p.DeletedAt == null && (managed == null || managed.Contains(p.Id)))
            .OrderBy(p => p.Name).Select(p => new { p.Id, p.Name }).ToListAsync();
        var ids = perimeters.Select(p => p.Id).ToList();
        var last = (await db.ContinuityExercises.AsNoTracking()
                .Where(e => e.Type == "Crise" && (e.Status == "Réalisé" || e.Status == "Clos") && ids.Contains(e.PerimeterId))
                .GroupBy(e => e.PerimeterId).Select(g => new { g.Key, On = g.Max(e => e.PerformedOn) }).ToListAsync())
            .ToDictionary(x => x.Key, x => x.On);
        var missing = perimeters.Where(p => !(last.GetValueOrDefault(p.Id) > year))
            .Select(p => new { p.Id, p.Name, LastCrisisOn = last.GetValueOrDefault(p.Id) }).ToList();
        return new { Perimeters = perimeters.Count, Exercised = perimeters.Count - missing.Count, Missing = missing };
    }

    /// <summary>
    /// SCM-30, SCM-07 : les constats sans suite et les suites en retard du champ, comptés comme aux indicateurs (SCM-33) et à la
    /// preuve NIS 2 (SCM-24) : les constats des exercices non annulés qui n'ont pas de suite, chaque exercice avec le nombre des
    /// siens ; les améliorations reliées à un constat dont l'échéance est passée, ni Réalisées ni Abandonnées. Le constat garde
    /// une copie de sa cible, qui ne suit pas un déplacement de l'amélioration : celle d'un périmètre que le lecteur ne voit
    /// pas compte toujours, comme aux indicateurs, mais n'est ni nommée ni datée, et ne mène nulle part (PER-07, PER-08).
    /// </summary>
    private async Task<object> FindingsAsync(PerimeterScope scope, List<int>? managed)
    {
        var exercises = await db.ContinuityExercises.AsNoTracking().Where(e => e.Status != "Annulé" && (managed == null || managed.Contains(e.PerimeterId)))
            .Select(e => new { e.Id, e.Reference, e.Title }).ToListAsync();
        var ids = exercises.Select(e => e.Id).ToList();
        var findings = await db.ExerciseFindings.AsNoTracking().Where(f => ids.Contains(f.ExerciseId))
            .Select(f => new { f.ExerciseId, f.FollowUp, f.LinkedType, f.LinkedId }).ToListAsync();
        var open = findings.Where(f => f.FollowUp == null).GroupBy(f => f.ExerciseId).ToDictionary(g => g.Key, g => g.Count());
        var linked = findings.Where(f => f.LinkedType == "improvement" && f.LinkedId != null).Select(f => f.LinkedId!.Value).Distinct().ToList();
        var today = clock.Today;
        var late = linked.Count == 0 ? [] : await db.Improvements.AsNoTracking()
            .Where(i => linked.Contains(i.Id) && i.DueDate < today && !Improvement.Done.Contains(i.Status))
            .OrderBy(i => i.DueDate).ThenBy(i => i.Reference).Select(i => new { i.Id, i.Reference, i.Title, i.DueDate, i.PerimeterId }).ToListAsync();
        var improvements = late.Select(i => scope.Sees(i.PerimeterId)
            ? new { i.Id, i.Reference, i.Title, DueDate = (DateTime?)i.DueDate, Hidden = false }
            : new { Id = 0, Reference = "", Title = HiddenImprovement, DueDate = (DateTime?)null, Hidden = true }).ToList();
        return new
        {
            Open = open.Values.Sum(),
            Exercises = exercises.Where(e => open.ContainsKey(e.Id)).OrderBy(e => e.Reference)
                .Select(e => new { e.Id, e.Reference, e.Title, Open = open[e.Id] }).ToList(),
            Late = late.Count, Improvements = improvements,
        };
    }

    /// <summary>
    /// SCM-30 : les thématiques NIS 2 dont le poste de pilotage montre le déclaré, à côté du calculé — la continuité, la crise et
    /// les exercices, dans cet ordre. Comparées comme la preuve de la résilience (<see cref="ResilienceEvidence"/>) : une
    /// structure importée peut écrire un nom autrement (casse, espaces).
    /// </summary>
    public static readonly string[] DeclaredThemes = ["Continuité et reprise d'activité", "Gestion de crise", "Exercices, tests et entraînements"];

    /// <summary>
    /// SCM-30, NIS-10 : le déclaré — pour chaque périmètre du champ, sa dernière évaluation NIS 2 validée et, pour chacune des
    /// thématiques de <see cref="DeclaredThemes"/>, son score, calculé comme la synthèse de l'évaluation sur les exigences
    /// figées à la validation (NIS-18) ; null sans réponse notée ou sans exigence de la thématique. Un périmètre sans évaluation
    /// validée figure avec <c>Assessment</c> à null : le poste de pilotage dit qu'il n'a rien déclaré. <c>Index</c> est l'indice
    /// du périmètre, celui qu'on lit en le choisissant (SCM-35) ; <c>Percent</c>, le score de ces thématiques ensemble, chaque
    /// exigence notée pesant autant (NIS-10), et non la moyenne de leurs scores.
    /// </summary>
    private async Task<List<object>> DeclaredAsync(List<int>? managed, List<ServiceReadiness> rows)
    {
        var perimeters = await db.Perimeters.AsNoTracking().Where(p => p.DeletedAt == null && (managed == null || managed.Contains(p.Id)))
            .OrderBy(p => p.Name).Select(p => new { p.Id, p.Name }).ToListAsync();
        var ids = perimeters.Select(p => p.Id).ToList();
        var validated = await db.Assessments.AsNoTracking().Where(a => a.Status == "Validée" && ids.Contains(a.PerimeterId))
            .OrderByDescending(a => a.ValidatedAt).ThenByDescending(a => a.Id).ToListAsync();
        var last = validated.GroupBy(a => a.PerimeterId).ToDictionary(g => g.Key, g => g.First());
        var lastIds = last.Values.Select(a => a.Id).ToList();
        var responses = (await db.AssessmentResponses.AsNoTracking().Where(r => lastIds.Contains(r.AssessmentId)).ToListAsync())
            .ToLookup(r => r.AssessmentId);
        var declared = new List<object>();
        foreach (var p in perimeters)
        {
            var index = ReconstructionCapacity.Index(rows.Where(r => r.CountsIn(p.Id)));
            if (!last.TryGetValue(p.Id, out var a))
            {
                declared.Add(new { PerimeterId = p.Id, PerimeterName = p.Name, Index = index, Percent = (double?)null, Assessment = (object?)null, Themes = Array.Empty<object>() });
                continue;
            }
            var requirements = await AssessmentReferential.RequirementsAsync(db, a);
            var scores = responses[a.Id].ToDictionary(r => r.RequirementId, r => r.NotApplicable ? null : r.Score);
            var themes = DeclaredThemes.Select(StructureFile.Norm).ToHashSet();
            declared.Add(new
            {
                PerimeterId = p.Id, PerimeterName = p.Name, Index = index,
                Percent = Scoring.Percent(requirements.Where(r => themes.Contains(StructureFile.Norm(r.Theme))).Select(r => scores.GetValueOrDefault(r.Id))),
                Assessment = (object?)new { a.Id, a.Reference, a.Title, a.ValidatedAt },
                Themes = DeclaredThemes.Select(theme =>
                {
                    var own = requirements.Where(r => StructureFile.Norm(r.Theme) == StructureFile.Norm(theme)).ToList();
                    return (object)new
                    {
                        Theme = theme, Percent = Scoring.Percent(own.Select(r => scores.GetValueOrDefault(r.Id))),
                        Applicable = own.Count, Rated = own.Count(r => scores.GetValueOrDefault(r.Id) is not null),
                    };
                }).ToArray(),
            });
        }
        return declared;
    }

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
            Operations = await OperationsAsync(scope, managed),
            Proofs = Proofs(rows, clock.Today),
            Crises = await CrisesAsync(managed),
            Findings = await FindingsAsync(scope, managed),
            Declared = await DeclaredAsync(managed, rows),
            Preparation = await PreparationAsync(managed),
            // SCM-30, SCM-42 : l'âge du dernier dossier hors ligne du périmètre lu.
            OfflineKit = managed is [var kitOf] ? await OfflineKit.AgeAsync(db, kitOf, clock.Today, clock.Zone) : null,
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
        return File(CsvExport.Bytes(csv), CsvExport.ContentType, "tafarina-capacite-de-reconstruction.csv");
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
            SimulatedHighIndex = ReconstructionCapacity.Index(simulated.Where(r => r.Criticality == "Élevée")),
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

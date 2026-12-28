using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Programme annuel des exercices (F20, étape 3c : SCM-10), sur les périmètres que l'on voit ou sur l'un d'eux : les
/// exercices de l'année par date prévue, le taux de réalisation, ce que chaque service et chaque périmètre a exercé en
/// dernier, les natures de scénario jouées, le taux de participation. Calculé à chaque lecture.
/// </summary>
[ApiController]
[Route("api/continuity-exercises/programme")]
[Authorize(Policy = "User")]
public class ExerciseProgrammeController(AppDbContext db, PerimeterAccess access, OrganisationClock clock) : ControllerBase
{
    private static readonly string[] Done = ["Réalisé", "Clos"];

    /// <summary>
    /// SCM-10, SCM-33 : participants présents / participants désignés, comme au reporting (décision du mainteneur du
    /// 2026-12-22). Un participant dont la présence n'a pas été notée compte parmi les désignés, pas parmi les présents ;
    /// null sans participant.
    /// </summary>
    public static int? ParticipationRate(IReadOnlyCollection<ExerciseParticipant> designated) => designated.Count == 0 ? null
        : (int)Math.Round(100m * designated.Count(p => p.Present == true) / designated.Count, MidpointRounding.AwayFromZero);

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? year, [FromQuery] int? perimeter, [FromQuery] string? format)
    {
        var scope = await access.GetAsync();
        if (perimeter is { } only && !scope.Sees(only)) return Forbid();
        var today = clock.Today;
        var y = year ?? today.Year;
        if (y is < 2000 or > 2100) return BadRequest(new { message = "Année hors bornes." });
        // Le champ : le périmètre choisi, ou ceux que l'on voit ; null : tous (Admin).
        List<int>? field = perimeter is { } one ? [one] : scope.Global ? null : scope.Ids.ToList();

        var exercises = await db.ContinuityExercises.AsNoTracking().Include(e => e.Participants).Include(e => e.Services)
            .Where(e => field == null || field.Contains(e.PerimeterId)).AsSplitQuery().ToListAsync();
        bool Late(ContinuityExercise e) => e.PlannedOn < today && !Done.Contains(e.Status) && e.Status != "Annulé";
        var planned = exercises.Where(e => e.Format != ContinuityExercise.RealActivation && e.PlannedOn?.Year == y)
            .OrderBy(e => e.PlannedOn).ThenBy(e => e.Reference).ToList();

        if (format == "csv")
        {
            var csv = new StringBuilder().Line("Programme des exercices", y.ToString())
                .Line("Référence", "Titre", "Type", "Format", "Nature du scénario", "Date prévue", "Statut", "Réalisé le", "En retard");
            foreach (var e in planned)
                csv.Line(CsvExport.Cell(e.Reference), CsvExport.Cell(e.Title), CsvExport.Cell(e.Type), CsvExport.Cell(e.Format), CsvExport.Cell(e.ScenarioKind),
                    $"{e.PlannedOn:dd/MM/yyyy}", CsvExport.Cell(e.Status), e.PerformedOn is { } d ? $"{d:dd/MM/yyyy}" : "", Late(e) ? "oui" : "");
            return File(CsvExport.Bytes(csv), CsvExport.ContentType, $"tafarina-programme-exercices-{y}.csv");
        }

        var realized = exercises.Where(e => Done.Contains(e.Status) && e.PerformedOn is not null).ToList();
        var cancelled = planned.Count(e => e.Status == "Annulé");
        var done = planned.Count(e => Done.Contains(e.Status));
        // Participation : sur les exercices de l'année réalisés, les présents parmi les participants désignés.
        var designated = planned.Where(e => Done.Contains(e.Status)).SelectMany(e => e.Participants).ToList();

        // Dernière Reprise de chaque service : toute Reprise réalisée le compte, d'où qu'elle vienne ; on ne la nomme que si on la voit.
        var services = await db.Services.AsNoTracking().Where(s => s.Status == "En service" && s.RtoHours != null && (field == null || field.Contains(s.PerimeterId)))
            .OrderBy(s => s.Title).Select(s => new { s.Id, s.Reference, s.Title, s.Criticality, s.RtoHours }).ToListAsync();
        var serviceIds = services.Select(s => s.Id).ToList();
        var recoveries = (await db.ContinuityExercises.AsNoTracking().Include(e => e.Services)
                .Where(e => e.Type == "Reprise" && Done.Contains(e.Status) && e.PerformedOn != null && e.Services.Any(s => serviceIds.Contains(s.ServiceId))).ToListAsync())
            .SelectMany(e => e.Services.Select(s => (s.ServiceId, Exercise: e))).ToLookup(x => x.ServiceId, x => x.Exercise);
        var perimeters = await db.Perimeters.AsNoTracking().Where(p => p.DeletedAt == null && (field == null || field.Contains(p.Id)))
            .OrderBy(p => p.Name).Select(p => new { p.Id, p.Name }).ToListAsync();
        var since = today.AddMonths(-36);

        return Ok(new
        {
            Year = y,
            Counts = new
            {
                Total = planned.Count, Done = done, Cancelled = cancelled, Late = planned.Count(Late),
                // Exercices réalisés / exercices prévus de l'année, hors annulés.
                RealizationRate = planned.Count - cancelled == 0 ? (int?)null : (int)Math.Round(100m * done / (planned.Count - cancelled), MidpointRounding.AwayFromZero),
                ParticipationRate = ParticipationRate(designated),
            },
            Exercises = planned.Select(e => new { e.Id, e.Reference, e.Title, e.Type, e.Format, e.ScenarioKind, e.Status, e.PlannedOn, e.PerformedOn, e.PerimeterId, Late = Late(e) }),
            // Les activations réelles de l'année figurent à part : elles ne comptent pas au taux de réalisation.
            Activations = exercises.Where(e => e.Format == ContinuityExercise.RealActivation && e.CreatedAt.Year == y).OrderBy(e => e.CreatedAt)
                .Select(e => new { e.Id, e.Reference, e.Title, e.Status, e.CreatedAt, e.PerimeterId }),
            Services = services.Select(s =>
            {
                var last = recoveries[s.Id].OrderByDescending(e => e.PerformedOn).FirstOrDefault();
                var seen = last is not null && scope.Sees(last.PerimeterId);
                return new
                {
                    s.Id, s.Reference, s.Title, s.Criticality, s.RtoHours, LastRecoveryOn = last?.PerformedOn, LastRecoveryFormat = last?.Format,
                    LastRecoveryExerciseId = seen ? last!.Id : (int?)null, LastRecoveryReference = seen ? last!.Reference : null,
                };
            }),
            Perimeters = perimeters.Select(p => new
            {
                p.Id, p.Name, LastCrisisOn = realized.Where(e => e.Type == "Crise" && e.PerimeterId == p.Id).Max(e => e.PerformedOn),
            }),
            Scenarios = ContinuityExercise.ScenarioKinds.Select(kind =>
            {
                var last = realized.Where(e => e.ScenarioKind == kind).Max(e => e.PerformedOn);
                return new { Kind = kind, LastPlayedOn = last, Recent = last >= since };
            }),
        });
    }
}

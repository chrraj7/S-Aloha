using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Audit;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// SCM-27 : réglages de la pratique, une seule ligne, aux valeurs proposées par défaut. Un réglage modifié vaut pour les
/// opérations terminées ensuite et les reprises prononcées ensuite : ce qui est déjà signalé le reste.
/// </summary>
public class ContinuitySettings
{
    public static readonly string[] ProofCriticalities = ["Aucune", "Élevée", "Moyenne et Élevée", "Toutes"];

    public int Id { get; set; }
    /// <summary>Écart, en pourcentage de la durée prévue, au-delà duquel une durée mesurée est à revoir (SCM-17) : de 5 à 100.</summary>
    public int DurationGapPercent { get; set; } = 25;
    /// <summary>Âge, en jours, au-delà duquel le dossier hors ligne est relancé (SCM-42) : de 30 à 365.</summary>
    public int OfflineKitDays { get; set; } = 90;
    /// <summary>Délai du retour d'expérience, en jours (SCM-22) : de 7 à 90.</summary>
    public int FeedbackDays { get; set; } = 30;
    /// <summary>Criticité à partir de laquelle la couverture exige une épreuve (SCM-21).</summary>
    [MaxLength(30)] public string ProofCriticality { get; set; } = "Élevée";
    /// <summary>Quatre yeux sur la reprise d'un service (SCM-14).</summary>
    public bool FourEyes { get; set; }
    /// <summary>SCM-41 : les périmètres qui tiennent leur propre état de préparation ; les autres suivent celui de l'organisation.</summary>
    public int[] OwnPreparationPerimeters { get; set; } = [];
    public DateTime? UpdatedAt { get; set; }
    [MaxLength(250)] public string? UpdatedBy { get; set; }

    /// <summary>Les réglages en vigueur : ceux de la base, ou les valeurs par défaut tant que l'Admin n'a rien réglé.</summary>
    public static async Task<ContinuitySettings> ReadAsync(AppDbContext db) => await db.ContinuitySettings.AsNoTracking().FirstOrDefaultAsync() ?? new ContinuitySettings();
}

public record ContinuitySettingsDto(int? DurationGapPercent, int? OfflineKitDays, int? FeedbackDays, string? ProofCriticality, bool? FourEyes, int[]? OwnPreparationPerimeters = null);
public record ContinuitySettingsView(int DurationGapPercent, int OfflineKitDays, int FeedbackDays, string ProofCriticality, bool FourEyes, int[] OwnPreparationPerimeters, DateTime? UpdatedAt, string? UpdatedBy)
{
    public static ContinuitySettingsView From(ContinuitySettings s) => new(s.DurationGapPercent, s.OfflineKitDays, s.FeedbackDays, s.ProofCriticality, s.FourEyes, s.OwnPreparationPerimeters, s.UpdatedAt, s.UpdatedBy);
}

/// <summary>SCM-27 : Réglages › Paramétrage › Continuité. Chacun les lit ; l'Admin les règle, chaque changement tracé au journal d'audit.</summary>
[ApiController]
[Route("api/settings/continuity")]
[Authorize(Policy = "User")]
public class ContinuitySettingsController(AppDbContext db) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;

    [HttpGet]
    public async Task<ContinuitySettingsView> Get() => ContinuitySettingsView.From(await ContinuitySettings.ReadAsync(db));

    [HttpPut]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Put(ContinuitySettingsDto dto)
    {
        static string? Range(string what, int? v, int min, int max) => v is { } n && (n < min || n > max) ? $"{what} : de {min} à {max}." : null;
        var error = Range("Écart au-delà duquel une durée mesurée est à revoir, en pourcentage", dto.DurationGapPercent, 5, 100)
                    ?? Range("Âge du dossier hors ligne avant relance, en jours", dto.OfflineKitDays, 30, 365)
                    ?? Range("Délai du retour d'expérience, en jours", dto.FeedbackDays, 7, 90)
                    ?? Allowed.Check("Criticité exigeant une épreuve", dto.ProofCriticality, ContinuitySettings.ProofCriticalities, optional: true);
        if (error is not null) return BadRequest(new { message = error });
        // SCM-41 : des périmètres qui existent ; l'organisation tient toujours le sien, elle ne se désigne pas.
        var own = dto.OwnPreparationPerimeters?.Where(p => p != Perimeter.DefaultId).Distinct().Order().ToArray();
        if (own is { Length: > 0 } && await db.Perimeters.CountAsync(p => own.Contains(p.Id) && p.DeletedAt == null) != own.Length)
            return BadRequest(new { message = "Un des périmètres désignés n'existe pas." });

        var s = await db.ContinuitySettings.FirstOrDefaultAsync();
        if (s is null) db.ContinuitySettings.Add(s = new ContinuitySettings());
        var now = DateTime.UtcNow;
        void Set<T>(string field, T current, T? asked, Action<T> apply) where T : struct
        {
            if (asked is not { } value || EqualityComparer<T>.Default.Equals(current, value)) return;
            Audit(field, Convert.ToString(current, CultureInfo.InvariantCulture), Convert.ToString(value, CultureInfo.InvariantCulture), now);
            apply(value);
        }
        Set("durationGapPercent", s.DurationGapPercent, dto.DurationGapPercent, v => s.DurationGapPercent = v);
        Set("offlineKitDays", s.OfflineKitDays, dto.OfflineKitDays, v => s.OfflineKitDays = v);
        Set("feedbackDays", s.FeedbackDays, dto.FeedbackDays, v => s.FeedbackDays = v);
        Set("fourEyes", s.FourEyes, dto.FourEyes, v => s.FourEyes = v);
        if (!string.IsNullOrEmpty(dto.ProofCriticality) && dto.ProofCriticality != s.ProofCriticality)
        {
            Audit("proofCriticality", s.ProofCriticality, dto.ProofCriticality, now);
            s.ProofCriticality = dto.ProofCriticality;
        }
        if (own is not null && !own.SequenceEqual(s.OwnPreparationPerimeters))
        {
            Audit("ownPreparationPerimeters", string.Join(", ", s.OwnPreparationPerimeters), string.Join(", ", own), now);
            s.OwnPreparationPerimeters = own;
        }
        (s.UpdatedAt, s.UpdatedBy) = (now, MyDisplay);
        await db.SaveChangesAsync();
        return Ok(ContinuitySettingsView.From(s));
    }

    private void Audit(string field, string? old, string? @new, DateTime at) => db.AuditEntries.Add(new AuditEntry
    {
        EntityType = Core.Organisation.OrganisationController.AuditType, EntityId = 1, Reference = "Continuité", Action = AuditEntry.Modification,
        Field = field, OldValue = old, NewValue = @new, Author = Me, AuthorDisplayName = MyDisplay, At = at,
    });
}

/// <summary>SCM-20 : écarts mesurés d'un service visé, et estimation relevée à la réalisation pour s'y comparer.</summary>
public static class ExerciseMeasures
{
    private static string Hours(decimal h) => h.ToString("0.#", CultureInfo.GetCultureInfo("fr-FR"));

    /// <summary>
    /// Relève, pour chaque service visé, la durée estimée de reconstruction du moment (CAR-18) : null et « incomplète » quand
    /// une durée manque sur sa carte. Les changements sont suivis par le contexte, à enregistrer par l'appelant.
    /// </summary>
    public static async Task SnapshotEstimatesAsync(AppDbContext db, ContinuityExercise e)
    {
        var services = e.Services.Where(s => s.Service is not null).Select(s => s.Service!).ToList();
        var estimates = await Resilience.ContinuityAsync(db, new PerimeterScope(true, new Dictionary<int, string>()), services,
            (_, plan, _) => plan.EstimatedHours);
        foreach (var (service, estimated) in services.Zip(estimates))
        {
            var aimed = e.Services.First(s => s.ServiceId == service.Id);
            (aimed.EstimatedHours, aimed.EstimateIncomplete) = (estimated, estimated is null);
        }
    }

    /// <summary>
    /// Les écarts d'un service mesuré, signalés sans blocage : temps de reprise au-delà du RTO cible, perte de données
    /// au-delà du RPO cible, temps de reprise au-delà de la durée estimée (une estimation à revoir) ; une estimation
    /// incomplète est dite telle, jamais comparée.
    /// </summary>
    public static IReadOnlyList<string> Gaps(ExerciseService s)
    {
        var gaps = new List<string>();
        if (s.Service is null || s.RecoveryHours is not { } measured) return gaps;
        if (s.Service.RtoHours is { } rto && measured > rto) gaps.Add($"Temps de reprise mesuré de {Hours(measured)} h, au-delà du RTO cible ({rto} h).");
        if (s.Service.RpoHours is { } rpo && s.DataLossHours > rpo) gaps.Add($"Perte de données constatée de {Hours(s.DataLossHours!.Value)} h, au-delà du RPO cible ({rpo} h).");
        if (s.EstimateIncomplete) gaps.Add("Durée estimée incomplète : elle ne se compare pas au temps de reprise mesuré.");
        else if (s.EstimatedHours is { } estimated && measured > estimated)
            gaps.Add($"Temps de reprise mesuré de {Hours(measured)} h, au-delà de la durée estimée ({Hours(estimated)} h) : estimation à revoir.");
        return gaps;
    }
}

/// <summary>
/// SCM-17 : une durée mesurée « à revoir » se retient, comme nouvelle durée de reconstruction du CI, ou s'écarte, par qui
/// peut modifier le CI : son propriétaire ou un gestionnaire de son périmètre.
/// </summary>
[ApiController]
[Route("api/continuity-exercises/{id:int}/steps/{stepId:int}/duration-review")]
[Authorize(Policy = "User")]
public class ExerciseDurationReviewController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Review(int id, int stepId, DurationReviewDto dto)
    {
        var scope = await access.GetAsync();
        var step = await db.ExerciseSteps.FirstOrDefaultAsync(s => s.Id == stepId && s.ExerciseId == id);
        var ci = step?.ConfigurationItemId is { } ciId ? await db.ConfigurationItems.FirstOrDefaultAsync(c => c.Id == ciId) : null;
        // La durée n'existe que pour qui voit le CI.
        if (step is null || ci is null || !scope.Sees(ci.PerimeterId)) return NotFound();
        if (!scope.ManagerOn(ci.PerimeterId) && !Core.Auth.Principals.Designates(User, ci.OwnerType, ci.OwnerId)) return Forbid();
        if (step.DurationReview != ExerciseStep.ToReview || step.MeasuredHours is not { } measured)
            return BadRequest(new { message = "Cette étape n'a pas de durée mesurée à revoir." });
        if (dto.Retain) (ci.RebuildHours, ci.UpdatedAt) = (measured, DateTime.UtcNow);
        (step.DurationReview, step.DurationReviewedBy) = (dto.Retain ? "Retenue" : "Écartée", User.Identity?.Name);
        await db.SaveChangesAsync();
        return Ok(new { step.Id, step.DurationReview, step.MeasuredHours, ci.RebuildHours });
    }
}

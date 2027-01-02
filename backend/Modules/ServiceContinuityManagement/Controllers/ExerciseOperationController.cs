using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Notifications;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Conduite d'une opération (F20, étape 4b) : reprise d'un service prononcée par qui a autorité sur lui (SCM-14), fin de
/// l'opération (SCM-17), instants saisis ou corrigés après coup (SCM-18).
/// </summary>
[ApiController]
[Route("api/continuity-exercises/{id:int}")]
[Authorize(Policy = "User")]
public class ExerciseOperationController(AppDbContext db, PerimeterAccess access, OrganisationClock clock, IUserDirectory directory, Notifier notify) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;
    private IActionResult Refuse(string message) => BadRequest(new { message });
    private static string Hours(decimal h) => h.ToString("0.#", CultureInfo.GetCultureInfo("fr-FR"));
    private static decimal HoursBetween(DateTime from, DateTime to) => Math.Round((decimal)(to - from).TotalHours, 1, MidpointRounding.AwayFromZero);

    private void Log(int exerciseId, DateTime at, string kind, string text) => db.ExerciseLogEntries.Add(new ExerciseLogEntry
    {
        ExerciseId = exerciseId, At = at, Kind = kind, Text = text.Length > 2000 ? text[..2000] : text, Author = Me, AuthorDisplayName = MyDisplay, Automatic = true,
    });

    private Task<ContinuityExercise?> LoadAsync(int id) =>
        db.ContinuityExercises.Include(x => x.Participants).Include(x => x.Services).ThenInclude(s => s.Service).FirstOrDefaultAsync(x => x.Id == id);

    private static bool Leads(ContinuityExercise e, PerimeterScope scope, System.Security.Claims.ClaimsPrincipal user) =>
        scope.ManagerOn(e.PerimeterId) || user.Designates(e.OwnerType, e.OwnerId);

    /// <summary>SCM-18 : un instant saisi se situe entre T0 et l'instant présent.</summary>
    private string? CheckInstant(ContinuityExercise e, DateTime at, string what) =>
        at < e.StartedAt ? $"{what} ne peut pas précéder le départ de l'opération (T0)."
        : at > clock.UtcNow.AddMinutes(1) ? $"{what} ne peut pas être dans le futur." : null;

    /// <summary>
    /// SCM-14 : la reprise d'un service visé, prononcée par qui a autorité sur lui — son responsable, en personne ou par son
    /// groupe, ou un gestionnaire du périmètre du service (l'Admin l'est partout) ; tout autre compte : 403. Temps de reprise
    /// mesuré = instant de reprise − T0. La reprise est complète si toutes les étapes de la carte du service sont Faites ou
    /// Sans objet ; sinon elle est partielle, acceptée avec un commentaire qui nomme ce qui reste. « Non repris », avec un
    /// motif, se dit aussi par l'organisateur ou un gestionnaire du périmètre de l'exercice. SCM-18 : un instant donné, entre
    /// T0 et maintenant, est marqué « saisi après coup ».
    /// </summary>
    [HttpPost("services/{serviceId:int}/recovery")]
    public async Task<IActionResult> Recover(int id, int serviceId, ServiceRecoveryDto dto)
    {
        var scope = await access.GetAsync();
        var e = await LoadAsync(id);
        var aimed = e?.Services.FirstOrDefault(s => s.ServiceId == serviceId);
        var authority = aimed?.Service is { } svc && (scope.ManagerOn(svc.PerimeterId) || User.Designates(svc.OwnerType, svc.OwnerId));
        // L'exercice n'existe que pour qui voit son périmètre, ou pour qui a autorité sur le service visé.
        if (e is null || (!scope.Sees(e.PerimeterId) && !authority)) return NotFound();
        if (aimed is null) return NotFound();
        var leads = Leads(e, scope, User);
        var renounce = dto.NotRecovered == true;
        if (!authority && !(renounce && leads)) return Forbid();
        // SCM-14, SCM-27 : à quatre yeux, l'organisateur de l'exercice ne prononce jamais lui-même la reprise.
        if (!renounce && User.Designates(e.OwnerType, e.OwnerId) && (await Modules.ServiceContinuityManagement.ContinuitySettings.ReadAsync(db)).FourEyes)
            return StatusCode(403, new { message = "La reprise se prononce à quatre yeux : pas par l'organisateur de l'exercice." });
        if (!e.Measured) return Refuse("Seule une Reprise à un format mesuré porte des reprises de service.");
        if (e.Status is not ("En cours" or "Réalisé") || e.StartedAt is not { } t0)
            return Refuse($"La reprise d'un service se prononce pendant l'opération, ou se corrige jusqu'à la clôture : l'exercice est « {e.Status} ».");

        var now = clock.UtcNow;
        var name = $"{aimed.Service!.Reference} {aimed.Service.Title}";
        if (renounce)
        {
            if (string.IsNullOrWhiteSpace(dto.Reason)) return Refuse("Donner le motif pour lequel le service n'est pas repris.");
            if (dto.Reason.Trim().Length > 500) return Refuse("Le motif dépasse 500 caractères.");
            (aimed.NotRecovered, aimed.NotRecoveredReason) = (true, dto.Reason.Trim());
            (aimed.RecoveredAt, aimed.RecoveredBy, aimed.RecoveredByDisplayName, aimed.RecoveredAs) = (null, Me, MyDisplay, null);
            (aimed.RecoveryHours, aimed.DataLossHours, aimed.Partial, aimed.RecoveryComment, aimed.RestoredAt, aimed.EnteredAfterwards) = (null, null, false, null, null, false);
            Log(id, now, "Décision", $"Service non repris : {name} ({aimed.NotRecoveredReason}).");
        }
        else
        {
            if (dto.DataLossHours is not >= 0 || dto.DataLossHours > 99999) return Refuse("Donner la perte de données constatée, en heures.");
            var at = dto.RecoveredAt is { } given ? Dates.Utc(given)!.Value : now;
            if (CheckInstant(e, at, "L'instant de reprise") is { } bad) return Refuse(bad);
            var steps = await db.ExerciseSteps.AsNoTracking().Where(s => s.ExerciseId == id && s.ServiceIds.Contains(serviceId)).ToListAsync();
            var complete = steps.All(s => s.Status is "Faite" or ExerciseStep.Excluded);
            var comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim();
            if (!complete && comment is null)
                return Refuse("Des étapes de la carte du service ne sont pas Faites : la reprise est partielle, à prononcer avec un commentaire qui nomme ce qui reste.");
            if (comment is { Length: > 500 }) return Refuse("Le commentaire dépasse 500 caractères.");
            (aimed.NotRecovered, aimed.NotRecoveredReason) = (false, null);
            (aimed.RecoveredAt, aimed.RecoveredBy, aimed.RecoveredByDisplayName) = (at, Me, MyDisplay);
            // À quel titre : le responsable du service d'abord, sinon le gestionnaire de son périmètre, sinon l'Admin.
            aimed.RecoveredAs = User.Designates(aimed.Service.OwnerType, aimed.Service.OwnerId) ? "Responsable du service"
                : scope.Global ? "Admin" : "Gestionnaire du périmètre du service";
            (aimed.RecoveryHours, aimed.DataLossHours) = (HoursBetween(t0, at), Math.Round(dto.DataLossHours!.Value, 1));
            (aimed.Partial, aimed.RecoveryComment, aimed.EnteredAfterwards) = (!complete, comment, dto.RecoveredAt is not null);
            // Remise en état : la fin de la dernière étape de la carte du service.
            aimed.RestoredAt = complete ? steps.Where(s => s.Status == "Faite").Max(s => s.EndedAt) : null;
            Log(id, now, "Fait marquant", $"Service repris : {name}, en {Hours(aimed.RecoveryHours!.Value)} h, reprise {(complete ? "complète" : "partielle")}, prononcée par {MyDisplay} ({aimed.RecoveredAs}).");
        }
        e.UpdatedAt = now;
        await db.SaveChangesAsync();
        // SCM-23 : service repris → son responsable et les gestionnaires de son périmètre.
        if (!renounce)
            ExerciseNotifications.Service(notify, aimed.Service!, $"Service repris en {Hours(aimed.RecoveryHours!.Value)} h, reprise {(aimed.Partial ? "partielle" : "complète")} ({e.Reference})");
        await notify.SaveAsync();
        return Ok(ContinuityExerciseView.From(e).Services.First(s => s.Id == serviceId));
    }

    /// <summary>
    /// SCM-17 : fin de l'opération (En cours → Réalisé), par l'organisateur ou un gestionnaire du périmètre, quand aucune
    /// étape n'est En cours et, à un format mesuré, que chaque service visé est repris ou non repris. Les étapes restées À
    /// faire passent « Non réalisée ». La présence de chaque participant s'y note (SCM-04) : sans elle, 400. La fin fixe la date de réalisation et la durée (fin − T0), et enregistre les tests de
    /// restauration (SCM-06), datés de la fin de chaque étape.
    /// </summary>
    [HttpPost("finish")]
    public async Task<IActionResult> Finish(int id, ExerciseFinishDto dto)
    {
        var scope = await access.GetAsync();
        var e = await LoadAsync(id);
        if (e is null || !scope.Sees(e.PerimeterId)) return NotFound();
        if (!Leads(e, scope, User)) return Forbid();
        if (e.Status != "En cours" || e.StartedAt is not { } t0) return Refuse($"Seule une opération En cours se termine : l'exercice est « {e.Status} ».");
        if (Allowed.Check("Résultat", dto.Result, ContinuityExercise.Results) is { } badResult) return Refuse(badResult);
        var steps = await db.ExerciseSteps.Where(s => s.ExerciseId == id).ToListAsync();
        if (steps.FirstOrDefault(s => s.Status == "En cours") is { } running)
            return Refuse($"L'étape « {ExercisePlan.Name(running, scope)} » est En cours : la terminer, ou la dire en échec, avant de finir l'opération.");
        if (e.Measured && e.Services.FirstOrDefault(s => s.RecoveredAt is null && !s.NotRecovered) is { } pending)
            return Refuse($"Le service {pending.Service!.Reference} n'est ni repris ni non repris : sa reprise se prononce, ou l'on y renonce avec un motif.");
        // SCM-04 : la présence des participants se note à la fin de l'opération, pour chacun (décision du mainteneur du 2026-12-22).
        var known = e.Participants.ToDictionary(p => $"{p.PrincipalType}:{p.PrincipalId.ToLowerInvariant()}");
        var given = (dto.Presences ?? []).Select(p => $"{p.PrincipalType}:{p.PrincipalId?.Trim().ToLowerInvariant()}").ToHashSet();
        if (given.Any(k => !known.ContainsKey(k))) return Refuse("Une présence porte sur quelqu'un qui n'est pas participant de l'exercice.");
        if (MissingPresence(e.Participants, given) is { } missing) return Refuse(missing);

        var now = clock.UtcNow;
        foreach (var p in dto.Presences ?? []) known[$"{p.PrincipalType}:{p.PrincipalId!.Trim().ToLowerInvariant()}"].Present = p.Present;
        foreach (var s in steps.Where(s => s.Status == ExerciseStep.Todo)) s.Status = "Non réalisée";
        (e.Status, e.EndedAt, e.UpdatedAt, e.Result) = ("Réalisé", now, now, dto.Result);
        (e.PerformedOn, e.DurationHours) = (OrganisationClock.TodayIn(clock.Zone, now), Math.Max(0.1m, HoursBetween(t0, now)));
        if (e.Measured)
        {
            // SCM-17 : durée réelle de chaque étape Faite ; au-delà du seuil réglé, elle est à revoir sur la fiche du CI.
            var threshold = (await Modules.ServiceContinuityManagement.ContinuitySettings.ReadAsync(db)).DurationGapPercent;
            foreach (var s in steps.Where(s => s.Status == "Faite" && s.StartedAt is not null && s.EndedAt is not null))
            {
                s.MeasuredHours = HoursBetween(s.StartedAt!.Value, s.EndedAt!.Value);
                if (s.ConfigurationItemId is not null && s.PlannedHours is > 0 and var planned && Math.Abs(s.MeasuredHours.Value - planned) > planned * threshold / 100m)
                    s.DurationReview = ExerciseStep.ToReview;
            }
            // SCM-20 : l'estimation du moment, pour s'y comparer.
            await ExerciseMeasures.SnapshotEstimatesAsync(db, e);
            // SCM-06 : le test s'enregistre si l'organisateur, ou celui qui a terminé l'étape, en a le droit sur le CI.
            var rights = new Dictionary<(string Who, int Perimeter), bool>();
            async Task<bool> ManagesAsync(string who, int perimeter)
            {
                if (rights.TryGetValue((who, perimeter), out var known)) return known;
                bool? manager;
                try { manager = await PerimeterAccess.IsManagerAsync(db, directory, who, perimeter); }
                catch (Exception) { manager = null; }   // annuaire injoignable : le droit n'est pas établi
                return rights[(who, perimeter)] = manager == true;
            }
            async Task<bool> HasRightAsync(string? who, ExerciseRestorationTests.TestedCi ci) => !string.IsNullOrWhiteSpace(who)
                && ((ci.OwnerType == "User" && string.Equals(ci.OwnerId, who, StringComparison.OrdinalIgnoreCase)) || await ManagesAsync(who, ci.PerimeterId));
            await ExerciseRestorationTests.RecordAsync(db, e, steps, s => OrganisationClock.TodayIn(clock.Zone, s.EndedAt ?? now),
                async (ci, step) => await HasRightAsync(e.OwnerId, ci) || await HasRightAsync(step.FinishedBy, ci), Me, MyDisplay);
        }
        Log(id, now, "Fait marquant", $"Fin de l'opération : {dto.Result}, en {Hours(e.DurationHours!.Value)} h.");
        await db.SaveChangesAsync();
        // SCM-23 : fin d'une opération → participants.
        ExerciseNotifications.Participants(notify, e, $"Opération terminée : {dto.Result}");
        await notify.SaveAsync();
        return Ok(new { Exercise = ContinuityExerciseView.From(e), Steps = ExercisePlan.InOrder(steps).Select(s => ExercisePlan.View(s, scope, steps)) });
    }

    /// <summary>
    /// L'opération dont les instants se saisissent ou se corrigent après coup (SCM-18) : par l'organisateur ou un gestionnaire
    /// du périmètre de l'exercice, démarrée et pas encore close.
    /// </summary>
    private async Task<(ContinuityExercise? Exercise, PerimeterScope Scope, IActionResult? Refusal)> CorrectableAsync(int id)
    {
        var scope = await access.GetAsync();
        var e = await LoadAsync(id);
        if (e is null || !scope.Sees(e.PerimeterId)) return (null, scope, NotFound());
        if (!Leads(e, scope, User)) return (e, scope, Forbid());
        if (e.Status is not ("En cours" or "Réalisé") || e.StartedAt is null)
            return (e, scope, Refuse($"Les instants se saisissent après le départ et jusqu'à la clôture : l'exercice est « {e.Status} »."));
        return (e, scope, null);
    }

    /// <summary>
    /// SCM-04 : le refus à rendre quand la présence d'un participant n'est pas notée à la réalisation — fin d'une
    /// opération, ou réalisation sans conduite ; null si
    /// chacune l'est. <paramref name="given"/> : les clés « type:identifiant en minuscules » des présences reçues.
    /// </summary>
    public static string? MissingPresence(IReadOnlyCollection<ExerciseParticipant> participants, IReadOnlySet<string> given,
        string what = "terminer l'opération")
    {
        var missing = participants.Where(p => !given.Contains($"{p.PrincipalType}:{p.PrincipalId.ToLowerInvariant()}")).OrderBy(p => p.PrincipalDisplayName).ToList();
        if (missing.Count == 0) return null;
        return $"Noter la présence de chaque participant pour {what} : il manque {missing[0].PrincipalDisplayName}"
            + (missing.Count > 1 ? $" et {missing.Count - 1} autre(s)." : ".");
    }

    /// <summary>
    /// SCM-18, ORG-11 : l'entrée du journal qui trace une correction de T0. Son texte est figé à l'écriture : ses heures
    /// s'écrivent à l'heure de l'organisation, fuseau nommé, comme le reste de la page de conduite.
    /// </summary>
    public static string StartCorrectionText(DateTime before, DateTime after, TimeZoneInfo zone, string reason)
    {
        string At(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        return $"Départ de l'opération (T0) corrigé : {At(before)} → {At(after)} (heure de l'organisation, {zone.Id}). Motif : {reason}";
    }

    /// <summary>
    /// SCM-18 : T0 corrigé, avec un motif inscrit au journal ; il ne suit aucun instant déjà noté. Les temps de reprise
    /// mesurés et la durée de l'opération en sont recalculés.
    /// </summary>
    [HttpPut("start")]
    public async Task<IActionResult> CorrectStart(int id, ExerciseStartCorrectionDto dto)
    {
        var (e, _, refusal) = await CorrectableAsync(id);
        if (refusal is not null) return refusal;
        if (dto.StartedAt is not { } given) return Refuse("Donner l'instant de départ.");
        if (string.IsNullOrWhiteSpace(dto.Reason)) return Refuse("Donner le motif de la correction de T0.");
        var t0 = Dates.Utc(given)!.Value;
        var now = clock.UtcNow;
        if (t0 > now.AddMinutes(1)) return Refuse("L'instant de départ ne peut pas être dans le futur.");
        var steps = await db.ExerciseSteps.AsNoTracking().Where(s => s.ExerciseId == id && s.StartedAt != null).Select(s => s.StartedAt!.Value).ToListAsync();
        var earliest = steps.Concat(e!.Services.Where(s => s.RecoveredAt is not null).Select(s => s.RecoveredAt!.Value)).DefaultIfEmpty(now).Min();
        if (t0 > earliest) return Refuse("L'instant de départ ne peut pas suivre une étape déjà lancée ni une reprise déjà prononcée.");
        var before = e.StartedAt!.Value;
        (e.StartedAt, e.StartEnteredAfterwards, e.UpdatedAt) = (t0, true, now);
        foreach (var s in e.Services.Where(s => s.RecoveredAt is not null)) s.RecoveryHours = HoursBetween(t0, s.RecoveredAt!.Value);
        if (e.EndedAt is { } end) e.DurationHours = Math.Max(0.1m, HoursBetween(t0, end));
        Log(id, now, "Décision", StartCorrectionText(before, t0, clock.Zone, dto.Reason.Trim()));
        await db.SaveChangesAsync();
        return Ok(ContinuityExerciseView.From(e));
    }

    /// <summary>
    /// SCM-18 : les instants d'une étape, saisis ou corrigés après coup, entre T0 et maintenant ; avec <c>Outcome</c>, son
    /// issue aussi (une opération menée sur le papier se reporte ainsi). L'étape est marquée « saisi après coup ». Ce qui
    /// dérive de l'étape se recalcule (#928, décision du mainteneur du 2026-12-31) : la reprise d'un service de sa carte,
    /// prononcée complète, repasse partielle si l'étape n'est plus Faite, avec une entrée au journal ; la remise en état
    /// d'une reprise complète suit la fin des étapes ; après la fin, sa durée mesurée et son écart (SCM-17), et le test de
    /// restauration qu'elle a enregistré (SCM-06), remplacé : résultat et jour de sa nouvelle issue. Le recalcul ne
    /// rend jamais une reprise complète de lui-même : elle se prononce de nouveau (SCM-14).
    /// </summary>
    [HttpPut("steps/{stepId:int}/times")]
    public async Task<IActionResult> SetStepTimes(int id, int stepId, ExerciseStepTimesDto dto)
    {
        var (e, scope, refusal) = await CorrectableAsync(id);
        if (refusal is not null) return refusal;
        var step = await db.ExerciseSteps.FirstOrDefaultAsync(s => s.Id == stepId && s.ExerciseId == id);
        if (step is null) return NotFound();
        if (step.Status == ExerciseStep.Excluded) return Refuse("Une étape hors du champ n'a pas d'instants.");
        if (dto.Outcome is not null && dto.Outcome is not ("Faite" or "En échec")) return Refuse("Issue d'une étape saisie après coup : Faite ou En échec.");
        var started = Dates.Utc(dto.StartedAt) ?? step.StartedAt;
        var ended = Dates.Utc(dto.EndedAt) ?? step.EndedAt;
        var status = dto.Outcome ?? step.Status;
        if (started is null) return Refuse("Donner l'instant de début de l'étape.");
        if (status is "Faite" or "En échec" && ended is null) return Refuse("Donner l'instant de fin de l'étape.");
        if (CheckInstant(e!, started.Value, "Le début de l'étape") is { } badStart) return Refuse(badStart);
        if (ended is { } end && (CheckInstant(e!, end, "La fin de l'étape") is { } badEnd)) return Refuse(badEnd);
        if (ended < started) return Refuse("La fin de l'étape ne peut pas précéder son début.");
        (step.StartedAt, step.EndedAt, step.EnteredAfterwards) = (started, status is "Faite" or "En échec" ? ended : null, true);
        if (dto.Outcome is not null)
        {
            (step.Status, step.FinishedBy) = (dto.Outcome, Me);
            if (step.Attempts == 0) step.Attempts = 1;
        }
        var now = clock.UtcNow;
        e!.UpdatedAt = now;
        if (e.Measured)
        {
            var plan = await db.ExerciseSteps.Where(s => s.ExerciseId == id).ToListAsync();   // l'étape corrigée comprise, suivie
            foreach (var aimed in e.Services.Where(s => s.RecoveredAt is not null && !s.Partial && step.ServiceIds.Contains(s.ServiceId)))
            {
                var map = plan.Where(s => s.ServiceIds.Contains(aimed.ServiceId)).ToList();
                if (map.All(s => s.Status is "Faite" or ExerciseStep.Excluded))
                    aimed.RestoredAt = map.Where(s => s.Status == "Faite").Max(s => s.EndedAt);
                else
                {
                    (aimed.Partial, aimed.RestoredAt) = (true, null);
                    Log(id, now, "Fait marquant", $"Reprise repassée partielle : {aimed.Service!.Reference} {aimed.Service.Title}, l'étape « {ExercisePlan.Name(step, scope)} » corrigée « {step.Status} » après coup.");
                }
            }
            // SCM-17 : après la fin, la durée réelle d'une étape Faite, et son écart au seuil réglé, suivent ses instants.
            if (e.Status == "Réalisé")
            {
                var measured = step.Status == "Faite" && step.StartedAt is { } from && step.EndedAt is { } to ? HoursBetween(from, to) : (decimal?)null;
                if (measured != step.MeasuredHours)
                {
                    var threshold = (await Modules.ServiceContinuityManagement.ContinuitySettings.ReadAsync(db)).DurationGapPercent;
                    step.MeasuredHours = measured;
                    (step.DurationReview, step.DurationReviewedBy) = (measured is { } m && step.ConfigurationItemId is not null
                        && step.PlannedHours is > 0 and var planned && Math.Abs(m - planned) > planned * threshold / 100m ? ExerciseStep.ToReview : null, null);
                }
                // SCM-06 (#928, option B) : le test de restauration que l'étape a enregistré à la fin est remplacé par celui
                // de son issue et de sa fin corrigées. Un test enregistré avant la colonne ExerciseStepId ne se retrouve pas.
                if (step.Status is "Faite" or "En échec" && step.EndedAt is { } last)
                {
                    var (result, day) = (step.Status == "Faite" ? "Réussi" : "Échoué", OrganisationClock.TodayIn(clock.Zone, last));
                    foreach (var test in await db.RestorationTests.Where(t => t.ExerciseStepId == step.Id).ToListAsync())
                        if ((test.Result, test.TestedOn) != (result, day))
                            (test.Result, test.TestedOn, test.RecordedBy, test.RecordedByDisplayName, test.RecordedAt) = (result, day, Me, MyDisplay, now);
                }
            }
        }
        await db.SaveChangesAsync();
        return Ok(ExercisePlan.View(step, scope, await db.ExerciseSteps.AsNoTracking().Where(s => s.ExerciseId == id).ToListAsync()));
    }
}

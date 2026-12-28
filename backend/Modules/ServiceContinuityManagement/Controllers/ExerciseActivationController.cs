using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Links;
using Tafarina.Api.Core.Notifications;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Activation réelle (F20, étape 4c : SCM-16) : devant un incident majeur, un gestionnaire de son périmètre ouvre une
/// Reprise au format « Activation réelle », reliée à l'incident, En cours d'emblée.
/// </summary>
[ApiController]
[Route("api/incidents/{id:int}/activation")]
[Authorize(Policy = "User")]
public class ExerciseActivationController(AppDbContext db, PerimeterAccess access, OrganisationClock clock, Notifier notify) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;
    private IActionResult Refuse(string message) => BadRequest(new { message });

    [HttpPost]
    public async Task<IActionResult> Open(int id, ExerciseActivationDto dto)
    {
        var scope = await access.GetAsync();
        var incident = await db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        if (incident is null || !scope.Sees(incident.PerimeterId)) return NotFound();
        if (!scope.ManagerOn(incident.PerimeterId)) return Forbid();
        if (!incident.IsMajor) return Refuse("Une activation réelle s'ouvre depuis un incident majeur.");
        // Une seule activation En cours par incident.
        if (await db.ContinuityExercises.AnyAsync(e => e.IncidentId == id && e.Status == "En cours"))
            return Conflict(new { message = $"{incident.Reference} a déjà une activation réelle En cours." });

        var services = (dto.ServiceIds ?? (incident.ServiceId is { } own ? [own] : [])).Distinct().ToList();
        if (services.Count == 0) return Refuse("Une activation réelle vise au moins un service : l'incident n'en a pas, en choisir un.");
        var known = await db.Services.AsNoTracking().Where(s => services.Contains(s.Id)).Select(s => new { s.Id, s.Reference, s.Status }).ToListAsync();
        if (known.Count != services.Count) return Refuse("Un service visé n'existe pas au catalogue.");
        if (known.FirstOrDefault(s => s.Status != "En service") is { } off) return Refuse($"Le service {off.Reference} n'est pas En service : il ne se vise pas.");
        if (Allowed.Check("Nature du scénario", dto.ScenarioKind, ContinuityExercise.ScenarioKinds, optional: true) is { } badKind) return Refuse(badKind);

        // T0 est le début de l'interruption : la création de l'incident, sauf correction motivée.
        var now = clock.UtcNow;
        var t0 = incident.CreatedAt;
        if (dto.StartedAt is { } given && Dates.Utc(given)!.Value != t0)
        {
            if (string.IsNullOrWhiteSpace(dto.Reason)) return Refuse("Donner le motif pour lequel le départ (T0) n'est pas la création de l'incident.");
            t0 = Dates.Utc(given)!.Value;
            if (t0 > now.AddMinutes(1)) return Refuse("L'instant de départ ne peut pas être dans le futur.");
        }

        var title = $"Activation réelle : {incident.Title}";
        var e = await References.CreateAsync(db, "EXE", () => new ContinuityExercise
        {
            Title = title.Length > 200 ? title[..200] : title, Type = "Reprise", Format = ContinuityExercise.RealActivation,
            ScenarioKind = string.IsNullOrEmpty(dto.ScenarioKind) ? "Autre" : dto.ScenarioKind,
            Description = $"Interruption réelle, ouverte depuis l'incident majeur {incident.Reference}.", Objectives = "Reprendre les services visés.",
            PerimeterId = incident.PerimeterId, Status = "En cours", StartedAt = t0, StartEnteredAfterwards = t0 != incident.CreatedAt, IncidentId = id,
            OwnerType = "User", OwnerId = Me, OwnerDisplayName = MyDisplay, CreatedBy = Me, CreatedByDisplayName = MyDisplay,
            Services = services.Select(s => new ExerciseService { ServiceId = s }).ToList(),
        });
        // Son plan se dresse comme celui d'une Reprise mesurée, et se complète en cours d'opération.
        await ExercisePlan.DressAsync(db, e.Id, services);
        db.ItemLinks.Add(new ItemLink { FromType = "exercise", FromId = e.Id, ToType = "incident", ToId = id, CreatedBy = Me });
        var because = t0 == incident.CreatedAt ? "" : $" Départ (T0) fixé au {t0:dd/MM/yyyy HH:mm} UTC : {dto.Reason!.Trim()}";
        db.ExerciseLogEntries.Add(new ExerciseLogEntry
        {
            ExerciseId = e.Id, At = now, Kind = "Décision", Author = Me, AuthorDisplayName = MyDisplay, Automatic = true,
            Text = $"Activation réelle ouverte depuis l'incident majeur {incident.Reference}.{because}",
        });
        await db.SaveChangesAsync();
        notify.ToManagers(e, "exercise", "Activation réelle ouverte");
        await notify.SaveAsync();
        var loaded = await db.ContinuityExercises.AsNoTracking().Include(x => x.Participants).Include(x => x.Services).ThenInclude(s => s.Service).FirstAsync(x => x.Id == e.Id);
        return Ok(ContinuityExerciseView.From(loaded));
    }
}

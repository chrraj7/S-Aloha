using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Itil;

namespace SAloha.Api.Core.Organisation;

/// <summary>
/// Administration › Organisation (ADR-0029) : l'heure de l'organisation (ORG-10 à ORG-18). Lecture
/// publique limitée (ORG-07), calendrier par défaut pour les formulaires (ORG-16), réglages de
/// l'Admin tracés au journal d'audit (ORG-01).
/// </summary>
[ApiController]
public partial class OrganisationController(AppDbContext db, OrganisationClock clock) : ControllerBase
{
    public const string AuditType = "parametre";

    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;

    [GeneratedRegex(@"^([01]\d|2[0-3]):[0-5]\d$")]
    private static partial Regex Time();

    /// <summary>ORG-07 : ce que la page de connexion et l'application mobile lisent sans connexion. Cette étape : le fuseau.</summary>
    [HttpGet("api/organisation")]
    [AllowAnonymous]
    public object Get() => new { TimeZone = clock.ZoneId };

    /// <summary>ORG-16 : calendrier ouvré proposé à un nouveau service.</summary>
    [HttpGet("api/organisation/calendar")]
    [Authorize]
    public async Task<OrganisationCalendarView> Calendar()
    {
        var s = await db.OrganisationSettings.AsNoTracking().FirstOrDefaultAsync() ?? new OrganisationSettings { TimeZone = clock.ZoneId };
        return new OrganisationCalendarView(s.TimeZone, s.DefaultWorkingDays, s.DefaultOpeningTime, s.DefaultClosingTime, s.DefaultHolidays);
    }

    [HttpGet("api/admin/settings/organisation")]
    [Authorize(Policy = "Admin")]
    public async Task<OrganisationSettingsView> GetSettings() =>
        View(await db.OrganisationSettings.AsNoTracking().FirstOrDefaultAsync() ?? new OrganisationSettings { TimeZone = clock.ZoneId });

    [HttpPut("api/admin/settings/organisation")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> PutSettings(OrganisationSettingsDto dto)
    {
        var zoneId = dto.TimeZone?.Trim() ?? "";
        // ORG-10 : un nom IANA connu du système.
        if (OrganisationClock.Find(zoneId) is null || !(zoneId.Contains('/') || zoneId == "UTC"))
            return BadRequest(new { message = $"Fuseau horaire inconnu : « {zoneId} » (un nom IANA, par exemple Europe/Paris, Indian/Antananarivo, Pacific/Tahiti)." });
        var days = dto.DefaultWorkingDays?.Trim() ?? "";
        var open = string.IsNullOrWhiteSpace(dto.DefaultOpeningTime) ? null : dto.DefaultOpeningTime.Trim();
        var close = string.IsNullOrWhiteSpace(dto.DefaultClosingTime) ? null : dto.DefaultClosingTime.Trim();
        var holidays = dto.DefaultHolidays?.Trim() ?? "";
        // ORG-16 : mêmes règles que les heures d'un service (SLM-14).
        var (_, invalid) = ServiceCalendar.Parse(days, open, close, holidays, zoneId);
        if (invalid is not null) return BadRequest(new { message = invalid });
        var digest = dto.DigestTime?.Trim() ?? "";
        if (!Time().IsMatch(digest)) return BadRequest(new { message = "Heure du résumé quotidien au format HH:mm (ex. 07:30)." });

        var s = await db.OrganisationSettings.FirstOrDefaultAsync();
        if (s is null) db.OrganisationSettings.Add(s = new OrganisationSettings { TimeZone = clock.ZoneId });
        var now = DateTime.UtcNow;
        foreach (var (field, old, @new) in new (string, string?, string?)[]
                 {
                     ("timeZone", s.TimeZone, zoneId), ("defaultWorkingDays", s.DefaultWorkingDays, days),
                     ("defaultOpeningTime", s.DefaultOpeningTime, open), ("defaultClosingTime", s.DefaultClosingTime, close),
                     ("defaultHolidays", s.DefaultHolidays, holidays), ("digestTime", s.DigestTime, digest),
                 }.Where(c => c.Item2 != c.Item3))
            db.AuditEntries.Add(new AuditEntry
            {
                EntityType = AuditType, EntityId = 1, Reference = "Organisation", Action = AuditEntry.Modification,
                Field = field, OldValue = old, NewValue = @new, Author = Me, AuthorDisplayName = MyDisplay, At = now,
            });
        (s.TimeZone, s.DefaultWorkingDays, s.DefaultOpeningTime, s.DefaultClosingTime, s.DefaultHolidays, s.DigestTime) =
            (zoneId, days, open, close, holidays, digest);
        (s.UpdatedAt, s.UpdatedBy) = (now, MyDisplay);
        await db.SaveChangesAsync();
        clock.Invalidate();
        return Ok(View(s));
    }

    private OrganisationSettingsView View(OrganisationSettings s) =>
        new(s.TimeZone, s.DefaultWorkingDays, s.DefaultOpeningTime, s.DefaultClosingTime, s.DefaultHolidays, s.DigestTime,
            clock.LocalNow, clock.Problem, s.UpdatedAt, s.UpdatedBy);
}

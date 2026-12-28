using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using Tafarina.Api.Core.Audit;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Itil;

namespace Tafarina.Api.Core.Organisation;

/// <summary>
/// Administration › Organisation (ADR-0029) : l'identité de l'organisation (ORG-01 à ORG-07) et son heure
/// (ORG-10 à ORG-18). Lecture publique limitée (ORG-07), logos servis sans connexion (ORG-05), calendrier par
/// défaut pour les formulaires (ORG-16), réglages de l'Admin tracés au journal d'audit (ORG-01).
/// </summary>
[ApiController]
public partial class OrganisationController(AppDbContext db, OrganisationClock clock) : ControllerBase
{
    public const string AuditType = "parametre";

    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;

    [GeneratedRegex(@"^([01]\d|2[0-3]):[0-5]\d$")]
    private static partial Regex Time();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex Email();

    [GeneratedRegex(@"^\+?[0-9 ().\-]{4,40}$")]
    private static partial Regex Phone();

    [GeneratedRegex(@"\p{Cc}")]
    private static partial Regex Control();

    /// <summary>ORG-07 : ce que la page de connexion et l'application mobile lisent sans connexion.</summary>
    [HttpGet("api/organisation")]
    [AllowAnonymous]
    public async Task<OrganisationPublicView> Get()
    {
        var s = await db.OrganisationSettings.AsNoTracking().FirstOrDefaultAsync() ?? new OrganisationSettings { TimeZone = clock.ZoneId };
        return new OrganisationPublicView(clock.ZoneId, s.Name, ShortOf(s), s.LoginMessage, Support(s), await LogosAsync());
    }

    /// <summary>ORG-05 : un logo, servi avec son type et sans détection de contenu ; en cache tant que sa version ne change pas.</summary>
    [HttpGet("api/organisation/logo")]
    [AllowAnonymous]
    public async Task<IActionResult> Logo([FromQuery] string? theme, [FromQuery] string? v)
    {
        if (!OrganisationLogo.Themes.Contains(theme)) return BadRequest(new { message = "Thème inconnu : clair ou sombre." });
        var logo = await db.OrganisationLogos.AsNoTracking().FirstOrDefaultAsync(l => l.Theme == theme);
        if (logo is null) return NotFound();
        Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        Response.Headers[HeaderNames.CacheControl] = v == logo.Hash ? "public, max-age=31536000, immutable" : "no-cache";
        return File(logo.Content, logo.ContentType, lastModified: null, entityTag: new EntityTagHeaderValue($"\"{logo.Hash}\""));
    }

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
        await ViewAsync(await db.OrganisationSettings.AsNoTracking().FirstOrDefaultAsync() ?? new OrganisationSettings { TimeZone = clock.ZoneId });

    /// <summary>ORG-01 à ORG-18 : un champ absent (null) reste inchangé, chaque carte de la page s'enregistre à part.</summary>
    [HttpPut("api/admin/settings/organisation")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> PutSettings(OrganisationSettingsDto dto)
    {
        var s = await db.OrganisationSettings.FirstOrDefaultAsync();
        if (s is null) db.OrganisationSettings.Add(s = new OrganisationSettings { TimeZone = clock.ZoneId });

        var zoneId = dto.TimeZone is null ? s.TimeZone : dto.TimeZone.Trim();
        // ORG-10 : un nom IANA connu du système.
        if (dto.TimeZone is not null && (OrganisationClock.Find(zoneId) is null || !(zoneId.Contains('/') || zoneId == "UTC")))
            return BadRequest(new { message = $"Fuseau horaire inconnu : « {zoneId} » (un nom IANA, par exemple Europe/Paris, Indian/Antananarivo, Pacific/Tahiti)." });
        static string? Optional(string? v, string? current) => v is null ? current : string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        var days = dto.DefaultWorkingDays?.Trim() ?? s.DefaultWorkingDays;
        var open = Optional(dto.DefaultOpeningTime, s.DefaultOpeningTime);
        var close = Optional(dto.DefaultClosingTime, s.DefaultClosingTime);
        var holidays = dto.DefaultHolidays?.Trim() ?? s.DefaultHolidays;
        // ORG-16 : mêmes règles que les heures d'un service (SLM-14).
        var (_, invalid) = ServiceCalendar.Parse(days, open, close, holidays, zoneId);
        if (invalid is not null) return BadRequest(new { message = invalid });
        var digest = dto.DigestTime?.Trim() ?? s.DigestTime;
        if (!Time().IsMatch(digest)) return BadRequest(new { message = "Heure du résumé quotidien au format HH:mm (ex. 07:30)." });

        // ORG-03, ORG-06 : identité, texte brut, longueurs bornées.
        var name = dto.Name?.Trim() ?? s.Name;
        var shortName = dto.ShortName?.Trim() ?? s.ShortName;
        var message = dto.LoginMessage?.Trim() ?? s.LoginMessage;
        var email = dto.SupportEmail?.Trim() ?? s.SupportEmail;
        var phone = dto.SupportPhone?.Trim() ?? s.SupportPhone;
        var url = dto.SupportUrl?.Trim() ?? s.SupportUrl;
        if (name.Length > 100) return BadRequest(new { message = "Nom de l'organisation : 100 caractères au plus." });
        if (shortName.Length > 20) return BadRequest(new { message = "Nom court : 20 caractères au plus." });
        if (message.Length > 300) return BadRequest(new { message = "Message de la page de connexion : 300 caractères au plus." });
        if (Control().IsMatch(name) || Control().IsMatch(shortName))
            return BadRequest(new { message = "Le nom et le nom court tiennent sur une ligne, sans caractère de contrôle." });
        if (email != "" && (email.Length > 200 || !Email().IsMatch(email)))
            return BadRequest(new { message = $"Courriel du support invalide : « {email} »." });
        if (phone != "" && !Phone().IsMatch(phone))
            return BadRequest(new { message = $"Téléphone du support invalide : « {phone} » (chiffres, espaces, +, points, tirets, parenthèses)." });
        if (url != "" && (url.Length > 300 || !Uri.TryCreate(url, UriKind.Absolute, out var link) || link.Scheme is not ("https" or "http")))
            return BadRequest(new { message = $"Lien du support invalide : « {url} » (une adresse http ou https)." });

        var now = DateTime.UtcNow;
        foreach (var (field, old, @new) in new (string, string?, string?)[]
                 {
                     ("timeZone", s.TimeZone, zoneId), ("defaultWorkingDays", s.DefaultWorkingDays, days),
                     ("defaultOpeningTime", s.DefaultOpeningTime, open), ("defaultClosingTime", s.DefaultClosingTime, close),
                     ("defaultHolidays", s.DefaultHolidays, holidays), ("digestTime", s.DigestTime, digest),
                     ("name", s.Name, name), ("shortName", s.ShortName, shortName), ("loginMessage", s.LoginMessage, message),
                     ("supportEmail", s.SupportEmail, email), ("supportPhone", s.SupportPhone, phone), ("supportUrl", s.SupportUrl, url),
                 }.Where(c => c.Item2 != c.Item3))
            Audit(field, old, @new, now);
        (s.TimeZone, s.DefaultWorkingDays, s.DefaultOpeningTime, s.DefaultClosingTime, s.DefaultHolidays, s.DigestTime) =
            (zoneId, days, open, close, holidays, digest);
        (s.Name, s.ShortName, s.LoginMessage, s.SupportEmail, s.SupportPhone, s.SupportUrl) = (name, shortName, message, email, phone, url);
        (s.UpdatedAt, s.UpdatedBy) = (now, MyDisplay);
        await db.SaveChangesAsync();
        clock.Invalidate();
        return Ok(await ViewAsync(s));
    }

    /// <summary>ORG-05 : dépôt d'un logo (fichier d'un formulaire), vérifié sur son contenu ; tracé sans son contenu.</summary>
    [HttpPut("api/admin/settings/organisation/logo")]
    [Authorize(Policy = "Admin")]
    [RequestSizeLimit(LogoImage.MaxBytes + 64 * 1024)]
    public async Task<IActionResult> PutLogo([FromQuery] string? theme, IFormFile? file)
    {
        if (!OrganisationLogo.Themes.Contains(theme)) return BadRequest(new { message = "Thème inconnu : clair ou sombre." });
        if (file is null) return BadRequest(new { message = "Aucun fichier reçu." });
        if (file.Length > LogoImage.MaxBytes) return BadRequest(new { message = "Logo trop lourd : 512 Ko au plus." });
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        var bytes = buffer.ToArray();
        var (info, error) = LogoImage.Read(bytes);
        if (info is null) return BadRequest(new { message = error });

        var logo = await db.OrganisationLogos.FirstOrDefaultAsync(l => l.Theme == theme);
        var had = logo is not null;
        if (logo is null) db.OrganisationLogos.Add(logo = new OrganisationLogo { Theme = theme! });
        var now = DateTime.UtcNow;
        (logo.Content, logo.ContentType, logo.Width, logo.Height) = (bytes, info.ContentType, info.Width, info.Height);
        logo.Hash = Convert.ToHexStringLower(SHA256.HashData(bytes))[..16];
        (logo.UpdatedAt, logo.UpdatedBy) = (now, MyDisplay);
        Audit(LogoField(theme!), had ? "présent" : null, "remplacé", now);
        await db.SaveChangesAsync();
        return Ok(await LogosAsync());
    }

    /// <summary>ORG-05 : retrait d'un logo.</summary>
    [HttpDelete("api/admin/settings/organisation/logo")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> DeleteLogo([FromQuery] string? theme)
    {
        if (!OrganisationLogo.Themes.Contains(theme)) return BadRequest(new { message = "Thème inconnu : clair ou sombre." });
        var logo = await db.OrganisationLogos.FirstOrDefaultAsync(l => l.Theme == theme);
        if (logo is not null)
        {
            db.OrganisationLogos.Remove(logo);
            Audit(LogoField(theme!), "présent", "retiré", DateTime.UtcNow);
            await db.SaveChangesAsync();
        }
        return Ok(await LogosAsync());
    }

    /// <summary>ORG-03 : le nom court, à défaut le nom ; vide sans réglage.</summary>
    public static string ShortOf(OrganisationSettings s) => s.ShortName != "" ? s.ShortName : s.Name;

    /// <summary>ORG-03 : préfixe de l'objet des courriels, « &lt;nom court&gt; » ou « Tafarina » sans réglage.</summary>
    public static async Task<string> MailPrefixAsync(AppDbContext db)
    {
        var s = await db.OrganisationSettings.AsNoTracking().FirstOrDefaultAsync();
        return s is null || ShortOf(s) == "" ? "Tafarina" : ShortOf(s);
    }

    /// <summary>ORG-06 : la ligne « Support : … » du pied des courriels, ou null sans contact réglé.</summary>
    public static string? SupportLine(OrganisationSettings? s)
    {
        if (s is null) return null;
        var parts = new[] { s.SupportEmail, s.SupportPhone, s.SupportUrl }.Where(p => p != "").ToList();
        return parts.Count == 0 ? null : "Support : " + string.Join(" · ", parts);
    }

    private static string LogoField(string theme) => theme == OrganisationLogo.Light ? "logoClair" : "logoSombre";

    private static OrganisationSupportView Support(OrganisationSettings s) => new(s.SupportEmail, s.SupportPhone, s.SupportUrl);

    private async Task<OrganisationLogosView> LogosAsync()
    {
        var hashes = await db.OrganisationLogos.AsNoTracking().Select(l => new { l.Theme, l.Hash }).ToDictionaryAsync(l => l.Theme, l => l.Hash);
        return new OrganisationLogosView(hashes.GetValueOrDefault(OrganisationLogo.Light), hashes.GetValueOrDefault(OrganisationLogo.Dark));
    }

    private void Audit(string field, string? old, string? @new, DateTime at) => db.AuditEntries.Add(new AuditEntry
    {
        EntityType = AuditType, EntityId = 1, Reference = "Organisation", Action = AuditEntry.Modification,
        Field = field, OldValue = old, NewValue = @new, Author = Me, AuthorDisplayName = MyDisplay, At = at,
    });

    private async Task<OrganisationSettingsView> ViewAsync(OrganisationSettings s) =>
        new(s.TimeZone, s.DefaultWorkingDays, s.DefaultOpeningTime, s.DefaultClosingTime, s.DefaultHolidays, s.DigestTime,
            clock.LocalNow, clock.Problem, s.UpdatedAt, s.UpdatedBy, s.Name, s.ShortName, s.LoginMessage, Support(s), await LogosAsync());
}

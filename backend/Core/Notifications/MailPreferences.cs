using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Notifications;

/// <summary>
/// SOC-22: a user's choice for their email alerts. The role and groups of the account are recorded when the choice is
/// saved, then at each sign-in: the sending, done outside a session, deduces from them what the account sees (SOC-23).
/// Nothing is kept for an account that has made no choice (minimal personal data, ADM-12).
/// </summary>
public class MailPreference
{
    public const string None = "None", Immediate = "Immediate", Daily = "Daily digest";
    public static readonly string[] Modes = [None, Immediate, Daily];

    [Key, MaxLength(200)] public string Username { get; set; } = "";
    [MaxLength(20)] public string Mode { get; set; } = None;
    [MaxLength(255)] public string? Address { get; set; }
    [MaxLength(250)] public string DisplayName { get; set; } = "";
    [MaxLength(10)] public string Role { get; set; } = "User";
    /// <summary>AD groups of the account (CN, lower case), as JSON.</summary>
    public string Groups { get; set; } = "[]";
    /// <summary>Alerts sent up to this date; starting point of the next sending.</summary>
    public DateTime SentUntil { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<string> GroupList() => JsonSerializer.Deserialize<List<string>>(Groups) ?? [];

    /// <summary>Records the role and groups of the signed-in account.</summary>
    public void Snapshot(string displayName, string role, IEnumerable<string> groups)
    {
        (DisplayName, Role) = (displayName, role);
        Groups = JsonSerializer.Serialize(groups.Select(g => g.ToLowerInvariant()).Distinct().OrderBy(g => g).ToList());
    }

    /// <summary>At sign-in: an account that has made a choice has its role and groups refreshed.</summary>
    public static async Task RefreshAsync(AppDbContext db, string username, string displayName, string role, IEnumerable<string> groups)
    {
        var p = await db.MailPreferences.FindAsync(username.ToLowerInvariant());
        if (p is null) return;
        p.Snapshot(displayName, role, groups);
        await db.SaveChangesAsync();
    }
}

public record MailPreferenceDto(string? Mode, string? Address);
public record MailPreferenceView(string Mode, string? Address, bool MailEnabled);

/// <summary>SOC-22: my email choice (none, immediate, daily summary) and my address.</summary>
[ApiController]
[Route("api/me/mail-preferences")]
[Authorize(Policy = "User")]
public class MailPreferencesController(AppDbContext db) : ControllerBase
{
    private async Task<bool> MailEnabledAsync() => Platform.MailSender.Ready(await db.MailSettings.AsNoTracking().FirstOrDefaultAsync());

    [HttpGet]
    public async Task<MailPreferenceView> Get()
    {
        var p = await db.MailPreferences.AsNoTracking().FirstOrDefaultAsync(x => x.Username == User.MeKey());
        return new(p?.Mode ?? MailPreference.None, p?.Address, await MailEnabledAsync());
    }

    [HttpPut]
    public async Task<IActionResult> Put(MailPreferenceDto dto)
    {
        var mode = dto.Mode ?? MailPreference.None;
        if (!MailPreference.Modes.Contains(mode)) return BadRequest(new { message = $"Unknown choice: {mode} ({string.Join(", ", MailPreference.Modes)})." });
        var address = dto.Address?.Trim();
        if (string.IsNullOrEmpty(address)) address = null;
        if (address is not null && (!MailboxAddress.TryParse(address, out var parsed) || !parsed.Address.Contains('@') || address.Length > 255))
            return BadRequest(new { message = "Invalid email address." });
        if (mode != MailPreference.None && address is null) return BadRequest(new { message = "Give the address where emails are received." });

        var me = User.MeKey();
        var p = await db.MailPreferences.FindAsync(me);
        if (p is null)
        {
            if (mode == MailPreference.None) return Ok(new MailPreferenceView(mode, null, await MailEnabledAsync()));
            db.MailPreferences.Add(p = new MailPreference { Username = me, SentUntil = DateTime.UtcNow });
        }
        // Moving to a sending: start from now, without catching up on the history.
        if (p.Mode == MailPreference.None && mode != MailPreference.None) p.SentUntil = DateTime.UtcNow;
        (p.Mode, p.Address, p.UpdatedAt) = (mode, address, DateTime.UtcNow);
        var role = User.IsInRole("Admin") ? "Admin" : User.IsInRole("Manager") ? "Manager" : "User";
        p.Snapshot(User.FindFirst("displayName")?.Value ?? me, role, User.GroupKeys());
        // "None" without an address: nothing to keep.
        if (mode == MailPreference.None && address is null) db.MailPreferences.Remove(p);
        await db.SaveChangesAsync();
        return Ok(new MailPreferenceView(mode, address, await MailEnabledAsync()));
    }
}

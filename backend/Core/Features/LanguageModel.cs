using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Data;
using SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace SAloha.Api.Core.Features;

/// <summary>
/// OPT-20: the language model of the optional features (today the assisted CMDB alone), set by the Admin; a single
/// row (<c>Id</c> = 1), like SMTP (ADM-60). The key is encrypted by the vault (OPT-23).
/// </summary>
public class LanguageModelSettings
{
    public const string InSi = "On-premises", Hosted = "Hosted outside";
    public static readonly string[] Locations = [InSi, Hosted];

    public int Id { get; set; } = 1;
    public bool Enabled { get; set; }
    [MaxLength(20)] public string Location { get; set; } = InSi;
    [MaxLength(255)] public string Url { get; set; } = "";
    [MaxLength(100)] public string Model { get; set; } = "";
    public string? EncryptedKey { get; set; }
    public int TimeoutSeconds { get; set; } = 120;
    public int MaxResponseKb { get; set; } = 64;
    /// <summary>OPT-22: explicit confirmation that a hosted model receives data outside the information system; null otherwise.</summary>
    public DateTime? HostedConfirmedAt { get; set; }
    [MaxLength(200)] public string? HostedConfirmedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    [MaxLength(200)] public string? UpdatedBy { get; set; }

    public bool Ready => Enabled && Url != "" && Model != "";
}

/// <summary>Input of the settings. <c>Key</c> absent: unchanged; empty: cleared. <c>ConfirmHosted</c>: OPT-22.</summary>
public record LanguageModelDto(bool Enabled, string? Location, string? Url, string? Model, string? Key, int TimeoutSeconds = 120,
    int MaxResponseKb = 64, bool ConfirmHosted = false);

/// <summary>The settings as the interface sees them: never the key, only whether it is saved (OPT-23).</summary>
public record LanguageModelView(bool Enabled, string Location, string Url, string Model, bool HasKey, int TimeoutSeconds, int MaxResponseKb,
    bool DataLeavesSi, DateTime? HostedConfirmedAt, string? HostedConfirmedBy, DateTime? UpdatedAt, string? UpdatedBy)
{
    public static LanguageModelView From(LanguageModelSettings s) => new(s.Enabled, s.Location, s.Url, s.Model, s.EncryptedKey is not null,
        s.TimeoutSeconds, s.MaxResponseKb, s.Location == LanguageModelSettings.Hosted, s.HostedConfirmedAt, s.HostedConfirmedBy, s.UpdatedAt, s.UpdatedBy);
}

/// <summary>
/// OPT-27: trace of a call to the model, handed over by the container (or by the test), without the prompt or the
/// response in clear text: the pseudonymised input only leaves its SHA-256 hash. Kept 90 days (<c>Features:LanguageModelCallRetentionDays</c>).
/// </summary>
public class LanguageModelCall
{
    public const string Valid = "valid", NonConforming = "non-conforming", TimedOut = "timeout", Failed = "error";
    public static readonly string[] Outcomes = [Valid, NonConforming, TimedOut, Failed];
    /// <summary>The page's test (OPT-26) is traced under this name, outside any feature.</summary>
    public const string EssayFeature = "language-model", EssayTask = "test";

    public long Id { get; set; }
    public DateTime At { get; set; }
    [MaxLength(50)] public string Feature { get; set; } = "";
    [MaxLength(50)] public string Task { get; set; } = "";
    [MaxLength(100)] public string Model { get; set; } = "";
    [MaxLength(20)] public string Location { get; set; } = "";
    [MaxLength(20)] public string PromptVersion { get; set; } = "";
    [MaxLength(64)] public string InputHash { get; set; } = "";
    public int DurationMs { get; set; }
    [MaxLength(20)] public string Outcome { get; set; } = "";
    public int Attempts { get; set; }
    /// <summary>OPT-25: responses set aside (non-compliant) during the call.</summary>
    public int Rejected { get; set; }
    [MaxLength(500)] public string? Error { get; set; }
}

/// <summary>Trace handed over by the container; same fields as <see cref="LanguageModelCall"/>, without the identifier or the date.</summary>
public record LanguageModelCallInput(string? Feature, string? Task, string? Model, string? Location, string? PromptVersion, string? InputHash,
    int DurationMs, string? Outcome, int Attempts, int Rejected, string? Error)
{
    /// <summary>Bounded fields; returns the reason for a refusal, or null.</summary>
    public string? Invalid(bool essay = false)
    {
        if (!essay && FeatureCatalog.ByKey(Feature)?.Container != FeatureCatalog.FeaturesContainer) return $"Unknown feature: {Feature}.";
        if (!LanguageModelCall.Outcomes.Contains(Outcome)) return $"Unknown outcome: {Outcome}. Values: {string.Join(", ", LanguageModelCall.Outcomes)}.";
        if (string.IsNullOrWhiteSpace(Task) || Task.Length > 50 || (PromptVersion?.Length ?? 0) > 20 || (Model?.Length ?? 0) > 100) return "Task, version or model out of bounds.";
        if (InputHash is null || !System.Text.RegularExpressions.Regex.IsMatch(InputHash, "^[0-9a-f]{64}$")) return "SHA-256 fingerprint expected, in lowercase hexadecimal.";
        if (DurationMs < 0 || Attempts < 0 || Rejected < 0) return "Duration, attempts and discarded responses must be positive.";
        return null;
    }

    public LanguageModelCall ToEntity(string feature) => new()
    {
        At = DateTime.UtcNow, Feature = feature, Task = Task!, Model = Model ?? "", Location = Location is { Length: <= 20 } l ? l : "",
        PromptVersion = PromptVersion ?? "", InputHash = InputHash!, DurationMs = DurationMs, Outcome = Outcome!, Attempts = Attempts, Rejected = Rejected,
        Error = Error is null ? null : Error.Length > 500 ? Error[..500] : Error,
    };
}

/// <summary>OPT-26: result of the test, without a secret; <c>Outcome</c> and <c>DurationMs</c> when the container answered.</summary>
public record LanguageModelTestResult(bool Ok, string Message, string? Outcome = null, int? DurationMs = null);

/// <summary>OPT-27: counters taken from the traces, per feature and outcome, over a period.</summary>
public record LanguageModelUsageRow(string Feature, string Outcome, int Count, int AverageMs, int Rejected, DateTime Last);
public record LanguageModelUsage(int Days, List<LanguageModelUsageRow> Rows);

/// <summary>
/// OPT-22: an address resolves; a single address outside the private ranges (RFC 1918, RFC 4193), loopback and
/// link-local makes it "outside the information system".
/// </summary>
public static class LanguageModelLocation
{
    public static bool IsInternal(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip)) return true;
        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = ip.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254);
        }
        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            var b = ip.GetAddressBytes();
            return (b[0] & 0xFE) == 0xFC || ip.IsIPv6LinkLocal;   // fc00::/7 (RFC 4193), fe80::/10
        }
        return false;
    }

    /// <summary>Addresses of the host, and the first one outside the information system; error message if the host does not resolve.</summary>
    public static async Task<(IPAddress? Outside, string? Error)> ResolveAsync(Uri uri, CancellationToken ct)
    {
        IPAddress[] addresses;
        try
        {
            addresses = IPAddress.TryParse(uri.Host.Trim('[', ']'), out var literal) ? [literal] : await Dns.GetHostAddressesAsync(uri.DnsSafeHost, ct);
        }
        catch (SocketException) { return (null, $"Address not found: {uri.Host} does not resolve."); }
        if (addresses.Length == 0) return (null, $"Address not found: {uri.Host} does not resolve.");
        return (addresses.FirstOrDefault(a => !IsInternal(a)), null);
    }
}

/// <summary>
/// Administration › Optional features › Language model (OPT-20, OPT-22, OPT-23). Each setting changed is traced in
/// the audit log, the key only as "changed" or "cleared" (OPT-07).
/// </summary>
[ApiController]
[Route("api/admin/settings/language-model")]
[Authorize(Policy = "Admin")]
public class LanguageModelController(AppDbContext db, CredentialVault vault, FeaturesClient features) : ControllerBase
{
    public const string AuditReference = "Language model";

    [HttpGet]
    public async Task<LanguageModelView> Get() =>
        LanguageModelView.From(await db.LanguageModelSettings.AsNoTracking().FirstOrDefaultAsync() ?? new LanguageModelSettings());

    [HttpPut]
    public async Task<IActionResult> Put(LanguageModelDto dto)
    {
        var location = dto.Location ?? LanguageModelSettings.InSi;
        if (!LanguageModelSettings.Locations.Contains(location))
            return BadRequest(new { message = $"Unknown location: “{location}”. Values: {string.Join(", ", LanguageModelSettings.Locations)}." });
        var url = dto.Url?.Trim().TrimEnd('/') ?? "";
        var model = dto.Model?.Trim() ?? "";
        if (dto.TimeoutSeconds is < 10 or > 300) return BadRequest(new { message = "Request time limit: from 10 to 300 seconds." });
        if (dto.MaxResponseKb is < 1 or > 1024) return BadRequest(new { message = "Maximum size of a response: from 1 to 1,024 KB." });
        if (dto.Enabled && (url == "" || model == "")) return BadRequest(new { message = "Address and model name required to switch it on." });
        if (url != "")
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.Query != "" || uri.UserInfo != ""
                || !uri.AbsolutePath.TrimEnd('/').EndsWith("/v1", StringComparison.Ordinal))
                return BadRequest(new { message = "Invalid address: the model's API in http(s), ending with /v1 (for example http://model.internal:11434/v1)." });
            // OPT-22: the declared location must cover the resolved address.
            var (outside, error) = await LanguageModelLocation.ResolveAsync(uri, HttpContext.RequestAborted);
            if (error is not null) return BadRequest(new { message = error });
            if (outside is not null && location == LanguageModelSettings.InSi)
                return BadRequest(new { message = $"{uri.Host} resolves outside the IT estate ({outside}): declare the model “{LanguageModelSettings.Hosted}”." });
        }
        if (!string.IsNullOrEmpty(dto.Key) && !vault.Configured) return BadRequest(new { message = CredentialVault.NotConfigured });

        var s = await db.LanguageModelSettings.FirstOrDefaultAsync();
        if (s is null) db.LanguageModelSettings.Add(s = new LanguageModelSettings());
        var hosted = location == LanguageModelSettings.Hosted;
        // OPT-22: declaring a hosted model requires an explicit confirmation, at each move to "hosted".
        if (hosted && s.Location != LanguageModelSettings.Hosted && !dto.ConfirmHosted)
            return BadRequest(new { message = "Confirm that the data sent to the model leaves the IT estate (and record it in the register of processing activities)." });
        var key = dto.Key is null ? s.EncryptedKey : dto.Key == "" ? null : vault.Protect(dto.Key);
        var me = User.Identity?.Name ?? "";
        var display = User.FindFirst("displayName")?.Value ?? me;
        string Yes(bool v) => v ? "yes" : "no";
        foreach (var (field, old, @new) in new (string, string?, string?)[]
        {
            ("enabled", Yes(s.Enabled), Yes(dto.Enabled)), ("location", s.Location, location), ("url", s.Url, url), ("model", s.Model, model),
            ("timeoutSeconds", s.TimeoutSeconds.ToString(), dto.TimeoutSeconds.ToString()), ("maxResponseKb", s.MaxResponseKb.ToString(), dto.MaxResponseKb.ToString()),
            ("key", null, s.EncryptedKey == key ? null : key is null ? "erased" : "changed"),
        }.Where(c => c.Item2 != c.Item3))
            db.AuditEntries.Add(new AuditEntry
            {
                EntityType = FeaturesController.AuditType, EntityId = 1, Reference = AuditReference, Action = AuditEntry.Modification,
                Field = field, OldValue = old, NewValue = @new, Author = me, AuthorDisplayName = display, At = DateTime.UtcNow,
            });
        if (hosted && s.Location != LanguageModelSettings.Hosted) (s.HostedConfirmedAt, s.HostedConfirmedBy) = (DateTime.UtcNow, display);
        if (!hosted) (s.HostedConfirmedAt, s.HostedConfirmedBy) = (null, null);
        (s.Enabled, s.Location, s.Url, s.Model, s.EncryptedKey, s.TimeoutSeconds, s.MaxResponseKb, s.UpdatedAt, s.UpdatedBy) =
            (dto.Enabled, location, url, model, key, dto.TimeoutSeconds, dto.MaxResponseKb, DateTime.UtcNow, display);
        await db.SaveChangesAsync();
        return Ok(LanguageModelView.From(s));
    }

    /// <summary>Response of the container to the test: the trace of the call (OPT-27).</summary>
    private record EssayReply(LanguageModelCallInput Call);

    /// <summary>
    /// OPT-26: test with the saved settings, even disabled, the assisted CMDB switched off included: a short request goes
    /// through the <c>features</c> container (<c>POST /language-model/test</c>), which pseudonymises, calls and validates
    /// as for a task. The result reads without a secret, like ADM-63; the test is traced (OPT-27).
    /// </summary>
    [HttpPost("test")]
    public async Task<IActionResult> Test()
    {
        var s = await db.LanguageModelSettings.AsNoTracking().FirstOrDefaultAsync();
        if (s is null || s.Url == "" || s.Model == "") return BadRequest(new { message = "Save the model's address and name first." });
        if (s.EncryptedKey is not null && !vault.Configured) return BadRequest(new { message = CredentialVault.NotConfigured });
        var settings = new { s.Enabled, s.Location, s.Url, s.Model, Key = s.EncryptedKey is null ? null : vault.Unprotect(s.EncryptedKey), s.TimeoutSeconds, s.MaxResponseKb };
        // Two attempts at most (OPT-25), each bounded by the set timeout.
        var (reply, failure) = await features.EssayAsync<EssayReply>("/language-model/test", settings,
            TimeSpan.FromSeconds(s.TimeoutSeconds * 2 + 10), HttpContext.RequestAborted);
        if (reply?.Call is not { } call || call.Invalid(essay: true) is not null)
            return Ok(new LanguageModelTestResult(false, $"Features container unreachable or out of contract: {failure ?? "unreadable response"}."));
        db.LanguageModelCalls.Add(call.ToEntity(LanguageModelCall.EssayFeature));
        await db.SaveChangesAsync();
        var message = call.Outcome switch
        {
            LanguageModelCall.Valid => $"Model {s.Model} reachable: valid JSON response in {call.DurationMs} ms.",
            LanguageModelCall.NonConforming => $"Model reachable, but its response does not match the trial's schema: {call.Error}",
            LanguageModelCall.TimedOut => $"No response from the model within {s.TimeoutSeconds} s.",
            _ => $"Failure: {call.Error}",
        };
        return Ok(new LanguageModelTestResult(call.Outcome == LanguageModelCall.Valid, message, call.Outcome, call.DurationMs));
    }

    /// <summary>OPT-27: counters of the calls, per feature and outcome, over the last <paramref name="days"/> days (1 to 90).</summary>
    [HttpGet("usage")]
    public async Task<LanguageModelUsage> Usage(int days = 30)
    {
        days = Math.Clamp(days, 1, 90);
        var since = DateTime.UtcNow.AddDays(-days);
        var rows = await db.LanguageModelCalls.AsNoTracking().Where(c => c.At >= since)
            .GroupBy(c => new { c.Feature, c.Outcome })
            .Select(g => new LanguageModelUsageRow(g.Key.Feature, g.Key.Outcome, g.Count(), (int)g.Average(c => c.DurationMs), g.Sum(c => c.Rejected), g.Max(c => c.At)))
            .ToListAsync();
        return new LanguageModelUsage(days, rows.OrderBy(r => r.Feature).ThenBy(r => Array.IndexOf(LanguageModelCall.Outcomes, r.Outcome)).ToList());
    }
}

/// <summary>
/// OPT-23: the <c>features</c> container reads the settings, key included, on the internal port, when a feature that
/// uses them is enabled (403 otherwise). It writes it nowhere. Saved but disabled settings can also be read: the test
/// (OPT-26) uses them.
/// </summary>
[ApiController]
[Route("internal/language-model")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
[InternalFeature(FeatureCatalog.AssistedCmdb)]
public class InternalLanguageModelController(AppDbContext db, CredentialVault vault) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var s = await db.LanguageModelSettings.AsNoTracking().FirstOrDefaultAsync() ?? new LanguageModelSettings();
        return Ok(new { s.Enabled, s.Location, s.Url, s.Model, Key = s.EncryptedKey is null ? null : vault.Unprotect(s.EncryptedKey), s.TimeoutSeconds, s.MaxResponseKb });
    }

    /// <summary>OPT-27: trace of a call, handed over by the container after each task; 400 outside the bounds.</summary>
    [HttpPost("calls")]
    public async Task<IActionResult> Trace(LanguageModelCallInput call)
    {
        if (call.Invalid() is { } refused) return BadRequest(new { message = refused });
        var entity = call.ToEntity(call.Feature!);
        db.LanguageModelCalls.Add(entity);
        await db.SaveChangesAsync();
        return StatusCode(StatusCodes.Status201Created, new { id = entity.Id });
    }
}

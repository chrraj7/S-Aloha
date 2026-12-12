using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace SAloha.Api.Modules.ServiceConfigurationManagement.Controllers;

/// <summary>
/// Agents d'inventaire, côté gestionnaires (ADR-0026) : jetons d'enrôlement (CFG-58), suivi et
/// révocation des agents (CFG-62), fréquence d'envoi du périmètre (CFG-61). Un gestionnaire ne
/// voit et ne gère que les périmètres qu'il gère (PER-06).
/// </summary>
[ApiController]
[Route("api/discovery")]
[Authorize(Policy = "User")]
public class AgentsController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    private string Me => User.FindFirst("displayName")?.Value ?? User.Identity?.Name ?? "";

    private async Task<(PerimeterScope Scope, List<int> Managed)?> ManagerAsync()
    {
        var scope = await access.GetAsync();
        var managed = scope.ManagedIds.ToList();
        return scope.Global || managed.Count > 0 ? (scope, managed) : null;
    }

    private static object TokenView(AgentEnrollmentToken t, DateTime now) => new
    {
        t.Id, t.PerimeterId, t.Name, t.ExpiresAt, t.MaxUses, t.Uses, t.CreatedBy, t.CreatedAt, t.RevokedAt, t.RevokedBy,
        State = t.State(now)
    };

    [HttpGet("agent-tokens")]
    public async Task<IActionResult> Tokens()
    {
        if (await ManagerAsync() is not { } m) return Forbid();
        var (scope, managed) = m;
        var now = DateTime.UtcNow;
        var tokens = await db.AgentEnrollmentTokens.AsNoTracking().Where(t => scope.Global || managed.Contains(t.PerimeterId))
            .OrderByDescending(t => t.CreatedAt).ToListAsync();
        return Ok(tokens.Select(t => TokenView(t, now)));
    }

    /// <summary>CFG-58 : le jeton n'est rendu qu'ici, une seule fois ; seule son empreinte est gardée.</summary>
    [HttpPost("agent-tokens")]
    public async Task<IActionResult> CreateToken(AgentTokenDto dto)
    {
        var name = (dto.Name ?? "").Trim();
        if (name.Length is 0 or > 100) return BadRequest(new { message = "Name the token (100 characters at most)." });
        var days = dto.ValidityDays ?? 7;
        if (days is < 1 or > 90) return BadRequest(new { message = "Validity from 1 to 90 days." });
        var uses = dto.MaxUses ?? 100;
        if (uses is < 1 or > 10_000) return BadRequest(new { message = "Number of enrolments allowed from 1 to 10,000." });
        var (perimeter, error, forbidden) = await access.ChooseAsync(dto.PerimeterId);
        if (forbidden) return Forbid();
        if (error is not null) return BadRequest(new { message = error });
        if (!(await access.GetAsync()).ManagerOn(perimeter!.Value)) return Forbid();

        var secret = AgentReports.NewSecret(AgentEnrollmentToken.Prefix);
        var token = new AgentEnrollmentToken
        {
            PerimeterId = perimeter.Value, Name = name, Hash = AgentReports.HashOf(secret),
            ExpiresAt = DateTime.UtcNow.AddDays(days), MaxUses = uses, CreatedBy = Me
        };
        db.AgentEnrollmentTokens.Add(token);
        await db.SaveChangesAsync();
        return Ok(new { Token = secret, Detail = TokenView(token, DateTime.UtcNow) });
    }

    [HttpDelete("agent-tokens/{id:int}")]
    public async Task<IActionResult> RevokeToken(int id)
    {
        var token = await db.AgentEnrollmentTokens.FirstOrDefaultAsync(t => t.Id == id);
        if (token is null || !(await access.GetAsync()).ManagerOn(token.PerimeterId)) return NotFound();
        if (token.RevokedAt is null) (token.RevokedAt, token.RevokedBy) = (DateTime.UtcNow, Me);
        await db.SaveChangesAsync();
        return Ok(TokenView(token, DateTime.UtcNow));
    }

    /// <summary>
    /// CFG-62 : agents des périmètres gérés, avec leur actif du sas ; un agent silencieux depuis
    /// plus de 30 jours, ou d'une version antérieure à celle de l'API, est signalé. Fréquence
    /// d'envoi de chaque périmètre géré (CFG-61).
    /// </summary>
    [HttpGet("agents")]
    public async Task<IActionResult> Agents()
    {
        if (await ManagerAsync() is not { } m) return Forbid();
        var (scope, managed) = m;
        var now = DateTime.UtcNow;
        var agents = await db.DiscoveryAgents.AsNoTracking().Where(a => scope.Global || managed.Contains(a.PerimeterId))
            .OrderBy(a => a.RevokedAt != null).ThenBy(a => a.Hostname).ToListAsync();
        var assetIds = agents.Where(a => a.AssetId != null).Select(a => a.AssetId!.Value).ToList();
        var assets = await db.Set<DiscoveredAsset>().AsNoTracking().Where(x => assetIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => new { x.Id, x.Status, x.Hostname, x.IpAddress });
        var perimeters = await db.Perimeters.AsNoTracking().Where(p => p.DeletedAt == null && (scope.Global || managed.Contains(p.Id)))
            .OrderBy(p => p.Name).Select(p => new { p.Id, p.Name, IntervalHours = p.AgentIntervalHours }).ToListAsync();
        return Ok(new
        {
            ApiVersion = AgentReports.ApiVersion,
            Perimeters = perimeters,
            Agents = agents.Select(a => new
            {
                a.Id, a.PerimeterId, a.Hostname, a.OperatingSystem, a.AgentVersion, a.EnrolledAt, a.LastReportAt,
                a.RevokedAt, a.RevokedBy,
                Asset = a.AssetId is { } id ? assets.GetValueOrDefault(id) : null,
                FollowUp = AgentReports.FollowUp(a, now)
            })
        });
    }

    [HttpDelete("agents/{id:int}")]
    public async Task<IActionResult> RevokeAgent(int id)
    {
        var agent = await db.DiscoveryAgents.FirstOrDefaultAsync(a => a.Id == id);
        if (agent is null || !(await access.GetAsync()).ManagerOn(agent.PerimeterId)) return NotFound();
        if (agent.RevokedAt is null) (agent.RevokedAt, agent.RevokedBy) = (DateTime.UtcNow, Me);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>CFG-61 : intervalle d'envoi des agents du périmètre, de 1 à 168 heures.</summary>
    [HttpPut("agents/settings")]
    public async Task<IActionResult> Settings(AgentIntervalDto dto)
    {
        if (dto.IntervalHours is < AgentReports.MinIntervalHours or > AgentReports.MaxIntervalHours)
            return BadRequest(new { message = $"Interval from {AgentReports.MinIntervalHours} to {AgentReports.MaxIntervalHours} hours." });
        var perimeter = await db.Perimeters.FirstOrDefaultAsync(p => p.Id == dto.PerimeterId && p.DeletedAt == null);
        if (perimeter is null || !(await access.GetAsync()).ManagerOn(perimeter.Id)) return NotFound();
        perimeter.AgentIntervalHours = dto.IntervalHours;
        await db.SaveChangesAsync();
        return Ok(new { perimeter.Id, IntervalHours = perimeter.AgentIntervalHours });
    }
}

/// <summary>
/// Routes de l'agent d'inventaire lui-même, sans session (ADR-0026) : enrôlement par jeton
/// (CFG-59), puis dépôt de rapports par l'identité d'agent (CFG-60, CFG-61), en-tête
/// <c>Authorization: Agent &lt;identifiant&gt;.&lt;secret&gt;</c>. Elles ne s'exposent pas hors du
/// réseau de l'organisation.
/// </summary>
[ApiController]
[Route("api/agent")]
[AllowAnonymous]
public class AgentController(AppDbContext db, MatchingEngine matching) : ControllerBase
{
    private string Address => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    [HttpPost("enroll")]
    public async Task<IActionResult> Enroll(AgentEnrollDto dto)
    {
        var now = DateTime.UtcNow;
        if (AgentEnrollGuard.Blocked(Address, now))
        {
            Response.Headers.RetryAfter = (60 - now.Second).ToString();
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }
        var hash = AgentReports.HashOf((dto.Token ?? "").Trim());
        var token = await db.AgentEnrollmentTokens.FirstOrDefaultAsync(t => t.Hash == hash);
        if (token is null || token.State(now) != AgentEnrollmentToken.Active)
        {
            AgentEnrollGuard.Failed(Address, now);
            return Unauthorized();
        }
        var hostname = (dto.Hostname ?? "").Trim().TrimEnd('.').ToLowerInvariant();
        if (hostname.Length is 0 or > 200) return BadRequest(new { message = "Host name required (200 characters at most)." });

        // Réenrôlé dans le même périmètre : l'identité précédente est révoquée, son actif gardé.
        var previous = await db.DiscoveryAgents.Where(a => a.PerimeterId == token.PerimeterId && a.Hostname == hostname && a.RevokedAt == null)
            .OrderByDescending(a => a.EnrolledAt).ToListAsync();
        foreach (var p in previous) (p.RevokedAt, p.RevokedBy) = (now, "Re-enrolment");

        var secret = AgentReports.NewSecret(DiscoveryAgent.SecretPrefix);
        var agent = new DiscoveryAgent
        {
            PerimeterId = token.PerimeterId, Hostname = hostname, TokenId = token.Id, EnrolledAt = now,
            OperatingSystem = Cut(dto.OperatingSystem, 150), AgentVersion = Cut(dto.AgentVersion, 30),
            SecretHash = AgentReports.HashOf(secret), AssetId = previous.FirstOrDefault()?.AssetId
        };
        db.DiscoveryAgents.Add(agent);
        token.Uses++;
        await db.SaveChangesAsync();
        var interval = await IntervalAsync(agent.PerimeterId);
        return StatusCode(StatusCodes.Status201Created, new { AgentId = agent.Id, Secret = secret, IntervalHours = interval });
    }

    /// <summary>
    /// CFG-60 : le rapport entre au sas du périmètre de l'agent, source « Agent », rapproché comme
    /// les autres ; rien n'est écrit dans la CMDB. La réponse donne l'intervalle d'envoi (CFG-61).
    /// </summary>
    [HttpPost("report")]
    public async Task<IActionResult> Report(CancellationToken ct)
    {
        var agent = await AuthenticateAsync();
        if (agent is null) return Unauthorized();
        if (Request.ContentLength > AgentReports.MaxReportBytes) return StatusCode(StatusCodes.Status413PayloadTooLarge);

        var now = DateTime.UtcNow;
        if (agent.LastReportAt is { } last && now - last < AgentReports.MinReportGap)
        {
            Response.Headers.RetryAfter = ((int)Math.Ceiling((AgentReports.MinReportGap - (now - last)).TotalSeconds)).ToString();
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }

        using var body = new MemoryStream();
        var buffer = new byte[64 * 1024];
        int read;
        while ((read = await Request.Body.ReadAsync(buffer, ct)) > 0)
        {
            body.Write(buffer, 0, read);
            if (body.Length > AgentReports.MaxReportBytes) return StatusCode(StatusCodes.Status413PayloadTooLarge);
        }
        AgentReportDto? report;
        try { report = JsonSerializer.Deserialize<AgentReportDto>(body.ToArray(), JsonSerializerOptions.Web); }
        catch (JsonException) { return BadRequest(new { message = "Unreadable report (JSON expected)." }); }
        if (report is null || string.IsNullOrWhiteSpace(report.Hostname))
            return BadRequest(new { message = "Report without a host name." });

        var result = await matching.IngestAsync(agent.PerimeterId, null, [AgentReports.ToObservation(report)], ct);
        agent.AssetId = result.Assets.FirstOrDefault()?.Id ?? agent.AssetId;
        agent.LastReportAt = now;
        agent.OperatingSystem = Cut(string.Join(' ', new[] { report.OperatingSystem, report.OsVersion }.Where(x => !string.IsNullOrWhiteSpace(x))), 150)
                                ?? agent.OperatingSystem;
        agent.AgentVersion = Cut(report.AgentVersion, 30) ?? agent.AgentVersion;
        await db.SaveChangesAsync(ct);
        return Ok(new { IntervalHours = await IntervalAsync(agent.PerimeterId) });
    }

    private async Task<int> IntervalAsync(int perimeterId) =>
        await db.Perimeters.Where(p => p.Id == perimeterId).Select(p => (int?)p.AgentIntervalHours).FirstOrDefaultAsync()
        ?? AgentReports.DefaultIntervalHours;

    /// <summary>Identité d'agent de l'en-tête, non révoquée ; null sinon (401 sans détail).</summary>
    private async Task<DiscoveryAgent?> AuthenticateAsync()
    {
        const string scheme = "Agent ";
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith(scheme, StringComparison.Ordinal)) return null;
        var value = header[scheme.Length..].Trim();
        var dot = value.IndexOf('.');
        if (dot <= 0 || !int.TryParse(value[..dot], out var id)) return null;
        var agent = await db.DiscoveryAgents.FirstOrDefaultAsync(a => a.Id == id);
        return agent is { RevokedAt: null } && AgentReports.SameHash(agent.SecretHash, AgentReports.HashOf(value[(dot + 1)..])) ? agent : null;
    }

    private static string? Cut(string? v, int max)
    {
        v = v?.Trim();
        return string.IsNullOrEmpty(v) ? null : v.Length <= max ? v : v[..max];
    }
}

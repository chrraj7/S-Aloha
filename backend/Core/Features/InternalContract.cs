using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Features;

/// <summary>
/// OPT-11: the internal routes (<c>/internal/…</c>) only exist on the internal port (<c>Features:InternalPort</c>,
/// 8081), published nowhere and not relayed by nginx; this port serves nothing else. The port is that of the
/// connection, never the Host header, which a client chooses.
/// </summary>
public static class InternalPort
{
    public const string Prefix = "/internal";

    public static Func<HttpContext, Func<Task>, Task> Guard(IConfiguration config)
    {
        var port = config.GetValue("Features:InternalPort", 0);
        return async (http, next) =>
        {
            var isInternal = http.Request.Path.StartsWithSegments(Prefix);
            var onInternalPort = port > 0 && http.Connection.LocalPort == port;
            if (isInternal != onInternalPort && !(onInternalPort && http.Request.Path.StartsWithSegments("/health")))
            {
                http.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }
            await next();
        };
    }
}

/// <summary>
/// OPT-10: the <c>features</c> container authenticates with its token (<c>Features:Token</c>), compared in
/// constant time; a token that is absent or shorter than 32 characters opens nothing. The token is never logged.
/// </summary>
public class ContainerTokenHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
    IConfiguration config) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "FeatureContainer", Role = "FeatureContainer", Policy = "FeatureContainer";
    public const int MinLength = 32;

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var expected = config["Features:Token"] ?? "";
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.Ordinal)) return Task.FromResult(AuthenticateResult.NoResult());
        if (expected.Length < MinLength) return Task.FromResult(AuthenticateResult.Fail("Container token not configured."));
        var given = Encoding.UTF8.GetBytes(header["Bearer ".Length..]);
        if (!CryptographicOperations.FixedTimeEquals(given, Encoding.UTF8.GetBytes(expected)))
            return Task.FromResult(AuthenticateResult.Fail("Container token refused."));
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, FeatureCatalog.FeaturesContainer), new Claim(ClaimTypes.Role, Role)], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}

/// <summary>
/// OPT-04, OPT-13: an internal read is only served to the container if one of the features that use it is
/// enabled; otherwise 403. Set on a controller or an action of <c>/internal/…</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class InternalFeatureAttribute(params string[] keys) : Attribute, IAsyncActionFilter
{
    public string[] Keys { get; } = keys.Select(k => FeatureCatalog.ByKey(k)?.Key ?? throw new ArgumentException($"Unknown feature: {k}", nameof(keys))).ToArray();

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var enabled = await context.HttpContext.RequestServices.GetRequiredService<IFeatureGate>().EnabledAsync(context.HttpContext.RequestAborted);
        if (!Keys.Any(enabled.Contains))
        {
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
            return;
        }
        await next();
    }
}

/// <summary>
/// OPT-12: event stream read by the <c>features</c> container, with a cursor. Only the types read by an enabled
/// feature are served; no enabled feature: 403 (OPT-04).
/// </summary>
[ApiController]
[Route("internal/events")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
public class InternalEventsController(AppDbContext db, IFeatureGate gate) : ControllerBase
{
    public const int MaxLimit = 500;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] long after = 0, [FromQuery] int limit = MaxLimit)
    {
        var enabled = await gate.EnabledAsync(HttpContext.RequestAborted);
        var types = FeatureEventSources.AllTypes.Where(t => FeatureEventSources.ConsumedBy(t, enabled)).ToList();
        if (types.Count == 0) return Forbid();
        limit = Math.Clamp(limit, 1, MaxLimit);
        var events = await db.FeatureEvents.AsNoTracking().Where(e => e.Id > after && types.Contains(e.Type))
            .OrderBy(e => e.Id).Take(limit).Select(e => FeatureEventView.From(e)).ToListAsync();
        var oldest = await db.FeatureEvents.MinAsync(e => (long?)e.Id) ?? 0;
        return Ok(new
        {
            Events = events,
            Next = events.Count > 0 ? events[^1].Id : after,
            // The container missed purged events (more than 7 days behind): it starts again from a complete state.
            Gap = after > 0 && oldest > after + 1,
        });
    }
}

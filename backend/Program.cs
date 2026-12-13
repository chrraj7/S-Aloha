using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Observability;
using SAloha.Api.Core.Search;
using SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

var builder = WebApplication.CreateBuilder(args);

// O2 (ADR-0017): JSON log, OpenTelemetry traces and metrics (OTLP export if configured).
builder.AddObservability();

// Hybrid search (ADR-0013): derived index, kept up to date in the background at each
// save of an article, a problem or an incident.
builder.Services.AddSingleton<IndexQueue>();
builder.Services.AddSingleton<SearchIndexInterceptor>();
builder.Services.AddHttpClient<IEmbeddingClient, OllamaEmbeddingClient>();
builder.Services.AddScoped<SearchIndexer>();
builder.Services.AddScoped<HybridSearch>();
builder.Services.AddScoped<SAloha.Api.Core.Perimeters.PerimeterAccess>();
builder.Services.AddScoped<SAloha.Api.Core.Notifications.Notifier>();
builder.Services.AddScoped<SAloha.Api.Core.Notifications.DatedEvents>();
builder.Services.AddHostedService<SAloha.Api.Core.Notifications.DatedEventsWorker>();
builder.Services.AddHostedService<IndexWorker>();

// Automatic discovery (CFG-40 to CFG-47): collectors, vault, reconciliation, run queue.
builder.Services.AddSingleton<SAloha.Api.Core.Administration.Heartbeats>();
// Optional features (ADR-0023): the Admin's choice, health check of the containers.
builder.Services.AddSingleton<SAloha.Api.Core.Features.IFeatureGate, SAloha.Api.Core.Features.FeatureGate>();
builder.Services.AddHttpClient<SAloha.Api.Core.Features.ContainerProbe>();
// OPT-16: calls to the features container, bounded to 2 s and to 1 MiB of response.
builder.Services.AddHttpClient<SAloha.Api.Core.Features.FeaturesClient>(c =>
    c.MaxResponseContentBufferSize = SAloha.Api.Core.Features.FeaturesClient.MaxResponseBytes);
builder.Services.AddScoped<SAloha.Api.Core.Features.FeatureStatus>();
builder.Services.AddSingleton<SAloha.Api.Core.Features.FeatureEventsInterceptor>();
builder.Services.AddHostedService<SAloha.Api.Core.Features.FeatureEventsRetention>();
builder.Services.AddHostedService<SAloha.Api.Core.Features.ProposalsRetention>();
builder.Services.AddScoped<SAloha.Api.Core.Administration.Duplicates>();
builder.Services.AddSingleton<CredentialVault>();
// ORG-10, ORG-12: the organisation's time; the present instant can be replaced in the tests.
builder.Services.AddSingleton<SAloha.Api.Core.Organisation.UtcClock>();
builder.Services.AddSingleton<SAloha.Api.Core.Organisation.OrganisationClock>();
builder.Services.AddScoped<SAloha.Api.Core.Platform.MailSender>();
builder.Services.AddScoped<SAloha.Api.Core.Notifications.MailDispatch>();
builder.Services.AddScoped<SAloha.Api.Core.Platform.ObjectStorage>();
builder.Services.AddSingleton<DiscoveryQueue>();
builder.Services.AddScoped<IDiscoveryCollector, NetworkScanner>();
builder.Services.AddScoped<IDiscoveryCollector, SnmpCollector>();
builder.Services.AddScoped<IDiscoveryCollector, ActiveDirectoryCollector>();
builder.Services.AddScoped<IDiscoveryCollector, SshCollector>();
builder.Services.AddScoped<IDiscoveryCollector, ProxmoxCollector>();
builder.Services.AddScoped<IDiscoveryCollector, VCenterCollector>();
builder.Services.AddScoped<IDiscoveryCollector, WinRmCollector>();
builder.Services.AddScoped<MatchingEngine>();
builder.Services.AddScoped<DiscoveryRunner>();
builder.Services.AddHostedService<DiscoveryWorker>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<AuditInterceptor>();
builder.Services.AddHostedService<AuditRetention>();
// O1: catching up the SLA due dates in the background, without delaying start-up (INC-21).
builder.Services.AddHostedService<SAloha.Api.Modules.IncidentManagement.SlaBackfill>();

// Npgsql 10 tries GSSAPI (absent from the image) and writes outside the JSON log: disabled
// unless explicitly chosen in the connection string.
var connection = new Npgsql.NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Default"));
if (!(builder.Configuration.GetConnectionString("Default") ?? "").Contains("GSS Encryption Mode", StringComparison.OrdinalIgnoreCase))
    connection.GssEncryptionMode = Npgsql.GssEncryptionMode.Disable;
builder.Services.AddDbContext<AppDbContext>((sp, o) => o
    .UseNpgsql(connection.ConnectionString)
    .AddInterceptors(sp.GetRequiredService<SearchIndexInterceptor>(), sp.GetRequiredService<AuditInterceptor>(),
        sp.GetRequiredService<SAloha.Api.Core.Features.FeatureEventsInterceptor>()));

builder.Services.AddSingleton<LdapService>();
builder.Services.AddSingleton<IUserDirectory>(sp => sp.GetRequiredService<LdapService>());
builder.Services.AddSingleton<IAuthenticator>(sp => sp.GetRequiredService<LdapService>());
builder.Services.AddSingleton<IDirectoryRoster>(sp => sp.GetRequiredService<LdapService>());
builder.Services.AddSingleton<IAccountDirectory>(sp => sp.GetRequiredService<LdapService>());
builder.Services.AddHostedService<SAloha.Api.Core.Administration.LastLoginRetention>();
builder.Services.AddSingleton<TokenService>();

// MCP-03: a personal token ("Bearer sat_…") goes through its own scheme; everything else, through the session JWT.
const string SessionOrToken = "SessionOrPersonalToken";
builder.Services.AddAuthentication(SessionOrToken)
    .AddPolicyScheme(SessionOrToken, null, o => o.ForwardDefaultSelector = ctx =>
        PersonalTokens.Presented(ctx.Request) ? PersonalTokenHandler.SchemeName : JwtBearerDefaults.AuthenticationScheme)
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, PersonalTokenHandler>(PersonalTokenHandler.SchemeName, null)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            // S8: token issued for S-Aloha only (Jwt:Audience, the issuer by default).
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? builder.Configuration["Jwt:Issuer"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
        // S5 (ADR-0018): the browser presents the token through the HttpOnly session cookie.
        o.Events = new JwtBearerEvents { OnMessageReceived = SessionCookie.ReadToken };
    })
    // OPT-10: the container of the optional features, on the internal port only (OPT-11).
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, SAloha.Api.Core.Features.ContainerTokenHandler>(
        SAloha.Api.Core.Features.ContainerTokenHandler.SchemeName, null);
// Behind nginx: HTTPS is read from X-Forwarded-Proto (Secure cookie); only this scheme is taken over.
builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", p => p.RequireRole("Admin"))
    // PER-13: reference data without a perimeter (freezes, standard models, catalogue, end of life,
    // categories) is managed as a manager of at least one perimeter, not through the AD role (D4).
    .AddPolicy("Manager", p => p.RequireAssertion(async ctx =>
    {
        if (ctx.Resource is not HttpContext http) return false;
        var scope = await http.RequestServices.GetRequiredService<SAloha.Api.Core.Perimeters.PerimeterAccess>().GetAsync();
        return scope.Global || scope.ManagedIds.Count > 0;
    }))
    .AddPolicy("User", p => p.RequireRole("Admin", "Manager", "User"))
    .AddPolicy(SAloha.Api.Core.Features.ContainerTokenHandler.Policy, p => p
        .AddAuthenticationSchemes(SAloha.Api.Core.Features.ContainerTokenHandler.SchemeName)
        .RequireRole(SAloha.Api.Core.Features.ContainerTokenHandler.Role));

// EF entities carry their navigations both ways (Problem ↔ Analyses/Actions, Action ↔ RACI).
// Without IgnoreCycles, returning an entity just added to the context raised a JsonException
// AFTER saving: the first analysis of a problem was created in the database but answered 500.
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    // A2 (ADR-0016): no EF entity in a response or a request.
    o.JsonSerializerOptions.Converters.Add(new EntityGuard());
});
// O1: probes of the orchestrator; only readiness queries the database.
builder.Services.AddHealthChecks().AddCheck<DatabaseReady>("database", tags: ["ready"]);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// S3: external origins allowed, none by default — the frontend goes through nginx (same origin)
// and Vite proxies /api in development. Without a cookie: the token carries the call.
// #239: the Origin header never has a trailing slash and WithOrigins compares as it is: a value
// "https://portal/" would silently refuse the origin the operator thinks they are opening.
var corsOrigins = (builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .Select(o => o.Trim().TrimEnd('/')).ToArray();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// S7: no start outside development with the sample secrets.
SampleSecrets.Check(app.Configuration, app.Environment, app.Logger);

// Schema through EF migrations; a database created by the old EnsureCreated is taken over as it is.
// Then the built-in structure of the NIS 2 framework (ADR-0012), aligned at each start-up.
// O1: "--migrate" prepares the database and stops (deployment step: Job, init container).
var migrateOnly = args.Contains("--migrate");
using (var scope = app.Services.CreateScope())
    DatabaseSchema.Prepare(scope.ServiceProvider.GetRequiredService<AppDbContext>(), app.Configuration, app.Logger, migrateOnly);
if (migrateOnly)
{
    app.Logger.LogInformation("Database prepared (--migrate): stopping without serving the API.");
    return;
}

app.UseSwagger();
app.UseSwaggerUI();
app.Use(Telemetry.TraceparentHeader);
// OPT-11: internal routes on the internal port only, and nothing else on this port.
app.Use(SAloha.Api.Core.Features.InternalPort.Guard(app.Configuration));
app.UseForwardedHeaders();
app.UseCors();
app.UseAuthentication();
app.Use(SessionCookie.CsrfGuard);
app.UseAuthorization();
app.MapControllers();
// O1: liveness = the process answers; readiness = the database too (503 otherwise). Without a token,
// response reduced to the state ("Healthy", "Unhealthy").
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();
app.Run();

// Exposed to the integration tests (WebApplicationFactory<Program>).
public partial class Program;

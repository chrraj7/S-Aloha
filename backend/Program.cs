using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Tafarina.Api.Core.Audit;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Observability;
using Tafarina.Api.Core.Search;
using Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;

var builder = WebApplication.CreateBuilder(args);

// O2 (ADR-0017) : journal JSON, traces et métriques OpenTelemetry (export OTLP si configuré).
builder.AddObservability();

// Recherche hybride (ADR-0013) : index dérivé, tenu à jour en tâche de fond à
// chaque enregistrement d'un article, d'un problème ou d'un incident.
builder.Services.AddSingleton<IndexQueue>();
builder.Services.AddSingleton<SearchIndexInterceptor>();
builder.Services.AddHttpClient<IEmbeddingClient, OllamaEmbeddingClient>();
builder.Services.AddScoped<SearchIndexer>();
builder.Services.AddScoped<HybridSearch>();
builder.Services.AddScoped<Tafarina.Api.Core.Perimeters.PerimeterAccess>();
builder.Services.AddScoped<Tafarina.Api.Core.Notifications.Notifier>();
builder.Services.AddScoped<Tafarina.Api.Core.Notifications.DatedEvents>();
builder.Services.AddHostedService<Tafarina.Api.Core.Notifications.DatedEventsWorker>();
builder.Services.AddHostedService<IndexWorker>();

// Découverte automatique (CFG-40 à CFG-47) : collecteurs, coffre, rapprochement, file d'exécution.
builder.Services.AddSingleton<Tafarina.Api.Core.Administration.Heartbeats>();
// Fonctionnalités optionnelles (ADR-0023) : choix de l'Admin, contrôle de santé des conteneurs.
builder.Services.AddSingleton<Tafarina.Api.Core.Features.IFeatureGate, Tafarina.Api.Core.Features.FeatureGate>();
builder.Services.AddHttpClient<Tafarina.Api.Core.Features.ContainerProbe>();
// OPT-16 : appels vers le conteneur features, bornés à 2 s et à 1 Mio de réponse.
builder.Services.AddHttpClient<Tafarina.Api.Core.Features.FeaturesClient>(c =>
    c.MaxResponseContentBufferSize = Tafarina.Api.Core.Features.FeaturesClient.MaxResponseBytes);
builder.Services.AddScoped<Tafarina.Api.Core.Features.FeatureStatus>();
builder.Services.AddSingleton<Tafarina.Api.Core.Features.FeatureEventsInterceptor>();
builder.Services.AddHostedService<Tafarina.Api.Core.Features.FeatureEventsRetention>();
builder.Services.AddHostedService<Tafarina.Api.Core.Features.ProposalsRetention>();
builder.Services.AddScoped<Tafarina.Api.Core.Administration.Duplicates>();
builder.Services.AddSingleton<CredentialVault>();
// ORG-10, ORG-12 : l'heure de l'organisation ; l'instant présent est remplaçable dans les tests.
builder.Services.AddSingleton<Tafarina.Api.Core.Organisation.UtcClock>();
builder.Services.AddSingleton<Tafarina.Api.Core.Organisation.OrganisationClock>();
builder.Services.AddScoped<Tafarina.Api.Core.Platform.MailSender>();
builder.Services.AddScoped<Tafarina.Api.Core.Notifications.MailDispatch>();
builder.Services.AddScoped<Tafarina.Api.Core.Platform.ObjectStorage>();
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
// O1 : rattrapage des échéances SLA en tâche de fond, sans retarder le démarrage (INC-21).
builder.Services.AddHostedService<Tafarina.Api.Modules.IncidentManagement.SlaBackfill>();
// SCM-32 : relevé hebdomadaire de la capacité de reconstruction.
builder.Services.AddHostedService<Tafarina.Api.Modules.ServiceContinuityManagement.CapacitySnapshotWorker>();

// Npgsql 10 tente GSSAPI (absent de l'image) et écrit hors du journal JSON : désactivé
// sauf choix explicite dans la chaîne de connexion.
var connection = new Npgsql.NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Default"));
if (!(builder.Configuration.GetConnectionString("Default") ?? "").Contains("GSS Encryption Mode", StringComparison.OrdinalIgnoreCase))
    connection.GssEncryptionMode = Npgsql.GssEncryptionMode.Disable;
builder.Services.AddDbContext<AppDbContext>((sp, o) => o
    .UseNpgsql(connection.ConnectionString)
    .AddInterceptors(sp.GetRequiredService<SearchIndexInterceptor>(), sp.GetRequiredService<AuditInterceptor>(),
        sp.GetRequiredService<Tafarina.Api.Core.Features.FeatureEventsInterceptor>()));

builder.Services.AddSingleton<LdapService>();
builder.Services.AddSingleton<IUserDirectory>(sp => sp.GetRequiredService<LdapService>());
builder.Services.AddSingleton<IAuthenticator>(sp => sp.GetRequiredService<LdapService>());
builder.Services.AddSingleton<IDirectoryRoster>(sp => sp.GetRequiredService<LdapService>());
builder.Services.AddSingleton<IAccountDirectory>(sp => sp.GetRequiredService<LdapService>());
builder.Services.AddHostedService<Tafarina.Api.Core.Administration.LastLoginRetention>();
builder.Services.AddSingleton<TokenService>();

// MCP-03 : un jeton personnel (« Bearer sat_… ») passe par son schéma ; tout le reste, par le JWT de session.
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
            // S8 : jeton émis pour Tafarina seulement (Jwt:Audience, l'émetteur par défaut).
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? builder.Configuration["Jwt:Issuer"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
        // S5 (ADR-0018) : le navigateur présente le jeton par le cookie HttpOnly de session.
        o.Events = new JwtBearerEvents { OnMessageReceived = SessionCookie.ReadToken };
    })
    // OPT-10 : le conteneur des fonctionnalités optionnelles, sur le port interne seulement (OPT-11).
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, Tafarina.Api.Core.Features.ContainerTokenHandler>(
        Tafarina.Api.Core.Features.ContainerTokenHandler.SchemeName, null);
// Derrière nginx : HTTPS (X-Forwarded-Proto) et IP cliente (X-Forwarded-For) lus depuis les seuls proxies déclarés.
// Par défaut, seul le bouclage est cru ; en conteneur, ForwardedHeaders:KnownNetworks ou KnownProxies désigne le proxy.
builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
        | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    foreach (var proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
        if (System.Net.IPAddress.TryParse(proxy.Trim(), out var ip)) o.KnownProxies.Add(ip);
    foreach (var network in builder.Configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [])
        if (System.Net.IPNetwork.TryParse(network.Trim(), out var cidr)) o.KnownIPNetworks.Add(cidr);
});

// Limitation de débit sur la connexion et la recherche dans l'annuaire (réponse 429).
var loginLimit = Math.Max(1, builder.Configuration.GetValue("RateLimit:LoginPerMinute", 10));
var directoryLimit = Math.Max(1, builder.Configuration.GetValue("RateLimit:DirectoryPerMinute", 30));
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = loginLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("directory", ctx => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        ctx.User.Identity?.Name ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = directoryLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", p => p.RequireRole("Admin"))
    // PER-13 : les référentiels sans périmètre (gels, modèles standard, catalogue, fins de vie,
    // catégories) se gèrent en gestionnaire d'au moins un périmètre, pas par le rôle AD (D4).
    .AddPolicy("Manager", p => p.RequireAssertion(async ctx =>
    {
        if (ctx.Resource is not HttpContext http) return false;
        var scope = await http.RequestServices.GetRequiredService<Tafarina.Api.Core.Perimeters.PerimeterAccess>().GetAsync();
        return scope.Global || scope.ManagedIds.Count > 0;
    }))
    .AddPolicy("User", p => p.RequireRole("Admin", "Manager", "User"))
    .AddPolicy(Tafarina.Api.Core.Features.ContainerTokenHandler.Policy, p => p
        .AddAuthenticationSchemes(Tafarina.Api.Core.Features.ContainerTokenHandler.SchemeName)
        .RequireRole(Tafarina.Api.Core.Features.ContainerTokenHandler.Role));

// Les entités EF portent leurs navigations dans les deux sens (Problem ↔
// Analyses/Actions, Action ↔ RACI). Sans IgnoreCycles, renvoyer une entité
// juste ajoutée au contexte levait une JsonException APRÈS l'enregistrement :
// la première analyse d'un problème était créée en base mais répondait 500.
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    // A2 (ADR-0016) : aucune entité EF dans une réponse ni une requête.
    o.JsonSerializerOptions.Converters.Add(new EntityGuard());
});
// O1 : sondes de l'orchestrateur ; seule la disponibilité interroge la base.
builder.Services.AddHealthChecks().AddCheck<DatabaseReady>("database", tags: ["ready"]);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
    o.DocInclusionPredicate((_, api) => !(api.RelativePath ?? "").StartsWith("internal/", StringComparison.OrdinalIgnoreCase)));
// S3 : origines externes admises, aucune par défaut — le frontend passe par nginx (même
// origine) et Vite proxifie /api en développement. Sans cookie : le jeton porte l'appel.
// #239 : l'en-tête Origin n'a jamais de barre finale et WithOrigins compare tel quel : une
// valeur « https://portail/ » refuserait sans message l'origine que l'exploitant croit ouvrir.
var corsOrigins = (builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .Select(o => o.Trim().TrimEnd('/')).ToArray();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// S7 : pas de démarrage hors développement avec les secrets d'exemple.
SampleSecrets.Check(app.Configuration, app.Environment, app.Logger);

// Schéma par migrations EF ; une base créée par l'ancien EnsureCreated est reprise telle quelle.
// Puis structure du référentiel NIS 2 embarquée (ADR-0012), alignée à chaque démarrage.
// O1 : « --migrate » prépare la base et s'arrête (étape de déploiement : Job, conteneur d'init).
var migrateOnly = args.Contains("--migrate");
using (var scope = app.Services.CreateScope())
    DatabaseSchema.Prepare(scope.ServiceProvider.GetRequiredService<AppDbContext>(), app.Configuration, app.Logger, migrateOnly);
if (migrateOnly)
{
    app.Logger.LogInformation("Base préparée (--migrate) : arrêt sans servir l'API.");
    return;
}

if (app.Environment.IsDevelopment() || app.Configuration.GetValue("Swagger:Enabled", false))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.Use(Telemetry.TraceparentHeader);
// OPT-11 : routes internes sur le port interne seulement, et rien d'autre sur ce port.
app.Use(Tafarina.Api.Core.Features.InternalPort.Guard(app.Configuration));
app.UseForwardedHeaders();
app.UseCors();
app.UseAuthentication();
app.Use(SessionCookie.CsrfGuard);
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
// O1 : vie = le processus répond ; disponibilité = la base aussi (503 sinon). Sans jeton,
// réponse réduite à l'état (« Healthy », « Unhealthy »).
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();
app.Run();

// Exposé aux tests d'intégration (WebApplicationFactory<Program>).
public partial class Program;

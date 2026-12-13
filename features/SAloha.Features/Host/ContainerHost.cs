using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace SAloha.Features.Host;

/// <summary>
/// A feature run by this container. Its key is that of the API's catalogue
/// (<c>FeatureCatalog</c>): the health check declares it, and the API makes it available (OPT-01).
/// </summary>
public interface IContainerFeature
{
    string Key { get; }
}

/// <summary>A feature that returns its state to the health check (administration page: triage index, TRI-06).</summary>
public interface IStatusFeature
{
    object Status();
}

/// <summary>A feature that serves routes to the API (OPT-16: responses a screen waits for), behind the token.</summary>
public interface IEndpointFeature
{
    void MapEndpoints(IEndpointRouteBuilder app);
}

/// <summary>
/// Host of the <c>features</c> container: container token (OPT-10), health check (OPT-01), client of the
/// API's internal port and event feed (OPT-12). Each feature registers here as an
/// <see cref="IContainerFeature"/>: assisted ticket triage, the Assisted CMDB, assisted drafting.
/// </summary>
public static class ContainerHost
{
    public const int MinTokenLength = 32;

    /// <summary>Sample value of <c>docker-compose.demo.yml</c>, known to everyone: refused outside demonstration (S7).</summary>
    public const string SampleToken = "CHANGEZ-CE-JETON-DU-CONTENEUR-FEATURES-DE-32-CARACTERES-MINIMUM";

    public static void Configure(WebApplicationBuilder builder)
    {
        // Internal port of the API (Api:Url), with the container's token; then the event feed (OPT-12).
        builder.Services.AddHttpClient<ApiClient>(c => c.Timeout = TimeSpan.FromSeconds(30));
        // Embedding service of the compose file (Embeddings:Url): the meaning in triage's correlation (TRI-06).
        builder.Services.AddHttpClient<EmbeddingClient>();
        // Language model connector (OPT-21): a single client, one request at a time, location checked on each connection.
        builder.Services.AddHttpClient(LanguageModel.LanguageModelClient.HttpClientName, c => c.Timeout = System.Threading.Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(LanguageModel.LanguageModelClient.Handler);
        builder.Services.AddSingleton<LanguageModel.LanguageModelClient>();
        builder.Services.AddSingleton<EventLoop>();
        builder.Services.AddHostedService(sp => sp.GetRequiredService<EventLoop>());
        // A feature registers as an IContainerFeature (declared by /health) and, if it reads the feed,
        // as an IEventHandler: assisted ticket triage, the Assisted CMDB (step 5 of the F14 work).
        builder.Services.AddSingleton<TicketTriage.TicketTriage>();
        builder.Services.AddSingleton<IContainerFeature>(sp => sp.GetRequiredService<TicketTriage.TicketTriage>());
        builder.Services.AddSingleton<IEventHandler>(sp => sp.GetRequiredService<TicketTriage.TicketTriage>());
        builder.Services.AddSingleton<AssistedCmdb.AssistedCmdb>();
        builder.Services.AddSingleton<IContainerFeature>(sp => sp.GetRequiredService<AssistedCmdb.AssistedCmdb>());
        builder.Services.AddSingleton<IEventHandler>(sp => sp.GetRequiredService<AssistedCmdb.AssistedCmdb>());
        // Assisted drafting (F17, ADR-0030): drafts requested by a user, with priority over background analyses.
        builder.Services.AddSingleton<AssistedDrafting.AssistedDrafting>();
        builder.Services.AddSingleton<IContainerFeature>(sp => sp.GetRequiredService<AssistedDrafting.AssistedDrafting>());
        builder.Services.AddSingleton<IEventHandler>(sp => sp.GetRequiredService<AssistedDrafting.AssistedDrafting>());
    }

    public static void Map(WebApplication app)
    {
        CheckToken(app.Configuration, app.Environment, app.Logger);
        var expected = Encoding.UTF8.GetBytes(app.Configuration["Features:Token"] ?? "");
        // OPT-10: each call from the API carries the token; without it, nothing answers, not even health.
        app.Use(async (http, next) =>
        {
            if (!Authorized(http.Request.Headers.Authorization.ToString(), expected))
            {
                http.Response.StatusCode = StatusCodes.Status401Unauthorized;
                http.Response.Headers.WWWAuthenticate = "Bearer";
                return;
            }
            await next();
        });
        // OPT-26: trial of the language model with the settings the API hands over (saved, even disabled), without
        // an enabled feature; returns the trace of the call, which the API keeps (OPT-27).
        app.MapPost("/language-model/test", async (LanguageModel.LanguageModelSettingsData settings, LanguageModel.LanguageModelClient client,
            CancellationToken ct) =>
        {
            var result = await client.RunAsync(LanguageModel.LanguageModelEssay.Build(), new LanguageModel.Pseudonymizer(), ct, settings);
            return Results.Json(new { call = result.Call });
        });
        // OPT-01: version and declared features; the API waits 3 s at most for the answer.
        app.MapGet("/health", (IEnumerable<IContainerFeature> features) =>
        {
            var all = features.DistinctBy(f => f.Key).ToList();
            return Results.Json(new
            {
                version = Version, features = all.Select(f => f.Key).ToArray(),
                status = all.OfType<IStatusFeature>().ToDictionary(f => ((IContainerFeature)f).Key, f => f.Status()),
            });
        });
        // OPT-16: routes called by the API for a screen (suggestions while typing, TRI-02).
        foreach (var feature in app.Services.GetServices<IContainerFeature>().OfType<IEndpointFeature>().Distinct())
            feature.MapEndpoints(app);
    }

    /// <summary>Image version (ADM-21), without the commit the SDK appends after "+".</summary>
    public static string Version { get; } =
        (typeof(ContainerHost).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "").Split('+')[0];

    /// <summary>Compliant token presented: 32 characters at least on both sides, compared in constant time.</summary>
    public static bool Authorized(string header, byte[] expected)
    {
        if (expected.Length < MinTokenLength || !header.StartsWith("Bearer ", StringComparison.Ordinal)) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(header["Bearer ".Length..]), expected);
    }

    /// <summary>
    /// At start-up: token missing or too short, the container starts but opens nothing (401), and says so;
    /// sample token outside development, start-up refused, except in demonstration (<c>Security:AllowSampleSecrets</c>).
    /// The token is never logged, only the name of the setting.
    /// </summary>
    public static void CheckToken(IConfiguration config, IHostEnvironment env, ILogger logger)
    {
        var token = config["Features:Token"] ?? "";
        if (token.Length < MinTokenLength)
        {
            logger.LogError("Features:Token missing or shorter than {Min} characters: the container refuses every call (401).", MinTokenLength);
            return;
        }
        if (token != SampleToken || env.IsDevelopment()) return;
        if (config.GetValue<bool>("Security:AllowSampleSecrets"))
        {
            logger.LogWarning("Features:Token is the sample token, accepted (Security:AllowSampleSecrets, demo mode). Never in production.");
            return;
        }
        throw new InvalidOperationException(
            "Startup refused: Features:Token is the sample token. Provide a real secret, the same as the API's — docs/reference/security.md.");
    }
}

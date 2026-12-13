using System.Diagnostics;
using System.Diagnostics.Metrics;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace SAloha.Api.Core.Observability;

/// <summary>
/// O2 (ADR-0017): JSON log outside development, trace identifier on each line and in the <c>traceparent</c> header of
/// the responses, OpenTelemetry traces and metrics exported over OTLP only if <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> is
/// set. Never a secret or record content in the log or the traces.
/// </summary>
public static class Telemetry
{
    public const string Name = "SAloha";
    public static readonly ActivitySource Source = new(Name);
    public static readonly Meter Meter = new(Name);

    /// <summary>Connections to the directory, by result (ok, refused, unreachable).</summary>
    public static readonly Histogram<double> DirectoryLogin =
        Meter.CreateHistogram<double>("saloha.directory.login.duration", "s", "Duration of a sign-in through the directory");
    /// <summary>Runs of the discovery tasks, by scan type and result.</summary>
    public static readonly Counter<long> DiscoveryRuns =
        Meter.CreateCounter<long>("saloha.discovery.runs", description: "Discovery jobs run");
    public static readonly Counter<long> DiscoveredAssets =
        Meter.CreateCounter<long>("saloha.discovery.assets", description: "Devices seen by discovery");
    public static readonly Counter<long> Notifications =
        Meter.CreateCounter<long>("saloha.notifications", description: "Notifications recorded");

    /// <summary><c>Logging:Format</c>: <c>json</c> or <c>text</c>; without a setting, JSON outside development.</summary>
    public static bool JsonLogs(IConfiguration config, IHostEnvironment env) => config["Logging:Format"]?.ToLowerInvariant() switch
    {
        "json" => true,
        "text" => false,
        _ => !env.IsDevelopment(),
    };

    public static void AddObservability(this WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();
        if (JsonLogs(builder.Configuration, builder.Environment))
            builder.Logging.AddJsonConsole(o =>
            {
                o.IncludeScopes = true;
                o.UseUtcTimestamp = true;
                o.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
            });
        else
            builder.Logging.AddSimpleConsole(o => { o.SingleLine = true; o.TimestampFormat = "HH:mm:ss "; });
        // Each line carries the request's trace (TraceId, SpanId scope).
        builder.Logging.Configure(o => o.ActivityTrackingOptions = ActivityTrackingOptions.TraceId | ActivityTrackingOptions.SpanId);

        var export = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);
        var otel = builder.Services.AddOpenTelemetry().ConfigureResource(r => r.AddService(
            builder.Configuration["OTEL_SERVICE_NAME"] ?? "s-aloha-api",
            serviceVersion: typeof(Telemetry).Assembly.GetName().Version?.ToString()));
        // Traces are always followed (trace identifier of the log and of traceparent);
        // they only leave the process towards a configured collector.
        otel.WithTracing(t =>
        {
            t.AddSource(Name)
             .AddAspNetCoreInstrumentation(o => o.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/swagger"))
             .AddHttpClientInstrumentation()
             .AddNpgsql();
            if (export) t.AddOtlpExporter();
        });
        if (export)
            otel.WithMetrics(m => m.AddMeter(Name).AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddOtlpExporter());
    }

    /// <summary>The request's trace identifier is returned to the client (<c>traceparent</c>): a reported incident can be found in the log.</summary>
    public static Task TraceparentHeader(HttpContext ctx, Func<Task> next)
    {
        ctx.Response.OnStarting(() =>
        {
            if (Activity.Current is { } activity) ctx.Response.Headers["traceparent"] = activity.Id;
            return Task.CompletedTask;
        });
        return next();
    }
}

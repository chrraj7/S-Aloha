using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Core.Features;

/// <summary>
/// OPT-16: calls from the API to the <c>features</c> container, reserved to the responses a screen waits for
/// (suggestions while typing, TRI-02). Timeout of 2 seconds at most; a failure, a timeout or a missing container
/// give an empty response (<c>null</c>), logged, never an error on screen. The rest of the container's work goes
/// through the event stream (OPT-12), never through these calls.
/// </summary>
public class FeaturesClient(HttpClient client, IConfiguration config, IFeatureGate gate, ILogger<FeaturesClient> logger)
{
    // Each call bounds its timeout: 2 s for a screen (OPT-16), the model's for the test (OPT-26). The HTTP client,
    // specific to each instance, no longer bounds anything itself (100 s by default).
    private readonly HttpClient http = Unbounded(client);

    private static HttpClient Unbounded(HttpClient c)
    {
        c.Timeout = System.Threading.Timeout.InfiniteTimeSpan;
        return c;
    }

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);

    /// <summary>Maximum size of a response from the container (set on the HTTP client).</summary>
    public const int MaxResponseBytes = 1 << 20;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// <c>POST {Features:Url}{path}</c> for the feature <paramref name="feature"/>, with the container's token. Feature
    /// switched off or of another container: no call (OPT-04). The body and the token are never logged, only the path
    /// and the cause.
    /// </summary>
    public async Task<T?> PostAsync<T>(string feature, string path, object body, CancellationToken ct = default) where T : class
    {
        if (FeatureCatalog.ByKey(feature)?.Container != FeatureCatalog.FeaturesContainer)
            throw new ArgumentException($"Feature unknown to the features container: {feature}", nameof(feature));
        if (!await gate.IsEnabledAsync(feature, ct)) return null;
        var (result, failure, elapsed) = await SendAsync<T>(path, body, Timeout, ct);
        if (result is null && failure is not null)
            logger.LogWarning("Features container: call {Path} ({Feature}) without response, {Failure}, after {Elapsed} ms; empty response returned.",
                path, feature, failure, elapsed);
        return result;
    }

    /// <summary>
    /// OPT-26: the language model test, which a screen also waits for, but without an enabled feature (the Admin tests
    /// before enabling) and with the model's timeout. Returns the response, or the cause of the failure, without a secret.
    /// </summary>
    public async Task<(T? Result, string? Failure)> EssayAsync<T>(string path, object body, TimeSpan timeout, CancellationToken ct) where T : class
    {
        var (result, failure, elapsed) = await SendAsync<T>(path, body, timeout, ct);
        if (failure is not null) logger.LogWarning("Features container: trial {Path} without response, {Failure}, after {Elapsed} ms.", path, failure, elapsed);
        return (result, failure);
    }

    private async Task<(T? Result, string? Failure, int ElapsedMs)> SendAsync<T>(string path, object body, TimeSpan limit, CancellationToken ct) where T : class
    {
        var url = config["Features:Url"]?.Trim().TrimEnd('/');
        if (string.IsNullOrEmpty(url) || !Uri.TryCreate(url + path, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            return (null, "address missing or invalid (Features:Url)", 0);

        using var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = JsonContent.Create(body, options: Json) };
        var token = config["Features:Token"];
        if (!string.IsNullOrEmpty(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(limit);
        var started = DateTime.UtcNow;
        int Elapsed() => (int)(DateTime.UtcNow - started).TotalMilliseconds;
        string? failure;
        try
        {
            using var response = await http.SendAsync(request, timeout.Token);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<T>(Json, timeout.Token);
                if (result is not null) return (result, null, Elapsed());
                failure = "empty response";
            }
            else failure = $"response {(int)response.StatusCode}";
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // The screen gave up (new keystroke, page left): nothing to report.
            return (null, null, Elapsed());
        }
        catch (OperationCanceledException)
        {
            failure = $"time limit of {limit.TotalSeconds:0} s exceeded";
        }
        catch (HttpRequestException ex)
        {
            failure = $"unreachable ({ex.HttpRequestError})";
        }
        catch (JsonException)
        {
            failure = "unreadable response";
        }
        return (null, failure, Elapsed());
    }
}

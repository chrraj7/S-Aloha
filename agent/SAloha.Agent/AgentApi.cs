using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace SAloha.Agent;

/// <summary>Outcome of a call to the API: accepted, refused (identity or token), too early, rejected, or network failure.</summary>
public abstract record ApiResult
{
    public sealed record Accepted(int? IntervalHours, AgentIdentity? Identity = null) : ApiResult;
    /// <summary>401: enrolment token refused, or agent identity revoked.</summary>
    public sealed record Refused : ApiResult;
    /// <summary>429: retry after the given delay.</summary>
    public sealed record TooMany(TimeSpan? RetryAfter) : ApiResult;
    /// <summary>400, 413: the report will not go through as it is; no point insisting before the interval.</summary>
    public sealed record Rejected(int Status, string? Message) : ApiResult;
    /// <summary>Network, certificate, 5xx: new attempt with an increasing delay.</summary>
    public sealed record Failed(string Reason) : ApiResult;
}

/// <summary>
/// Calls from the agent to S-Aloha (CFG-59, CFG-60): <c>POST api/agent/enroll</c> with the token,
/// then <c>POST api/agent/report</c> with the header <c>Authorization: Agent &lt;id&gt;.&lt;secret&gt;</c>.
/// The agent calls, it never listens.
/// </summary>
public sealed class AgentApi(HttpClient http)
{
    /// <summary>
    /// HTTPS client (CFG-63): certificate validated by the system store, or by the organisation's
    /// authority supplied at installation; the server name must always match.
    /// </summary>
    public static HttpClient CreateClient(AgentConfig config)
    {
        var handler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10), AllowAutoRedirect = false };
        if (config.CaFile is { } caFile)
        {
            var authorities = new X509Certificate2Collection();
            authorities.ImportFromPemFile(caFile);
            if (authorities.Count == 0) throw new AgentConfigException($"No certificate in {caFile}.");
            handler.SslOptions = new SslClientAuthenticationOptions
            {
                RemoteCertificateValidationCallback = (_, certificate, _, errors) => TrustedBy(authorities, certificate as X509Certificate2, errors),
            };
        }
        return new HttpClient(handler) { BaseAddress = config.Server, Timeout = TimeSpan.FromSeconds(60) };
    }

    /// <summary>Valid for the system, otherwise for the supplied authority alone; never a name that does not match.</summary>
    internal static bool TrustedBy(X509Certificate2Collection authorities, X509Certificate2? certificate, SslPolicyErrors errors)
    {
        if (errors == SslPolicyErrors.None) return true;
        if (certificate is null || errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch)
            || errors.HasFlag(SslPolicyErrors.RemoteCertificateNotAvailable)) return false;
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.AddRange(authorities);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        return chain.Build(certificate);
    }

    public async Task<ApiResult> EnrollAsync(EnrollRequest request, CancellationToken ct)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("api/agent/enroll", request, JsonSerializerOptions.Web, ct);
            if (response.StatusCode == HttpStatusCode.Created || response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<EnrollResponse>(JsonSerializerOptions.Web, ct);
                return body is { AgentId: > 0, Secret.Length: > 0 }
                    ? new ApiResult.Accepted(body.IntervalHours, new AgentIdentity(body.AgentId, body.Secret))
                    : new ApiResult.Failed("Incomplete enrolment response.");
            }
            return await Classify(response, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException { CancellationToken.IsCancellationRequested: false } or JsonException)
        {
            return new ApiResult.Failed(Describe(ex));
        }
    }

    public async Task<ApiResult> ReportAsync(AgentIdentity identity, Report report, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/agent/report")
            {
                Content = JsonContent.Create(report, options: JsonSerializerOptions.Web),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Agent", identity.Header);
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<ReportResponse>(JsonSerializerOptions.Web, ct);
                return new ApiResult.Accepted(body?.IntervalHours);
            }
            return await Classify(response, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException { CancellationToken.IsCancellationRequested: false } or JsonException)
        {
            return new ApiResult.Failed(Describe(ex));
        }
    }

    private static async Task<ApiResult> Classify(HttpResponseMessage response, CancellationToken ct)
    {
        var status = (int)response.StatusCode;
        if (status == 401) return new ApiResult.Refused();
        if (status == 429)
        {
            var after = response.Headers.RetryAfter is { Delta: { } delta } ? delta
                : response.Headers.RetryAfter?.Date is { } date ? date - DateTimeOffset.UtcNow : (TimeSpan?)null;
            return new ApiResult.TooMany(after);
        }
        if (status is 400 or 413) return new ApiResult.Rejected(status, await MessageOf(response, ct));
        return new ApiResult.Failed($"HTTP {status}");
    }

    private static async Task<string?> MessageOf(HttpResponseMessage response, CancellationToken ct)
    {
        try { return (await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonSerializerOptions.Web, ct))?.Message; }
        catch (Exception ex) when (ex is JsonException or NotSupportedException) { return null; }
    }

    /// <summary>Reason for a failure, without request content (neither token nor secret).</summary>
    private static string Describe(Exception ex) => ex switch
    {
        HttpRequestException { InnerException: AuthenticationException } => "server certificate refused",
        HttpRequestException h => h.HttpRequestError.ToString(),
        TaskCanceledException => "timeout",
        _ => "unreadable response",
    };

    private sealed record EnrollResponse(int AgentId, string Secret, int? IntervalHours);
    private sealed record ReportResponse(int? IntervalHours);
    private sealed record ErrorResponse(string? Message);
}

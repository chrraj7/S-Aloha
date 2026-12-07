using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace SAloha.Agent;

/// <summary>Issue d'un appel à l'API : accepté, refusé (identité ou jeton), trop tôt, rejeté, ou échec réseau.</summary>
public abstract record ApiResult
{
    public sealed record Accepted(int? IntervalHours, AgentIdentity? Identity = null) : ApiResult;
    /// <summary>401 : jeton d'enrôlement refusé, ou identité d'agent révoquée.</summary>
    public sealed record Refused : ApiResult;
    /// <summary>429 : réessayer après le délai indiqué.</summary>
    public sealed record TooMany(TimeSpan? RetryAfter) : ApiResult;
    /// <summary>400, 413 : le rapport ne passera pas tel quel ; inutile d'insister avant l'intervalle.</summary>
    public sealed record Rejected(int Status, string? Message) : ApiResult;
    /// <summary>Réseau, certificat, 5xx : nouvelle tentative à délai croissant.</summary>
    public sealed record Failed(string Reason) : ApiResult;
}

/// <summary>
/// Appels de l'agent à S-Aloha (CFG-59, CFG-60) : <c>POST api/agent/enroll</c> avec le jeton,
/// puis <c>POST api/agent/report</c> avec l'en-tête <c>Authorization: Agent &lt;id&gt;.&lt;secret&gt;</c>.
/// L'agent appelle, il n'écoute jamais.
/// </summary>
public sealed class AgentApi(HttpClient http)
{
    /// <summary>
    /// Client HTTPS (CFG-63) : certificat validé par le magasin du système, ou par l'autorité de
    /// l'organisation fournie à l'installation ; le nom du serveur doit toujours correspondre.
    /// </summary>
    public static HttpClient CreateClient(AgentConfig config)
    {
        var handler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10), AllowAutoRedirect = false };
        if (config.CaFile is { } caFile)
        {
            var authorities = new X509Certificate2Collection();
            authorities.ImportFromPemFile(caFile);
            if (authorities.Count == 0) throw new AgentConfigException($"Aucun certificat dans {caFile}.");
            handler.SslOptions = new SslClientAuthenticationOptions
            {
                RemoteCertificateValidationCallback = (_, certificate, _, errors) => TrustedBy(authorities, certificate as X509Certificate2, errors),
            };
        }
        return new HttpClient(handler) { BaseAddress = config.Server, Timeout = TimeSpan.FromSeconds(60) };
    }

    /// <summary>Valide par le système, sinon par la seule autorité fournie ; jamais un nom qui ne correspond pas.</summary>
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
                    : new ApiResult.Failed("Réponse d'enrôlement incomplète.");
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

    /// <summary>Motif d'un échec, sans contenu de requête (ni jeton, ni secret).</summary>
    private static string Describe(Exception ex) => ex switch
    {
        HttpRequestException { InnerException: AuthenticationException } => "certificat du serveur refusé",
        HttpRequestException h => h.HttpRequestError.ToString(),
        TaskCanceledException => "délai dépassé",
        _ => "réponse illisible",
    };

    private sealed record EnrollResponse(int AgentId, string Secret, int? IntervalHours);
    private sealed record ReportResponse(int? IntervalHours);
    private sealed record ErrorResponse(string? Message);
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SAloha.Mcp;

/// <summary>Response of a public route of the API: its status and, on success, its JSON body.</summary>
public sealed record ApiAnswer(HttpStatusCode Status, JsonNode? Body)
{
    public bool Ok => (int)Status is >= 200 and < 300;
}

/// <summary>
/// MCP-02: client of the API's <b>public read</b> routes (<c>Api:Url</c>, its public port), always with the
/// personal token of the request's user, never with a token of its own: the container has none. Only the
/// GET method exists here. The token is never logged.
/// </summary>
public class PublicApi
{
    /// <summary>API response read in full at most: beyond that, the call fails rather than filling the memory.</summary>
    private const long MaxResponseBytes = 16 * 1024 * 1024;
    private readonly HttpClient http;
    private readonly IHttpContextAccessor context;
    private readonly ILogger<PublicApi> logger;

    public PublicApi(HttpClient http, IConfiguration config, IHttpContextAccessor context, ILogger<PublicApi> logger)
    {
        (this.http, this.context, this.logger) = (http, context, logger);
        if (UrlOf(config) is { } url) http.BaseAddress = url;
        http.MaxResponseContentBufferSize = MaxResponseBytes;
    }

    /// <summary><c>Api:Url</c>, absolute HTTP(S) address of the API; null if missing or invalid.</summary>
    public static Uri? UrlOf(IConfiguration config)
    {
        var url = config["Api:Url"]?.Trim().TrimEnd('/');
        return !string.IsNullOrEmpty(url) && Uri.TryCreate(url + "/", UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" ? uri : null;
    }

    /// <summary>
    /// MCP-01, MCP-03, MCP-04: the presented token, as the API recognises it (<c>GET /api/me/tokens/current</c>). Status
    /// to return to the client: 404 when the MCP server is switched off, 401 for a missing or refused token, 503 when the API or
    /// the directory does not answer.
    /// </summary>
    public async Task<(int Status, McpCaller? Caller)> CurrentAsync(string? authorization, CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "api/me/tokens/current");
            if (authorization is not null) req.Headers.TryAddWithoutValidation("Authorization", authorization);
            using var res = await http.SendAsync(req, ct);
            if (res.StatusCode == HttpStatusCode.OK
                && await res.Content.ReadFromJsonAsync<JsonObject>(ct) is { } body
                && body["id"] is JsonValue id && id.TryGetValue<int>(out var tokenId)
                && body["username"] is JsonValue user && user.TryGetValue<string>(out var username))
                return (StatusCodes.Status200OK, new McpCaller(tokenId, username));
            return (res.StatusCode switch
            {
                HttpStatusCode.NotFound => StatusCodes.Status404NotFound,
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => StatusCodes.Status401Unauthorized,
                _ => StatusCodes.Status503ServiceUnavailable,
            }, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || ex is TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning("API unreachable to recognise a token: {Error}", ex.Message.Split('\n')[0]);
            return (StatusCodes.Status503ServiceUnavailable, null);
        }
    }

    /// <summary>MCP-02: a public read route, with the token of the current request's user.</summary>
    public async Task<ApiAnswer> GetAsync(string path, CancellationToken ct)
    {
        var authorization = context.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(authorization)) throw new InvalidOperationException("No user token to relay.");
        using var req = new HttpRequestMessage(HttpMethod.Get, path);
        req.Headers.TryAddWithoutValidation("Authorization", authorization);
        using var res = await http.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode) return new ApiAnswer(res.StatusCode, null);
        var text = await res.Content.ReadAsStringAsync(ct);
        return new ApiAnswer(res.StatusCode, text.Length == 0 ? null : JsonNode.Parse(text));
    }
}

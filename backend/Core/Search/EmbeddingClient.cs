using System.Net.Http.Json;

namespace SAloha.Api.Core.Search;

/// <summary>Computation of the vectors (embeddings) of a list of texts.</summary>
public interface IEmbeddingClient
{
    /// <summary>False if no service is configured: the search stays lexical.</summary>
    bool Enabled { get; }
    string Model { get; }
    /// <summary>Normalised vectors, or null if the service does not answer (never an exception).</summary>
    Task<float[][]?> EmbedAsync(IReadOnlyList<string> texts, TimeSpan timeout, CancellationToken ct = default);
}

/// <summary>
/// Embeddings service separate from the API (ADR-0013): Ollama with bge-m3, called over HTTP (POST /api/embed). The
/// model and its memory (~1.2 GB) live outside the API process. Configuration: <c>Embeddings:Url</c> (empty: disabled)
/// and <c>Embeddings:Model</c> (bge-m3 by default).
/// </summary>
public class OllamaEmbeddingClient(HttpClient http, IConfiguration config, ILogger<OllamaEmbeddingClient> logger) : IEmbeddingClient
{
    private string? Url => config["Embeddings:Url"]?.TrimEnd('/');
    public bool Enabled => !string.IsNullOrWhiteSpace(Url);
    public string Model => config["Embeddings:Model"] is { Length: > 0 } m ? m : "bge-m3";

    private record EmbedResponse(float[][] Embeddings);

    public async Task<float[][]?> EmbedAsync(IReadOnlyList<string> texts, TimeSpan timeout, CancellationToken ct = default)
    {
        if (!Enabled || texts.Count == 0) return null;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);
        try
        {
            var res = await http.PostAsJsonAsync($"{Url}/api/embed", new { model = Model, input = texts }, cts.Token);
            res.EnsureSuccessStatusCode();
            var body = await res.Content.ReadFromJsonAsync<EmbedResponse>(cts.Token);
            if (body?.Embeddings is not { } vectors || vectors.Length != texts.Count) return null;
            return vectors.Select(Vectors.Normalize).ToArray();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            // Silent failure (RAG-02): the lexical search is enough to answer.
            logger.LogWarning("Embeddings service unavailable ({Url}): {Message}", Url, ex.Message);
            return null;
        }
    }
}

public static class Vectors
{
    public static float[] Normalize(float[] v)
    {
        var norm = MathF.Sqrt(v.Sum(x => x * x));
        return norm == 0 ? v : v.Select(x => x / norm).ToArray();
    }

    /// <summary>Cosine of two normalised vectors: their dot product.</summary>
    public static float Dot(float[] a, float[] b)
    {
        if (a.Length != b.Length) return 0;
        var s = 0f;
        for (var i = 0; i < a.Length; i++) s += a[i] * b[i];
        return s;
    }
}

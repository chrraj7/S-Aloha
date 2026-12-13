using System.Text.RegularExpressions;
using SAloha.Api.Core.Search;

namespace SAloha.Api.Tests;

/// <summary>
/// Deterministic embeddings for the tests: each group of synonyms takes
/// one dimension, the other words are hashed. "courriel" and "messagerie"
/// are therefore close, without sharing a root — which only vector search
/// can bring together. <see cref="Available"/> simulates a failure.
/// </summary>
public partial class FakeEmbeddingClient : IEmbeddingClient
{
    public static volatile bool Available = true;
    public bool Enabled => true;
    public string Model => "fake-test";

    private static readonly string[][] Synonyms =
    [
        ["messagerie", "courriel", "courriels", "mail", "mails", "exchange"],
        ["lent", "lente", "lenteur", "lenteurs", "ralentissement", "latence"],
        ["vpn", "télétravail", "distant", "nomade"],
        ["imprimante", "impression", "imprimer"],
    ];
    // Same dimension as bge-m3: the tests go through the vector(1024) column and its HNSW index (ADR-0022).
    private const int Dims = SearchPassage.Dimensions;

    public Task<float[][]?> EmbedAsync(IReadOnlyList<string> texts, TimeSpan timeout, CancellationToken ct = default) =>
        Task.FromResult(Available ? texts.Select(Embed).ToArray() : null);

    private static float[] Embed(string text)
    {
        var v = new float[Dims];
        foreach (Match m in Words().Matches(text.ToLowerInvariant()))
        {
            var group = Array.FindIndex(Synonyms, g => g.Contains(m.Value));
            if (group >= 0) v[group] += 3;
            else if (m.Value.Length > 3) v[Synonyms.Length + (int)(Hash(m.Value) % (Dims - Synonyms.Length))] += 1;
        }
        return Vectors.Normalize(v);
    }

    /// <summary>
    /// FNV-1a 32 bits. Not <c>string.GetHashCode()</c>: it changes with each process, and two
    /// unrelated words fell on the same dimension in some runs only — a
    /// record from another test then became a neighbour of the searched word.
    /// </summary>
    private static uint Hash(string word)
    {
        var h = 2166136261;
        foreach (var c in word) h = (h ^ c) * 16777619;
        return h;
    }

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Words();
}

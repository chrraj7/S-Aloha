using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>Shared data of the change tests.</summary>
public static class ChangeTestData
{
    // One database per collection (ApiFixture): the model is kept for each one.
    private static readonly Dictionary<ApiFixture, int> StandardModels = [];
    private static readonly SemaphoreSlim Gate = new(1, 1);

    /// <summary>CHG-26: an active standard model, created once per test database.</summary>
    public static async Task<int> StandardModelIdAsync(ApiFixture api)
    {
        await Gate.WaitAsync();
        try
        {
            if (StandardModels.TryGetValue(api, out var id)) return id;
            var res = await api.Client().PostAsJsonAsync("/api/standard-changes", new
            {
                name = "Modèle standard de test", description = "Tests", implementationPlan = "Appliquer", backoutPlan = "Restaurer", risk = "Low"
            });
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode) throw new InvalidOperationException($"Modèle standard : {(int)res.StatusCode} {body}");
            return StandardModels[api] = JsonDocument.Parse(body).RootElement.GetProperty("id").GetInt32();
        }
        finally { Gate.Release(); }
    }

    /// <summary>CHG-16: links to the change a CI created for the occasion, a condition to assess it.</summary>
    public static async Task LinkCiAsync(HttpClient client, int changeId)
    {
        var ci = await client.PostAsJsonAsync("/api/configuration-items", new
        {
            title = $"CI test {Guid.NewGuid():N}"[..20], ciType = "Server", environment = "Production", location = "Test",
            status = "In service", ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner"
        });
        var body = await ci.Content.ReadAsStringAsync();
        if (!ci.IsSuccessStatusCode) throw new InvalidOperationException($"CI : {(int)ci.StatusCode} {body}");
        var reference = JsonDocument.Parse(body).RootElement.GetProperty("reference").GetString();
        var link = await client.PostAsJsonAsync("/api/links", new { fromType = "change", fromId = changeId, toReference = reference });
        if (!link.IsSuccessStatusCode) throw new InvalidOperationException($"Lien : {(int)link.StatusCode} {await link.Content.ReadAsStringAsync()}");
    }
}

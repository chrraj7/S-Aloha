using System.Text.Json;
using System.Text.Json.Nodes;

namespace SAloha.Api.Tests;

/// <summary>
/// OpenAPI description served by Swashbuckle, and contract of the responses (A2, ADR-0016): no
/// schema is an EF entity, and the fields of the response views are frozen in a versioned
/// snapshot. An added or removed field makes the test fail; to accept it: run again with
/// <c>UPDATE_OPENAPI_SNAPSHOT=1</c> and review the difference in the PR.
/// </summary>
[Collection("api")]
public class OpenApiTests(ApiFixture api)
{
    private static readonly string Snapshot = Path.Combine(SourceDir(), "openapi-reponses.json");

    private static string SourceDir([System.Runtime.CompilerServices.CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;

    private async Task<JsonElement> Document()
    {
        var res = await api.Client().GetAsync("/swagger/v1/swagger.json");
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body[..Math.Min(body.Length, 300)]}");
        return JsonDocument.Parse(body).RootElement;
    }

    [Fact]
    public async Task The_OpenAPI_description_is_served_and_lists_the_routes()
    {
        var doc = await Document();
        Assert.StartsWith("3.", doc.GetProperty("openapi").GetString());
        var paths = doc.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        Assert.Contains("/api/problems", paths);
        Assert.Contains("/api/changes/{id}/approvals", paths);
    }

    [Fact]
    public async Task A2_the_responses_are_DTOs_and_their_contract_is_frozen()
    {
        var schemas = (await Document()).GetProperty("components").GetProperty("schemas").EnumerateObject().ToList();
        var entities = typeof(SAloha.Api.Core.Data.AppDbContext).GetProperties()
            .Where(p => p.PropertyType.IsGenericType).Select(p => p.PropertyType.GetGenericArguments()[0].Name).ToHashSet();
        Assert.DoesNotContain(schemas, s => entities.Contains(s.Name));

        // Response views: name → fields (name and type), sorted for a readable difference.
        var contract = new JsonObject();
        foreach (var s in schemas.Where(s => s.Name.EndsWith("View") || s.Name.EndsWith("Summary")).OrderBy(s => s.Name, StringComparer.Ordinal))
        {
            var fields = new JsonObject();
            if (s.Value.TryGetProperty("properties", out var props))
                foreach (var p in props.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal))
                    fields[p.Name] = Describe(p.Value);
            contract[s.Name] = fields;
        }
        var actual = contract.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n";
        if (Environment.GetEnvironmentVariable("UPDATE_OPENAPI_SNAPSHOT") == "1") File.WriteAllText(Snapshot, actual);
        Assert.True(File.Exists(Snapshot), $"Instantané absent : {Snapshot} (UPDATE_OPENAPI_SNAPSHOT=1 pour le créer).");
        Assert.Equal(File.ReadAllText(Snapshot).ReplaceLineEndings("\n"), actual);
    }

    private static string Describe(JsonElement p)
    {
        if (p.TryGetProperty("$ref", out var r)) return r.GetString()!.Split('/')[^1];
        var type = p.TryGetProperty("type", out var t) ? (t.ValueKind == JsonValueKind.Array ? string.Join("|", t.EnumerateArray().Select(x => x.GetString())) : t.GetString()) : "objet";
        if (p.TryGetProperty("format", out var f)) type += ":" + f.GetString();
        if (p.TryGetProperty("items", out var i)) type += "[" + Describe(i) + "]";
        return type!;
    }
}

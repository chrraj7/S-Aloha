using System.Net;
using System.Net.Http.Json;

namespace SAloha.Api.Tests;

/// <summary>PRB-YYYY-NNNN references — findings B2 and B3 of the review of 2026-10-06.</summary>
[Collection("api-pratiques")]
public class ProblemReferenceTests(ApiFixture api)
{
    private record Created(int Id, string Reference);

    private static object NewProblem(string title) => new
    {
        title, description = "d", impact = "Medium", urgency = "Medium",
        category = "Test", affectedService = "Test"
    };

    private static async Task<Created> CreateAsync(HttpClient client, string title)
    {
        var res = await client.PostAsJsonAsync("/api/problems", NewProblem(title));
        Assert.True(res.StatusCode == HttpStatusCode.Created, $"HTTP {(int)res.StatusCode} : {await res.Content.ReadAsStringAsync()}");
        return (await res.Content.ReadFromJsonAsync<Created>())!;
    }

    [Fact]
    public async Task Reporting_stays_possible_after_a_deletion()
    {
        var client = api.Client();
        var a = await CreateAsync(client, "B2 premier");
        var b = await CreateAsync(client, "B2 deuxième");
        await CreateAsync(client, "B2 troisième");

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/problems/{b.Id}")).StatusCode);

        // Before the fix: the recomputed reference already existed → 500, and
        // all the following reports failed the same way.
        var next = await CreateAsync(client, "B2 après suppression");
        var again = await CreateAsync(client, "B2 encore après");
        Assert.NotEqual(next.Reference, again.Reference);
        Assert.NotEqual(a.Reference, next.Reference);
    }

    [Fact]
    public async Task Simultaneous_reports_all_succeed()
    {
        var client = api.Client();
        var results = await Task.WhenAll(Enumerable.Range(1, 8)
            .Select(i => client.PostAsJsonAsync("/api/problems", NewProblem($"B3 simultané {i}"))));

        // Before the fix: only one out of five succeeded, the others with 500.
        Assert.All(results, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var refs = await Task.WhenAll(results.Select(async r => (await r.Content.ReadFromJsonAsync<Created>())!.Reference));
        Assert.Equal(refs.Length, refs.Distinct().Count());
    }
}

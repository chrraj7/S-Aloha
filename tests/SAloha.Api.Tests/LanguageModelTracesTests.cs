using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Features;

namespace SAloha.Api.Tests;

/// <summary>Traces of the calls to the language model, handed over by the container (OPT-27).</summary>
[Collection("api-fonctionnalites")]
public class LanguageModelTracesTests(ApiFixture api) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        // Starting the API applies the migrations: run alone, this test arrives before them.
        await api.Client().GetAsync("/health/live");
        await ResetAsync();
    }

    public Task DisposeAsync() => ResetAsync();

    private async Task ResetAsync()
    {
        await using var db = api.Database();
        await db.LanguageModelCalls.ExecuteDeleteAsync();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
        .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
        .UseSetting("Jwt:Key", ApiFixture.JwtKey).UseSetting("Jwt:Issuer", "S-Aloha")
        .UseSetting("Discovery:IntervalMinutes", "0").UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
        .UseSetting("Features:Token", FakeFeaturesContainer.Token).UseSetting("Features:InternalPort", "8081"));

    private static async Task<int> Send(WebApplicationFactory<Program> host, object call, string? bearer = FakeFeaturesContainer.Token)
    {
        var context = await host.Server.SendAsync(c =>
        {
            c.Request.Method = "POST";
            c.Request.Path = "/internal/language-model/calls";
            c.Connection.LocalPort = 8081;
            if (bearer is not null) c.Request.Headers.Authorization = $"Bearer {bearer}";
            c.Request.ContentType = "application/json";
            c.Request.Body = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(call));
        });
        return context.Response.StatusCode;
    }

    internal static object Call(string feature = FeatureCatalog.AssistedCmdb, string outcome = LanguageModelCall.Valid, int duration = 1200,
        int rejected = 0, string? hash = null) => new
        {
            feature, task = "proprietaire", model = "qwen2.5:7b", location = "On-premises", promptVersion = "1", inputHash = hash ?? new string('0', 64),
            durationMs = duration, outcome, attempts = rejected + 1, rejected, error = (string?)null,
        };

    [Fact]
    public async Task OPT_27_the_container_hands_over_the_trace_of_each_call_without_the_prompt_or_the_answer()
    {
        // Assisted CMDB switched off: no trace received (OPT-04); without the token, nothing (OPT-10).
        using (var off = Factory())
        {
            Assert.Equal(403, await Send(off, Call()));
            Assert.Equal(401, await Send(off, Call(), bearer: null));
        }
        await using (var db = api.Database())
        {
            db.OptionalFeatures.Add(new OptionalFeature { Key = FeatureCatalog.AssistedCmdb, Enabled = true, UpdatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        // The guard keeps the state of the features in memory: a fresh host reads it again.
        using var factory = Factory();
        Assert.Equal(201, await Send(factory, Call(duration: 1000)));
        Assert.Equal(201, await Send(factory, Call(outcome: LanguageModelCall.NonConforming, rejected: 2)));
        // Out of bounds: unknown outcome, feature or hash.
        Assert.Equal(400, await Send(factory, Call(outcome: "réussi")));
        Assert.Equal(400, await Send(factory, Call(feature: FeatureCatalog.McpServer)));
        Assert.Equal(400, await Send(factory, Call(hash: "pas-une-empreinte")));

        await using (var db = api.Database())
        {
            var calls = await db.LanguageModelCalls.AsNoTracking().OrderBy(c => c.Id).ToListAsync();
            Assert.Equal([(LanguageModelCall.Valid, 0, 1000), (LanguageModelCall.NonConforming, 2, 1200)],
                calls.Select(c => (c.Outcome, c.Rejected, c.DurationMs)));
            Assert.All(calls, c => Assert.Equal((FeatureCatalog.AssistedCmdb, "proprietaire", new string('0', 64)), (c.Feature, c.Task, c.InputHash)));
        }
        // Neither the prompt nor the answer: the table has no column for them.
        Assert.DoesNotContain(typeof(LanguageModelCall).GetProperties(), p => p.Name is "Prompt" or "Input" or "Response" or "Output" or "Content");
    }
}

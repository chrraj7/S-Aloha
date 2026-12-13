using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.Tests;

/// <summary>OPT-24: tokens stable for the time of a request, restored in the answer.</summary>
public class PseudonymizerTests
{
    [Fact]
    public void OPT_24_the_host_name_and_the_address_are_replaced_by_tokens_then_restored()
    {
        var pseudo = new Pseudonymizer();
        var sent = pseudo.Apply("Serveur de paie : srv-paie-01.exemple.local, 10.1.2.3 ; joignable aussi par 10.1.2.3.");
        Assert.DoesNotContain("srv-paie-01", sent);
        Assert.DoesNotContain("10.1.2.3", sent);
        Assert.Equal("Serveur de paie : HOST_1, IP_1 ; joignable aussi par IP_1.", sent);
        Assert.Equal("srv-paie-01.exemple.local est en 10.1.2.3", pseudo.Restore("HOST_1 est en IP_1"));
    }

    [Fact]
    public void OPT_24_MAC_email_account_IPv6_and_declared_values()
    {
        var pseudo = new Pseudonymizer().Declare(Pseudonymizer.Serial, "SN-7781-AX").Declare(Pseudonymizer.Host, "PAIE01");
        var sent = pseudo.Apply("PAIE01 (série SN-7781-AX), carte 00:1a:2b:3c:4d:5e, fe80::1:2, géré par EXEMPLE\\hery.rakoto, alerte à paie@exemple.mg");
        foreach (var secret in new[] { "PAIE01", "SN-7781-AX", "00:1a:2b:3c:4d:5e", "fe80::1:2", "hery.rakoto", "paie@exemple.mg" })
            Assert.DoesNotContain(secret, sent);
        Assert.Contains("SERIAL_1", sent);
        Assert.Contains("MAC_1", sent);
        Assert.Contains("ACCOUNT_1", sent);
        Assert.Contains("EMAIL_1", sent);
        // Ordinary words and numbers do not move; a token never issued is recognised as invented (OPT-25).
        Assert.Equal("Version 2.4 du lot 12 à 10:30:00 : ok.", new Pseudonymizer().Apply("Version 2.4 du lot 12 à 10:30:00 : ok."));
        Assert.Equal(["IP_7"], pseudo.UnknownTokens("HOST_1 et IP_7"));
    }

    [Fact]
    public void OPT_24_a_declared_value_is_replaced_only_whole_and_an_email_is_replaced_in_full()
    {
        // #541: neither "ACCOUNT_1istrateur" nor "IP_14"; the email of a declared account stays a single token.
        var pseudo = new Pseudonymizer().Declare(Pseudonymizer.Account, "admin").Declare(Pseudonymizer.Account, "lova.rabe").Declare(Pseudonymizer.Ip, "10.1.2.3");
        Assert.Equal("Droits administrateur rendus à ACCOUNT_1 ; écrire à EMAIL_1 ; poste IP_2, passerelle IP_1.",
            pseudo.Apply("Droits administrateur rendus à admin ; écrire à lova.rabe@exemple.fr ; poste 10.1.2.34, passerelle 10.1.2.3."));
        Assert.Equal(("lova.rabe@exemple.fr", "10.1.2.34"), (pseudo.Tokens["EMAIL_1"], pseudo.Tokens["IP_2"]));
    }

    [Fact]
    public void RED_08_firstname_lastname_names_to_have_checked_in_the_directory_then_declared_as_accounts()
    {
        // Neither the part of an email, nor a DOMAIN\name account, nor a three-part name; a duplicate once.
        var text = "Compte de lova.rabe déverrouillé sur srv-print-01.corp.local ; écrire à fara.rasoa@exemple.fr ; EXEMPLE\\hery.rakoto ; Lova.Rabe ; config.json.";
        Assert.Equal(["lova.rabe", "config.json"], Pseudonymizer.AccountCandidates(text, 50));
        Assert.Equal(["lova.rabe"], Pseudonymizer.AccountCandidates(text, 1));
        // Without the directory, "lova.rabe" would be a host name, restored in an article; declared, it is an account.
        Assert.Contains("HOST_", new Pseudonymizer().Apply("Compte de lova.rabe déverrouillé."));
        Assert.Equal("Compte de ACCOUNT_1 déverrouillé.", new Pseudonymizer().Declare(Pseudonymizer.Account, "lova.rabe").Apply("Compte de lova.rabe déverrouillé."));
    }

    [Fact]
    public void OPT_25_the_task_schema_bounds_the_output()
    {
        var schema = JsonDocument.Parse("""
            { "type": "object", "required": ["champ", "valeur"], "additionalProperties": false,
              "properties": { "champ": { "type": "string", "enum": ["criticite", "proprietaire"] }, "valeur": { "type": "string", "maxLength": 20 },
                              "confiance": { "type": "number" }, "cites": { "type": "array", "maxItems": 2, "items": { "type": "integer" } } } }
            """).RootElement;
        string? Check(string json) => SchemaCheck.Error(JsonDocument.Parse(json).RootElement, schema);
        Assert.Null(Check("""{ "champ": "criticite", "valeur": "Vital", "confiance": 0.8, "cites": [1, 2] }"""));
        Assert.Contains("missing", Check("""{ "champ": "criticite" }"""));
        Assert.Contains("not in the list", Check("""{ "champ": "mot de passe", "valeur": "x" }"""));
        Assert.Contains("unexpected", Check("""{ "champ": "criticite", "valeur": "x", "commande": "rm" }"""));
        Assert.Contains("expected", Check("""{ "champ": "criticite", "valeur": 3 }"""));
        Assert.Contains("items", Check("""{ "champ": "criticite", "valeur": "x", "cites": [1, 2, 3] }"""));
        Assert.Contains("expected", Check("""{ "champ": "criticite", "valeur": "x", "cites": [1.5] }"""));
    }

    [Fact]
    public void OPT_22_the_ranges_of_the_IS()
    {
        foreach (var ip in new[] { "127.0.0.1", "::1", "10.2.3.4", "172.20.0.9", "169.254.1.1", "fd00::1", "fe80::1", "::ffff:10.0.0.1" })
            Assert.True(LanguageModelClient.IsInternal(IPAddress.Parse(ip)), ip);
        foreach (var ip in new[] { "8.8.8.8", "172.32.0.1", "2001:db8::1", "::ffff:8.8.8.8" })
            Assert.False(LanguageModelClient.IsInternal(IPAddress.Parse(ip)), ip);
    }
}

/// <summary>
/// Fake inference server in the chat completion format (OPT-21), and internal port of the API that hands over the
/// settings (OPT-23). Each request to the model is kept; the answers are set through a queue.
/// </summary>
public sealed class FakeModelServer : IAsyncLifetime
{
    private WebApplication app = null!;
    public string Url { get; private set; } = "";
    /// <summary>Settings served by <c>GET /internal/language-model</c>; null: 403 (feature switched off).</summary>
    public volatile object? Settings;
    public readonly ConcurrentQueue<JsonElement> Requests = new();
    public readonly ConcurrentQueue<string> Authorizations = new();
    /// <summary>OPT-27: traces handed over by the container.</summary>
    public readonly ConcurrentQueue<JsonElement> Traces = new();
    /// <summary>Contents returned in turn; empty: the last rule stays.</summary>
    public readonly ConcurrentQueue<Func<JsonElement, Task<IResult>>> Replies = new();
    public volatile bool RefuseResponseFormat;

    public static IResult Content(string content) => Results.Json(new { choices = new[] { new { message = new { role = "assistant", content } } } });

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        app = builder.Build();
        app.MapGet("/internal/events", () => Results.StatusCode(403));
        app.MapGet("/internal/language-model", () => Settings is { } s ? Results.Json(s) : Results.StatusCode(403));
        app.MapPost("/internal/language-model/calls", async (HttpContext c) =>
        {
            Traces.Enqueue(await JsonSerializer.DeserializeAsync<JsonElement>(c.Request.Body));
            return Results.Json(new { id = Traces.Count }, statusCode: 201);
        });
        app.MapPost("/v1/chat/completions", async (HttpContext c) =>
        {
            var body = await JsonSerializer.DeserializeAsync<JsonElement>(c.Request.Body);
            Requests.Enqueue(body);
            Authorizations.Enqueue(c.Request.Headers.Authorization.ToString());
            if (RefuseResponseFormat && body.TryGetProperty("response_format", out _))
                return Results.Json(new { error = "response_format inconnu" }, statusCode: 400);
            return Replies.TryDequeue(out var reply) ? await reply(body) : Content("{}");
        });
        await app.StartAsync();
        Url = app.Urls.Single();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();
}

/// <summary>Language model connector in the container (OPT-21 to OPT-25, OPT-28).</summary>
public class LanguageModelClientTests(FakeModelServer model) : IClassFixture<FakeModelServer>, IDisposable
{
    private static readonly JsonElement Schema = JsonDocument.Parse("""
        { "type": "object", "required": ["proprietaire", "motif"], "additionalProperties": false,
          "properties": { "proprietaire": { "type": "string" }, "motif": { "type": "string" } } }
        """).RootElement;

    private readonly WebApplicationFactory<Program> container = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseSetting("Features:Token", FakeInternalApi.Token);
        b.UseSetting("Api:Url", model.Url);
        b.UseSetting("Events:PollMilliseconds", "60000");
        b.UseSetting("Events:IdleMilliseconds", "60000");
    });

    public void Dispose() => container.Dispose();

    private object Settings(bool enabled = true, string? url = null, string location = LanguageModelSettingsData.InSi, int timeout = 120, int maxKb = 64) =>
        new { enabled, location, url = url ?? model.Url + "/v1", model = "qwen2.5:7b", key = "cle-du-modele", timeoutSeconds = timeout, maxResponseKb = maxKb };

    private LanguageModelClient Client() => container.Services.GetRequiredService<LanguageModelClient>();

    private static LanguageModelTask Job(string input = "CI srv-paie-01.exemple.local (10.1.2.3) : qui en est propriétaire ?",
        Func<JsonElement, string?>? check = null) =>
        new("assisted-cmdb", "proprietaire", "v1", "Propose le propriétaire du CI.", input, Schema, check);

    private void Clear()
    {
        model.Traces.Clear();
        model.Requests.Clear();
        model.Replies.Clear();
        model.RefuseResponseFormat = false;
    }

    [Fact]
    public async Task OPT_21_OPT_24_request_in_the_common_format_pseudonymised_and_output_restored()
    {
        Clear();
        model.Settings = Settings();
        model.Replies.Enqueue(_ => Task.FromResult(
            FakeModelServer.Content("```json\n{ \"proprietaire\": \"Équipe paie\", \"motif\": \"HOST_1 (IP_1) héberge la paie.\" }\n```")));
        var pseudo = new Pseudonymizer();
        var result = await Client().RunAsync(Job(), pseudo, CancellationToken.None);

        Assert.True(result.Valid, result.Call.Error);
        Assert.Equal("srv-paie-01.exemple.local (10.1.2.3) héberge la paie.", result.Output!.Value.GetProperty("motif").GetString());
        var sent = Assert.Single(model.Requests);
        Assert.Equal("Bearer cle-du-modele", model.Authorizations.Last());
        Assert.Equal(("qwen2.5:7b", 0, "json_schema"), (sent.GetProperty("model").GetString(), sent.GetProperty("temperature").GetInt32(),
            sent.GetProperty("response_format").GetProperty("type").GetString()));
        var raw = sent.GetRawText();
        Assert.DoesNotContain("srv-paie-01", raw);
        Assert.DoesNotContain("10.1.2.3", raw);
        var user = sent.GetProperty("messages")[1].GetProperty("content").GetString()!;
        Assert.Equal("CI HOST_1 (IP_1) : qui en est propriétaire ?", user);
        // OPT-27: the trace carries the hash of the pseudonymised input, never the input.
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(user))), result.Call.InputHash);
        Assert.Equal(("assisted-cmdb", "proprietaire", "qwen2.5:7b", LanguageModelSettingsData.InSi, "v1", 1, 0),
            (result.Call.Feature, result.Call.Task, result.Call.Model, result.Call.Location, result.Call.PromptVersion, result.Call.Attempts, result.Call.Rejected));
    }

    [Fact]
    public async Task OPT_21_a_server_without_response_format_receives_the_schema_through_the_instructions()
    {
        Clear();
        model.Settings = Settings();
        model.RefuseResponseFormat = true;
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "proprietaire": "Équipe paie", "motif": "Nom du CI." }""")));
        var result = await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None);
        Assert.True(result.Valid, result.Call.Error);
        var last = model.Requests.Last();
        Assert.False(last.TryGetProperty("response_format", out _));
        Assert.Contains("\"proprietaire\"", last.GetProperty("messages")[0].GetProperty("content").GetString());
    }

    [Fact]
    public async Task OPT_25_a_non_compliant_answer_is_discarded_and_retried_once()
    {
        Clear();
        model.Settings = Settings();
        // Not JSON, then compliant: valid on the second try, one answer discarded.
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("Le propriétaire est l'équipe paie.")));
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "proprietaire": "Équipe paie", "motif": "HOST_1" }""")));
        var retried = await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None);
        Assert.Equal((LanguageModelClient.Valid, 2, 1), (retried.Call.Outcome, retried.Call.Attempts, retried.Call.Rejected));

        // Invented token, then unexpected field: discarded twice, non-compliant, no output.
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "proprietaire": "ACCOUNT_4", "motif": "IP_9" }""")));
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "proprietaire": "x", "motif": "y", "commande": "supprimer" }""")));
        var refused = await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None);
        Assert.Equal((LanguageModelClient.NonConforming, 2, 2), (refused.Call.Outcome, refused.Call.Attempts, refused.Call.Rejected));
        Assert.Null(refused.Output);
        Assert.Contains("unexpected", refused.Call.Error);

        // A reference the task does not know is discarded like an unknown token.
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "proprietaire": "Équipe inconnue", "motif": "-" }""")));
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "proprietaire": "Équipe paie", "motif": "-" }""")));
        var checkedRef = await Client().RunAsync(Job(check: o => o.GetProperty("proprietaire").GetString() == "Équipe paie" ? null : "Groupe inconnu."),
            new Pseudonymizer(), CancellationToken.None);
        Assert.Equal((LanguageModelClient.Valid, 1), (checkedRef.Call.Outcome, checkedRef.Call.Rejected));
    }

    [Fact]
    public async Task OPT_28_failure_delay_and_size_return_a_reasoned_outcome_without_throwing()
    {
        Clear();
        model.Settings = Settings();
        model.Replies.Enqueue(_ => Task.FromResult(Results.StatusCode(500)));
        var down = await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None);
        Assert.Equal(LanguageModelClient.Error, down.Call.Outcome);
        Assert.Contains("HTTP 500", down.Call.Error);
        Assert.DoesNotContain("cle-du-modele", down.Call.Error);

        // Request timeout exceeded: "timeout", without a second try.
        model.Replies.Enqueue(async _ => { await Task.Delay(5000); return FakeModelServer.Content("{}"); });
        var slow = await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None,
            JsonSerializer.Deserialize<LanguageModelSettingsData>(JsonSerializer.Serialize(Settings(timeout: 1)), JsonSerializerOptions.Web));
        Assert.Equal((LanguageModelClient.Timeout, 1), (slow.Call.Outcome, slow.Call.Attempts));

        // Answer larger than the maximum size: discarded, twice.
        var big = FakeModelServer.Content($$"""{ "proprietaire": "{{new string('x', 3000)}}", "motif": "-" }""");
        model.Replies.Enqueue(_ => Task.FromResult(big));
        model.Replies.Enqueue(_ => Task.FromResult(big));
        var large = await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None,
            JsonSerializer.Deserialize<LanguageModelSettingsData>(JsonSerializer.Serialize(Settings(maxKb: 1)), JsonSerializerOptions.Web));
        Assert.Equal((LanguageModelClient.NonConforming, 2), (large.Call.Outcome, large.Call.Rejected));
        Assert.Contains("1 KB", large.Call.Error);
    }

    [Fact]
    public async Task OPT_28_one_request_to_the_model_at_a_time()
    {
        Clear();
        model.Settings = Settings();
        // Counted by this test's answers only: a slow request from another test may still be running on the server side.
        int inFlight = 0, max = 0;
        for (var i = 0; i < 3; i++)
            model.Replies.Enqueue(async _ =>
            {
                var now = Interlocked.Increment(ref inFlight);
                lock (model) max = Math.Max(max, now);
                await Task.Delay(200);
                Interlocked.Decrement(ref inFlight);
                return FakeModelServer.Content("""{ "proprietaire": "a", "motif": "b" }""");
            });
        var client = Client();
        var all = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => client.RunAsync(Job(), new Pseudonymizer(), CancellationToken.None)));
        Assert.All(all, r => Assert.True(r.Valid, r.Call.Error));
        Assert.Equal(1, max);
    }

    [Fact]
    public async Task OPT_22_OPT_23_location_checked_on_call_and_settings_read_again_on_each_call()
    {
        Clear();
        // Public address declared "inside the IS" (setting from before a resolution change): no call.
        model.Settings = Settings(url: "http://8.8.8.8:9/v1");
        var outside = await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None);
        Assert.Equal(LanguageModelClient.Error, outside.Call.Outcome);
        Assert.Contains("outside the IT estate", outside.Call.Error);
        Assert.Empty(model.Requests);

        // Feature switched off (403) or model disabled: nothing is sent; the trial passes its settings, even disabled.
        model.Settings = null;
        Assert.Contains("unreadable", (await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None)).Call.Error);
        model.Settings = Settings(enabled: false);
        Assert.Contains("disabled", (await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None)).Call.Error);
        Assert.Empty(model.Requests);
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "proprietaire": "a", "motif": "b" }""")));
        var essay = await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None,
            JsonSerializer.Deserialize<LanguageModelSettingsData>(JsonSerializer.Serialize(Settings(enabled: false)), JsonSerializerOptions.Web));
        Assert.True(essay.Valid, essay.Call.Error);
    }

    [Fact]
    public async Task OPT_27_each_call_of_a_feature_hands_over_its_trace_without_the_prompt_or_the_answer()
    {
        Clear();
        model.Settings = Settings();
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "proprietaire": "Équipe paie", "motif": "HOST_1 en IP_1" }""")));
        var result = await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None);
        Assert.True(result.Valid, result.Call.Error);
        var trace = Assert.Single(model.Traces);
        Assert.Equal(("assisted-cmdb", "proprietaire", "qwen2.5:7b", "On-premises", "v1", "valid", result.Call.InputHash),
            (trace.GetProperty("feature").GetString(), trace.GetProperty("task").GetString(), trace.GetProperty("model").GetString(),
             trace.GetProperty("location").GetString(), trace.GetProperty("promptVersion").GetString(), trace.GetProperty("outcome").GetString(),
             trace.GetProperty("inputHash").GetString()));
        var raw = trace.GetRawText();
        foreach (var clear in new[] { "srv-paie-01", "10.1.2.3", "HOST_1", "Équipe paie", "propriétaire ?" }) Assert.DoesNotContain(clear, raw);

        // The trial does not hand over a trace: the API keeps it itself.
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "proprietaire": "a", "motif": "b" }""")));
        await Client().RunAsync(Job(), new Pseudonymizer(), CancellationToken.None,
            JsonSerializer.Deserialize<LanguageModelSettingsData>(JsonSerializer.Serialize(Settings()), JsonSerializerOptions.Web));
        Assert.Single(model.Traces);
    }

    [Fact]
    public async Task OPT_26_the_trial_takes_the_path_of_a_task_and_returns_its_trace()
    {
        Clear();
        model.Settings = null;   // Assisted CMDB switched off: the trial reads nothing from the API, it receives its settings.
        var http = container.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.PostAsJsonAsync("/language-model/test", Settings(enabled: false))).StatusCode);
        http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", FakeInternalApi.Token);

        // The model copies the token of the host name: valid; the host name never went out.
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "status": "ready", "host": "HOST_1" }""")));
        var ok = JsonDocument.Parse(await (await http.PostAsJsonAsync("/language-model/test", Settings(enabled: false))).Content.ReadAsStringAsync())
            .RootElement.GetProperty("call");
        Assert.Equal(("language-model", "test", "valid"), (ok.GetProperty("feature").GetString(), ok.GetProperty("task").GetString(), ok.GetProperty("outcome").GetString()));
        Assert.DoesNotContain(LanguageModelEssay.Host, model.Requests.Last().GetRawText());
        Assert.Empty(model.Traces);

        // A model that does not copy the token fails the trial, reason given.
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "status": "ready", "host": "server" }""")));
        model.Replies.Enqueue(_ => Task.FromResult(FakeModelServer.Content("""{ "status": "ready", "host": "server" }""")));
        var bad = JsonDocument.Parse(await (await http.PostAsJsonAsync("/language-model/test", Settings())).Content.ReadAsStringAsync())
            .RootElement.GetProperty("call");
        Assert.Equal("non-conforming", bad.GetProperty("outcome").GetString());
        Assert.Contains("host name token", bad.GetProperty("error").GetString());
    }
}

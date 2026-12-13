using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Notifications;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Tests;

/// <summary>
/// F15 work, step 5d (page content audit, finding 75): a changed SSH host key or
/// certificate is a security signal (CFG-53): it appears in "Urgent" in the console
/// of the perimeter's managers and is notified to them, once per new fingerprint, with a
/// link to the keys tab in the email.
/// </summary>
[Collection("api-cmdb")]
public class HostKeyChangeF15Tests(ApiFixture api) : IAsyncLifetime
{
    // Starting the API applies the migrations: run alone, this test arrives before them.
    public async Task InitializeAsync() => await api.Client().GetAsync("/health/live");

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private async Task<int> Site(string tag, string manager)
    {
        var perimeter = (await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" }))).GetProperty("id").GetInt32();
        await using var db = api.Database();
        db.PerimeterAssignments.Add(new PerimeterAssignment
        {
            PerimeterId = perimeter, PrincipalType = "User", PrincipalId = manager, PrincipalDisplayName = manager, Role = "Manager",
        });
        await db.SaveChangesAsync();
        return perimeter;
    }

    private async Task<int> Key(int perimeter, string host, string? pending, string protocol = SshHostKey.Ssh)
    {
        await using var db = api.Database();
        var key = new SshHostKey
        {
            PerimeterId = perimeter, Protocol = protocol, Host = host, Port = protocol == SshHostKey.Tls ? 443 : 22, Algorithm = "ssh-ed25519",
            Fingerprint = "SHA256:ancienne", PendingAlgorithm = pending is null ? null : "ssh-ed25519", PendingFingerprint = pending,
            PendingSeenAt = pending is null ? null : DateTime.UtcNow.AddHours(-2),
        };
        db.SshHostKeys.Add(key);
        await db.SaveChangesAsync();
        return key.Id;
    }

    private static List<JsonElement> Items(JsonElement list) => list.EnumerateArray().ToList();

    [Fact]
    public async Task F15_finding_75_a_changed_key_appears_in_Urgent_for_the_managers_of_the_perimeter_only()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var manager = $"gest.{tag}";
        var perimeter = await Site(tag, manager);
        var other = $"autre.{tag}";
        await Site($"{tag}b", other);
        var changed = await Key(perimeter, $"10.63.1.{Random.Shared.Next(2, 250)}", $"SHA256:nouvelle-{tag}");
        var cert = await Key(perimeter, $"hv-{tag}", $"SHA256:cert-{tag}", SshHostKey.Tls);
        var calm = await Key(perimeter, $"10.63.2.{Random.Shared.Next(2, 250)}", null);

        var urgent = Items((await Json(await api.Client("User", manager).GetAsync($"/api/console?perimeter={perimeter}")))
            .GetProperty("management").GetProperty("hostKeyChanges"));
        var ssh = Assert.Single(urgent, i => i.GetProperty("id").GetInt32() == changed);
        Assert.Equal(("host-key", "SSH host key changed"), (ssh.GetProperty("type").GetString(), ssh.GetProperty("title").GetString()));
        Assert.EndsWith(":22", ssh.GetProperty("reference").GetString());
        Assert.StartsWith("Connection refused for 2 h", ssh.GetProperty("status").GetString());
        Assert.Equal("Hypervisor certificate changed", Assert.Single(urgent, i => i.GetProperty("id").GetInt32() == cert).GetProperty("title").GetString());
        Assert.DoesNotContain(urgent, i => i.GetProperty("id").GetInt32() == calm);

        // The manager of another perimeter does not see it.
        var elsewhere = (await Json(await api.Client("User", other).GetAsync("/api/console"))).GetProperty("management").GetProperty("hostKeyChanges");
        Assert.DoesNotContain(Items(elsewhere), i => i.GetProperty("id").GetInt32() == changed);
    }

    [Fact]
    public async Task F15_finding_75_the_notification_goes_once_per_new_fingerprint()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var manager = $"gest.{tag}";
        var perimeter = await Site(tag, manager);
        var host = $"srv-{tag}";
        var id = await Key(perimeter, host, $"SHA256:premiere-{tag}");
        async Task<List<string>> Events() => Items((await Json(await api.Client("User", manager).GetAsync("/api/notifications"))).GetProperty("items"))
            .Where(n => n.GetProperty("reference").GetString() == $"{host}:22").Select(n => n.GetProperty("event").GetString()!).ToList();
        async Task Run() => await Json(await api.Client().PostAsync("/api/notifications/run", null));

        await Run();
        await Run();   // no duplicate
        Assert.Equal([$"Connection refused, new fingerprint SHA256:premiere-{tag} to check"], await Events());

        // Another fingerprint later: another event.
        await using (var db = api.Database())
            await db.SshHostKeys.Where(k => k.Id == id).ExecuteUpdateAsync(u => u.SetProperty(k => k.PendingFingerprint, $"SHA256:seconde-{tag}"));
        await Run();
        Assert.Equal(2, (await Events()).Count);
        Assert.Contains($"Connection refused, new fingerprint SHA256:seconde-{tag} to check", await Events());
    }

    [Fact]
    public void F15_finding_75_the_email_leads_to_the_keys_tab()
    {
        Notification Of(string type, int id) => new() { TargetType = type, TargetId = id };
        Assert.Equal("https://itsm.example.org/settings/discovery?tab=ssh",
            MailDispatch.LinkOf("https://itsm.example.org", Of(HostKeyChange.Type, 12)));
        Assert.Equal("https://itsm.example.org/incidents/5", MailDispatch.LinkOf("https://itsm.example.org", Of("incident", 5)));
        Assert.Null(MailDispatch.LinkOf("", Of(HostKeyChange.Type, 12)));
        Assert.Null(MailDispatch.LinkOf("https://itsm.example.org", Of("inconnu", 1)));
    }
}

using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Notifications;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Tests;

/// <summary>
/// Chantier F15, étape 5d (audit du contenu des pages, constat 75) : une clé d'hôte SSH ou un
/// certificat changé est un signal de sécurité (CFG-53) : il paraît dans « Urgent » de la console
/// des gestionnaires du périmètre et leur est notifié, une fois par empreinte nouvelle, avec un
/// lien vers l'onglet des clés dans le courriel.
/// </summary>
[Collection("api-cmdb")]
public class HostKeyChangeF15Tests(ApiFixture api) : IAsyncLifetime
{
    // Le démarrage de l'API applique les migrations : lancé seul, ce test arrive avant elles.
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
    public async Task F15_constat_75_une_cle_changee_parait_dans_Urgent_pour_les_gestionnaires_du_perimetre_seulement()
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
        Assert.Equal(("host-key", "Clé d'hôte SSH changée"), (ssh.GetProperty("type").GetString(), ssh.GetProperty("title").GetString()));
        Assert.EndsWith(":22", ssh.GetProperty("reference").GetString());
        Assert.StartsWith("Connexion refusée depuis 2 h", ssh.GetProperty("status").GetString());
        Assert.Equal("Certificat d'hyperviseur changé", Assert.Single(urgent, i => i.GetProperty("id").GetInt32() == cert).GetProperty("title").GetString());
        Assert.DoesNotContain(urgent, i => i.GetProperty("id").GetInt32() == calm);

        // Le gestionnaire d'un autre périmètre ne la voit pas.
        var elsewhere = (await Json(await api.Client("User", other).GetAsync("/api/console"))).GetProperty("management").GetProperty("hostKeyChanges");
        Assert.DoesNotContain(Items(elsewhere), i => i.GetProperty("id").GetInt32() == changed);
    }

    [Fact]
    public async Task F15_constat_75_la_notification_part_une_fois_par_empreinte_nouvelle()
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
        await Run();   // pas de doublon
        Assert.Equal([$"Connexion refusée, nouvelle empreinte SHA256:premiere-{tag} à vérifier"], await Events());

        // Une autre empreinte plus tard : un autre événement.
        await using (var db = api.Database())
            await db.SshHostKeys.Where(k => k.Id == id).ExecuteUpdateAsync(u => u.SetProperty(k => k.PendingFingerprint, $"SHA256:seconde-{tag}"));
        await Run();
        Assert.Equal(2, (await Events()).Count);
        Assert.Contains($"Connexion refusée, nouvelle empreinte SHA256:seconde-{tag} à vérifier", await Events());
    }

    [Fact]
    public void F15_constat_75_le_courriel_mene_a_l_onglet_des_cles()
    {
        Notification Of(string type, int id) => new() { TargetType = type, TargetId = id };
        Assert.Equal("https://itsm.example.org/settings/discovery?tab=ssh",
            MailDispatch.LinkOf("https://itsm.example.org", Of(HostKeyChange.Type, 12)));
        Assert.Equal("https://itsm.example.org/incidents/5", MailDispatch.LinkOf("https://itsm.example.org", Of("incident", 5)));
        Assert.Null(MailDispatch.LinkOf("", Of(HostKeyChange.Type, 12)));
        Assert.Null(MailDispatch.LinkOf("https://itsm.example.org", Of("inconnu", 1)));
    }
}

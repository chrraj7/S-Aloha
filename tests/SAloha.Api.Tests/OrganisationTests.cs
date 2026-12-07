using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SAloha.Api.Core.Organisation;

namespace SAloha.Api.Tests;

/// <summary>
/// Organisation (F16, ADR-0029), étape 1a : le fuseau réglé par l'Admin (ORG-10), la lecture publique (ORG-07),
/// la trace au journal (ORG-01), la page Santé, et « aujourd'hui » calculé dans le fuseau de l'organisation (ORG-12).
/// </summary>
[Collection("api")]
public class OrganisationTests(ApiFixture api) : IAsyncLifetime
{
    private JsonElement original;

    public async Task InitializeAsync()
    {
        // Le démarrage de l'API applique les migrations et crée la ligne des réglages (ORG-10).
        await api.Client().GetAsync("/health/live");
        original = await Json(await api.Client().GetAsync("/api/admin/settings/organisation"));
    }

    // Les autres tests partagent la base : les réglages d'origine sont rétablis, tous.
    public async Task DisposeAsync()
    {
        string? S(string name) => original.GetProperty(name).ValueKind == JsonValueKind.Null ? null : original.GetProperty(name).GetString();
        await Json(await api.Client().PutAsJsonAsync("/api/admin/settings/organisation", new
        {
            timeZone = S("timeZone"), defaultWorkingDays = S("defaultWorkingDays"), defaultOpeningTime = S("defaultOpeningTime"),
            defaultClosingTime = S("defaultClosingTime"), defaultHolidays = S("defaultHolidays"), digestTime = S("digestTime"),
        }));
    }

    private static object Settings(string zone, string digest = "07:30") => new
    {
        timeZone = zone, defaultWorkingDays = "1,2,3,4,5", defaultOpeningTime = "08:00", defaultClosingTime = "18:00",
        defaultHolidays = "2026-12-25", digestTime = digest,
    };

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    /// <summary>Horloge fixe : l'instant présent des calculs de jour, sans toucher à la validité des jetons.</summary>
    private sealed class FixedClock : UtcClock
    {
        public DateTime Now { get; set; }
        public override DateTime UtcNow => Now;
    }

    private WebApplicationFactory<Program> At(FixedClock clock) => new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
        .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
        .UseSetting("Jwt:Key", ApiFixture.JwtKey).UseSetting("Jwt:Issuer", "S-Aloha")
        .UseSetting("Discovery:IntervalMinutes", "0").UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
        .ConfigureTestServices(s => { s.RemoveAll<UtcClock>(); s.AddSingleton<UtcClock>(clock); }));

    private static HttpClient As(WebApplicationFactory<Program> factory, string username, string role)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token(username, role));
        return client;
    }

    [Fact]
    public async Task ORG_07_le_fuseau_se_lit_sans_connexion()
    {
        var org = await Json(await api.AnonymousClient().GetAsync("/api/organisation"));
        Assert.Equal(original.GetProperty("timeZone").GetString(), org.GetProperty("timeZone").GetString());
        // Rien d'autre que ce que la page de connexion doit lire.
        Assert.Single(org.EnumerateObject());
    }

    [Fact]
    public async Task ORG_10_l_Admin_regle_un_fuseau_IANA_connu_trace_au_journal()
    {
        var admin = api.Client();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Mars/Olympus"))).StatusCode);
        // Un nom Windows n'est pas un nom IANA, même si le système sait le convertir.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Romance Standard Time"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Indian/Antananarivo", "7h30"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager").PutAsJsonAsync("/api/admin/settings/organisation", Settings("Indian/Antananarivo"))).StatusCode);

        var saved = await Json(await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Indian/Antananarivo")));
        Assert.Equal("Indian/Antananarivo", saved.GetProperty("timeZone").GetString());
        Assert.Equal("Indian/Antananarivo", (await Json(await api.AnonymousClient().GetAsync("/api/organisation"))).GetProperty("timeZone").GetString());
        // ORG-16 : le calendrier par défaut est lu par tout utilisateur connecté.
        var calendar = await Json(await api.Client("User", "lecteur.org").GetAsync("/api/organisation/calendar"));
        Assert.Equal("1,2,3,4,5", calendar.GetProperty("workingDays").GetString());
        Assert.Equal("2026-12-25", calendar.GetProperty("holidays").GetString());

        // ORG-01 : la modification est au journal d'audit.
        var audit = await Json(await admin.GetAsync("/api/admin/audit?type=parametre"));
        Assert.Contains(audit.GetProperty("items").EnumerateArray(), e => e.GetProperty("reference").GetString() == "Organisation"
            && e.GetProperty("field").GetString() == "timeZone" && e.GetProperty("newValue").GetString() == "Indian/Antananarivo");

        // Page Santé : le fuseau est trouvé, l'heure de l'organisation est donnée.
        var health = await Json(await admin.GetAsync("/api/admin/health"));
        var component = health.GetProperty("components").EnumerateArray().Single(c => c.GetProperty("name").GetString() == "Heure de l'organisation");
        Assert.Equal("OK", component.GetProperty("state").GetString());
        Assert.Contains("Indian/Antananarivo", component.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ORG_12_a_Papeete_une_action_n_est_en_retard_que_le_lendemain_de_son_echeance_heure_locale()
    {
        // 7 décembre, 14 h à Papeete : le jour UTC est déjà le 8, mais pour l'organisation c'est encore le 7.
        var clock = new FixedClock { Now = new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc) };
        await using var factory = At(clock);
        var admin = As(factory, "papeete.org", "Admin");
        await Json(await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Pacific/Tahiti")));

        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = "Coupures du lien de Papeete", description = "d", impact = "Moyen", urgency = "Moyenne", category = "c", affectedService = "s", source = "Proactif",
        }));
        var action = await Json(await admin.PostAsJsonAsync($"/api/problems/{problem.GetProperty("id").GetInt32()}/actions", new
        {
            title = "Remplacer le routeur de Papeete", description = "", status = (string?)null, dueDate = new DateTime(2026, 12, 7),
            raci = new[]
            {
                new { role = "R", assigneeType = "User", assigneeId = "papeete.org", assigneeDisplayName = "Papeete Org" },
                new { role = "A", assigneeType = "User", assigneeId = "lova.rabe", assigneeDisplayName = "Lova Rabe" },
            },
        }));
        var id = action.GetProperty("id").GetInt32();

        async Task<bool> Overdue() => (await Json(await admin.GetAsync("/api/console"))).GetProperty("myActions").EnumerateArray()
            .Single(a => a.GetProperty("id").GetInt32() == id).GetProperty("overdue").GetBoolean();

        Assert.False(await Overdue());
        // Minuit à Papeete (10 h UTC) : le 8 commence, l'action est en retard.
        clock.Now = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);
        Assert.True(await Overdue());
    }

    [Fact]
    public async Task ORG_11_a_Papeete_une_demande_echue_un_jour_saisi_n_est_en_retard_que_le_lendemain()
    {
        // L'échéance saisie au formulaire est un jour, rangé à minuit UTC : le 7 décembre court jusqu'à minuit à Papeete.
        var clock = new FixedClock { Now = new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc) };   // 7 décembre, 14 h à Papeete
        await using var factory = At(clock);
        var admin = As(factory, "papeete.org", "Admin");
        await Json(await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Pacific/Tahiti")));
        var request = await Json(await admin.PostAsJsonAsync("/api/requests", new
        {
            title = "Poste du nouvel arrivant de Papeete", requestedItem = "Poste portable", status = (string?)null,
            dueDate = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc),
        }));
        var id = request.GetProperty("id").GetInt32();
        async Task<bool> Overdue() => (await Json(await admin.GetAsync($"/api/requests/{id}"))).GetProperty("overdue").GetBoolean();

        Assert.False(await Overdue());
        clock.Now = new DateTime(2026, 12, 8, 9, 59, 0, DateTimeKind.Utc);   // 23 h 59 le 7 à Papeete
        Assert.False(await Overdue());
        clock.Now = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);   // minuit le 8 à Papeete
        Assert.True(await Overdue());
    }

    [Fact]
    public async Task ORG_13_l_export_du_journal_donne_l_heure_de_l_organisation_et_nomme_son_fuseau()
    {
        var admin = api.Client();
        await Json(await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Pacific/Noumea")));
        var entry = (await Json(await admin.GetAsync("/api/admin/audit?type=parametre"))).GetProperty("items").EnumerateArray()
            .First(e => e.GetProperty("field").GetString() == "timeZone" && e.GetProperty("newValue").GetString() == "Pacific/Noumea");
        var at = entry.GetProperty("at").GetDateTime().ToUniversalTime();
        var local = TimeZoneInfo.ConvertTimeFromUtc(at, TimeZoneInfo.FindSystemTimeZoneById("Pacific/Noumea"));

        var res = await admin.GetAsync("/api/admin/audit/export?type=parametre");
        Assert.True(res.IsSuccessStatusCode);
        var lines = (await res.Content.ReadAsStringAsync()).TrimStart('\uFEFF').Split("\r\n");
        Assert.StartsWith("Date (Pacific/Noumea);Auteur;", lines[0]);
        Assert.Contains(lines, l => l.StartsWith(local.ToString("dd/MM/yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture))
                                    && l.Contains(";timeZone;") && l.Contains(";Pacific/Noumea;"));
    }
}

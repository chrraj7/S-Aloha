using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tafarina.Api.Core.Organisation;

namespace Tafarina.Api.Tests;

/// <summary>
/// Organisation (F16, ADR-0029). Étape 1a : le fuseau réglé par l'Admin (ORG-10), la trace au journal (ORG-01), la
/// page Santé, et « aujourd'hui » calculé dans le fuseau de l'organisation (ORG-12). Étape 1b : l'identité (nom, nom
/// court, message, contact du support, ORG-02, ORG-03, ORG-06), les logos (ORG-05) et la lecture publique (ORG-07).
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

    // Les autres tests partagent la base : les réglages d'origine sont rétablis, tous, et les logos retirés.
    public async Task DisposeAsync()
    {
        string? S(string name) => original.GetProperty(name).ValueKind == JsonValueKind.Null ? "" : original.GetProperty(name).GetString();
        var support = original.GetProperty("support");
        await Json(await api.Client().PutAsJsonAsync("/api/admin/settings/organisation", new
        {
            timeZone = S("timeZone"), defaultWorkingDays = S("defaultWorkingDays"), defaultOpeningTime = S("defaultOpeningTime"),
            defaultClosingTime = S("defaultClosingTime"), defaultHolidays = S("defaultHolidays"), digestTime = S("digestTime"),
            name = S("name"), shortName = S("shortName"), loginMessage = S("loginMessage"),
            supportEmail = support.GetProperty("email").GetString(), supportPhone = support.GetProperty("phone").GetString(),
            supportUrl = support.GetProperty("url").GetString(),
        }));
        foreach (var theme in new[] { "clair", "sombre" }) await api.Client().DeleteAsync($"/api/admin/settings/organisation/logo?theme={theme}");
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
        .UseSetting("Jwt:Key", ApiFixture.JwtKey).UseSetting("Jwt:Issuer", "Tafarina")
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
        // Rien d'autre que ce que la page de connexion et l'application mobile doivent lire.
        Assert.Equal(["loginMessage", "logos", "name", "shortName", "support", "timeZone"], org.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal(["email", "phone", "url"], org.GetProperty("support").EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal(["clair", "sombre"], org.GetProperty("logos").EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    private static object Identity(string name, string shortName = "", string message = "", string email = "", string phone = "", string url = "") =>
        new { name, shortName, loginMessage = message, supportEmail = email, supportPhone = phone, supportUrl = url };

    [Fact]
    public async Task ORG_02_03_06_l_Admin_regle_l_identite_lue_sans_connexion_et_tracee()
    {
        var admin = api.Client();
        var put = (object dto) => admin.PutAsJsonAsync("/api/admin/settings/organisation", dto);
        // Bornes et formats (ORG-03, ORG-06).
        Assert.Equal(HttpStatusCode.BadRequest, (await put(Identity(new string('n', 101)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await put(Identity("Mairie", new string('c', 21)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await put(Identity("Mairie", message: new string('m', 301)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await put(Identity("Mairie\nde Papeete"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await put(Identity("Mairie", email: "pas-un-courriel"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await put(Identity("Mairie", phone: "appelez-nous"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await put(Identity("Mairie", url: "javascript:alert(1)"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager").PutAsJsonAsync("/api/admin/settings/organisation", Identity("Mairie"))).StatusCode);

        await Json(await put(Identity("Mairie de Papeete", "", "Comptes de la mairie seulement.", "support@papeete.example", "+689 40 00 00 00",
            "https://support.papeete.example")));
        var org = await Json(await api.AnonymousClient().GetAsync("/api/organisation"));
        Assert.Equal("Mairie de Papeete", org.GetProperty("name").GetString());
        // ORG-03 : sans nom court, le nom.
        Assert.Equal("Mairie de Papeete", org.GetProperty("shortName").GetString());
        Assert.Equal("Comptes de la mairie seulement.", org.GetProperty("loginMessage").GetString());
        Assert.Equal("support@papeete.example", org.GetProperty("support").GetProperty("email").GetString());
        Assert.Equal("https://support.papeete.example", org.GetProperty("support").GetProperty("url").GetString());

        // Un champ absent reste inchangé : la carte « Heure » s'enregistre sans toucher à l'identité.
        await Json(await put(Settings("Europe/Paris")));
        var settings = await Json(await admin.GetAsync("/api/admin/settings/organisation"));
        Assert.Equal("Mairie de Papeete", settings.GetProperty("name").GetString());
        Assert.Equal("+689 40 00 00 00", settings.GetProperty("support").GetProperty("phone").GetString());
        // Une valeur vide efface ; le nom court réglé prend le pas sur le nom.
        await Json(await put(new { shortName = "Papeete", supportPhone = "" }));
        org = await Json(await api.AnonymousClient().GetAsync("/api/organisation"));
        Assert.Equal("Papeete", org.GetProperty("shortName").GetString());
        Assert.Equal("", org.GetProperty("support").GetProperty("phone").GetString());

        // ORG-01 : chaque modification est au journal d'audit.
        var audit = await Json(await admin.GetAsync("/api/admin/audit?type=parametre&reference=Organisation"));
        Assert.Contains(audit.GetProperty("items").EnumerateArray(), e => e.GetProperty("field").GetString() == "name"
            && e.GetProperty("newValue").GetString() == "Mairie de Papeete");
        Assert.Contains(audit.GetProperty("items").EnumerateArray(), e => e.GetProperty("field").GetString() == "shortName"
            && e.GetProperty("newValue").GetString() == "Papeete");
    }

    /// <summary>En-tête PNG (signature et bloc IHDR) : les dimensions se lisent sans décoder l'image.</summary>
    private static byte[] Png(int width, int height, int size = 64)
    {
        var b = new byte[size];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(b, 0);
        b[11] = 13;
        "IHDR"u8.ToArray().CopyTo(b, 12);
        BinaryPrimitives.WriteInt32BigEndian(b.AsSpan(16), width);
        BinaryPrimitives.WriteInt32BigEndian(b.AsSpan(20), height);
        return b;
    }

    /// <summary>En-tête WebP sans perte (VP8L) : largeur − 1 et hauteur − 1 sur 14 bits.</summary>
    private static byte[] WebP(int width, int height)
    {
        var b = new byte[48];
        "RIFF"u8.ToArray().CopyTo(b, 0);
        BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(4), b.Length - 8);
        "WEBPVP8L"u8.ToArray().CopyTo(b, 8);
        BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(16), b.Length - 20);
        b[20] = 0x2F;
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(21), (uint)(width - 1) | (uint)(height - 1) << 14);
        return b;
    }

    private static MultipartFormDataContent Form(byte[] bytes, string name, string type)
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue(type);
        return new MultipartFormDataContent { { content, "file", name } };
    }

    [Fact]
    public async Task ORG_05_un_logo_PNG_ou_WebP_verifie_sur_son_contenu_servi_sans_detection_de_type()
    {
        var admin = api.Client();
        Task<HttpResponseMessage> Upload(string theme, byte[] bytes, string name = "logo.png", string type = "image/png") =>
            admin.PutAsync($"/api/admin/settings/organisation/logo?theme={theme}", Form(bytes, name, type));

        // Refusés : un SVG renommé en .png, une image trop petite ou trop grande, un fichier trop lourd, un thème inconnu.
        var svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>"u8.ToArray();
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("clair", svg)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("clair", Png(16, 16))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("clair", Png(3000, 40))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("clair", Png(64, 64, 513 * 1024))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("bleu", Png(64, 64))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager").PutAsync("/api/admin/settings/organisation/logo?theme=clair",
            Form(Png(64, 64), "logo.png", "image/png"))).StatusCode);

        // Accepté : le type vient de la signature, pas du nom ni du type annoncé.
        var png = Png(256, 64);
        var logos = await Json(await Upload("clair", png, "logo.webp", "image/webp"));
        var version = logos.GetProperty("clair").GetString();
        Assert.False(string.IsNullOrEmpty(version));
        Assert.Equal(JsonValueKind.Null, logos.GetProperty("sombre").ValueKind);
        Assert.Equal(version, (await Json(await api.AnonymousClient().GetAsync("/api/organisation"))).GetProperty("logos").GetProperty("clair").GetString());

        var served = await api.AnonymousClient().GetAsync($"/api/organisation/logo?theme=clair&v={version}");
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal("image/png", served.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", served.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("immutable", served.Headers.CacheControl!.ToString());
        Assert.Equal(png, await served.Content.ReadAsByteArrayAsync());

        // Le thème sombre : un WebP sans perte.
        await Json(await Upload("sombre", WebP(128, 128), "sombre.png", "image/png"));
        var dark = await api.AnonymousClient().GetAsync("/api/organisation/logo?theme=sombre");
        Assert.Equal("image/webp", dark.Content.Headers.ContentType!.MediaType);
        Assert.Contains("no-cache", dark.Headers.CacheControl!.ToString());

        // Retrait : plus de logo, 404.
        logos = await Json(await admin.DeleteAsync("/api/admin/settings/organisation/logo?theme=sombre"));
        Assert.Equal(JsonValueKind.Null, logos.GetProperty("sombre").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await api.AnonymousClient().GetAsync("/api/organisation/logo?theme=sombre")).StatusCode);

        // ORG-01 : « remplacé », « retiré », jamais le contenu.
        await using var db = api.Database();
        var audit = await db.AuditEntries.Where(a => a.Reference == "Organisation" && (a.Field == "logoClair" || a.Field == "logoSombre")).ToListAsync();
        Assert.Contains(audit, a => a.Field == "logoClair" && a.NewValue == "remplacé");
        Assert.Contains(audit, a => a.Field == "logoSombre" && a.NewValue == "retiré");
        Assert.All(audit, a => Assert.True((a.NewValue ?? "").Length < 20));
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

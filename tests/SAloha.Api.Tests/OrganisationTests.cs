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
using SAloha.Api.Core.Organisation;

namespace SAloha.Api.Tests;

/// <summary>
/// Organisation (F16, ADR-0029). Step 1a: the time zone set by the Admin (ORG-10), the trace in the log (ORG-01), the
/// Health page, and "today" computed in the organisation's time zone (ORG-12). Step 1b: the identity (name, short
/// name, message, support contact, ORG-02, ORG-03, ORG-06), the logos (ORG-05) and the public read (ORG-07).
/// </summary>
[Collection("api")]
public class OrganisationTests(ApiFixture api) : IAsyncLifetime
{
    private JsonElement original;

    public async Task InitializeAsync()
    {
        // Starting the API applies the migrations and creates the settings row (ORG-10).
        await api.Client().GetAsync("/health/live");
        original = await Json(await api.Client().GetAsync("/api/admin/settings/organisation"));
    }

    // The other tests share the database: the original settings are restored, all of them, and the logos removed.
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
        foreach (var theme in new[] { "light", "dark" }) await api.Client().DeleteAsync($"/api/admin/settings/organisation/logo?theme={theme}");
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

    /// <summary>Fixed clock: the present instant of the day calculations, without touching the validity of the tokens.</summary>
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
    public async Task ORG_07_the_time_zone_is_read_without_sign_in()
    {
        var org = await Json(await api.AnonymousClient().GetAsync("/api/organisation"));
        Assert.Equal(original.GetProperty("timeZone").GetString(), org.GetProperty("timeZone").GetString());
        // Nothing but what the sign-in page and the mobile application must read.
        Assert.Equal(["loginMessage", "logos", "name", "shortName", "support", "timeZone"], org.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal(["email", "phone", "url"], org.GetProperty("support").EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal(["dark", "light"], org.GetProperty("logos").EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    private static object Identity(string name, string shortName = "", string message = "", string email = "", string phone = "", string url = "") =>
        new { name, shortName, loginMessage = message, supportEmail = email, supportPhone = phone, supportUrl = url };

    [Fact]
    public async Task ORG_02_03_06_the_Admin_sets_the_identity_read_without_sign_in_and_traced()
    {
        var admin = api.Client();
        var put = (object dto) => admin.PutAsJsonAsync("/api/admin/settings/organisation", dto);
        // Bounds and formats (ORG-03, ORG-06).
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
        // ORG-03: without a short name, the name.
        Assert.Equal("Mairie de Papeete", org.GetProperty("shortName").GetString());
        Assert.Equal("Comptes de la mairie seulement.", org.GetProperty("loginMessage").GetString());
        Assert.Equal("support@papeete.example", org.GetProperty("support").GetProperty("email").GetString());
        Assert.Equal("https://support.papeete.example", org.GetProperty("support").GetProperty("url").GetString());

        // A missing field stays unchanged: the "Time" card is saved without touching the identity.
        await Json(await put(Settings("Europe/Paris")));
        var settings = await Json(await admin.GetAsync("/api/admin/settings/organisation"));
        Assert.Equal("Mairie de Papeete", settings.GetProperty("name").GetString());
        Assert.Equal("+689 40 00 00 00", settings.GetProperty("support").GetProperty("phone").GetString());
        // An empty value clears; the set short name takes precedence over the name.
        await Json(await put(new { shortName = "Papeete", supportPhone = "" }));
        org = await Json(await api.AnonymousClient().GetAsync("/api/organisation"));
        Assert.Equal("Papeete", org.GetProperty("shortName").GetString());
        Assert.Equal("", org.GetProperty("support").GetProperty("phone").GetString());

        // ORG-01: each change is in the audit log.
        var audit = await Json(await admin.GetAsync("/api/admin/audit?type=setting&reference=Organisation"));
        Assert.Contains(audit.GetProperty("items").EnumerateArray(), e => e.GetProperty("field").GetString() == "name"
            && e.GetProperty("newValue").GetString() == "Mairie de Papeete");
        Assert.Contains(audit.GetProperty("items").EnumerateArray(), e => e.GetProperty("field").GetString() == "shortName"
            && e.GetProperty("newValue").GetString() == "Papeete");
    }

    /// <summary>PNG header (signature and IHDR chunk): the dimensions are read without decoding the image.</summary>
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

    /// <summary>Lossless WebP header (VP8L): width − 1 and height − 1 on 14 bits.</summary>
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
    public async Task ORG_05_a_PNG_or_WebP_logo_checked_on_its_content_served_without_type_sniffing()
    {
        var admin = api.Client();
        Task<HttpResponseMessage> Upload(string theme, byte[] bytes, string name = "logo.png", string type = "image/png") =>
            admin.PutAsync($"/api/admin/settings/organisation/logo?theme={theme}", Form(bytes, name, type));

        // Refused: an SVG renamed as .png, an image too small or too large, a file too heavy, an unknown theme.
        var svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>"u8.ToArray();
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("light", svg)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("light", Png(16, 16))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("light", Png(3000, 40))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("light", Png(64, 64, 513 * 1024))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("bleu", Png(64, 64))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager").PutAsync("/api/admin/settings/organisation/logo?theme=light",
            Form(Png(64, 64), "logo.png", "image/png"))).StatusCode);

        // Accepted: the type comes from the signature, not from the name or the announced type.
        var png = Png(256, 64);
        var logos = await Json(await Upload("light", png, "logo.webp", "image/webp"));
        var version = logos.GetProperty("light").GetString();
        Assert.False(string.IsNullOrEmpty(version));
        Assert.Equal(JsonValueKind.Null, logos.GetProperty("dark").ValueKind);
        Assert.Equal(version, (await Json(await api.AnonymousClient().GetAsync("/api/organisation"))).GetProperty("logos").GetProperty("light").GetString());

        var served = await api.AnonymousClient().GetAsync($"/api/organisation/logo?theme=light&v={version}");
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal("image/png", served.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", served.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("immutable", served.Headers.CacheControl!.ToString());
        Assert.Equal(png, await served.Content.ReadAsByteArrayAsync());

        // The dark theme: a lossless WebP.
        await Json(await Upload("dark", WebP(128, 128), "sombre.png", "image/png"));
        var dark = await api.AnonymousClient().GetAsync("/api/organisation/logo?theme=dark");
        Assert.Equal("image/webp", dark.Content.Headers.ContentType!.MediaType);
        Assert.Contains("no-cache", dark.Headers.CacheControl!.ToString());

        // Removal: no more logo, 404.
        logos = await Json(await admin.DeleteAsync("/api/admin/settings/organisation/logo?theme=dark"));
        Assert.Equal(JsonValueKind.Null, logos.GetProperty("dark").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await api.AnonymousClient().GetAsync("/api/organisation/logo?theme=dark")).StatusCode);

        // ORG-01: "replaced", "removed", never the content.
        await using var db = api.Database();
        var audit = await db.AuditEntries.Where(a => a.Reference == "Organisation" && (a.Field == "logoLight" || a.Field == "logoDark")).ToListAsync();
        Assert.Contains(audit, a => a.Field == "logoLight" && a.NewValue == "replaced");
        Assert.Contains(audit, a => a.Field == "logoDark" && a.NewValue == "removed");
        Assert.All(audit, a => Assert.True((a.NewValue ?? "").Length < 20));
    }

    [Fact]
    public async Task ORG_10_the_Admin_sets_a_known_IANA_time_zone_traced_in_the_log()
    {
        var admin = api.Client();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Mars/Olympus"))).StatusCode);
        // A Windows name is not an IANA name, even if the system can convert it.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Romance Standard Time"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Indian/Antananarivo", "7h30"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager").PutAsJsonAsync("/api/admin/settings/organisation", Settings("Indian/Antananarivo"))).StatusCode);

        var saved = await Json(await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Indian/Antananarivo")));
        Assert.Equal("Indian/Antananarivo", saved.GetProperty("timeZone").GetString());
        Assert.Equal("Indian/Antananarivo", (await Json(await api.AnonymousClient().GetAsync("/api/organisation"))).GetProperty("timeZone").GetString());
        // ORG-16: the default calendar is read by any signed-in user.
        var calendar = await Json(await api.Client("User", "lecteur.org").GetAsync("/api/organisation/calendar"));
        Assert.Equal("1,2,3,4,5", calendar.GetProperty("workingDays").GetString());
        Assert.Equal("2026-12-25", calendar.GetProperty("holidays").GetString());

        // ORG-01: the change is in the audit log.
        var audit = await Json(await admin.GetAsync("/api/admin/audit?type=setting"));
        Assert.Contains(audit.GetProperty("items").EnumerateArray(), e => e.GetProperty("reference").GetString() == "Organisation"
            && e.GetProperty("field").GetString() == "timeZone" && e.GetProperty("newValue").GetString() == "Indian/Antananarivo");

        // Health page: the time zone is found, the organisation's time is given.
        var health = await Json(await admin.GetAsync("/api/admin/health"));
        var component = health.GetProperty("components").EnumerateArray().Single(c => c.GetProperty("name").GetString() == "Organisation time");
        Assert.Equal("OK", component.GetProperty("state").GetString());
        Assert.Contains("Indian/Antananarivo", component.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ORG_12_in_Papeete_an_action_is_overdue_only_the_day_after_its_due_date_local_time()
    {
        // 7 December, 14:00 in Papeete: the UTC day is already the 8th, but for the organisation it is still the 7th.
        var clock = new FixedClock { Now = new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc) };
        await using var factory = At(clock);
        var admin = As(factory, "papeete.org", "Admin");
        await Json(await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Pacific/Tahiti")));

        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = "Coupures du lien de Papeete", description = "d", impact = "Medium", urgency = "Medium", category = "c", affectedService = "s", source = "Proactive",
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
        // Midnight in Papeete (10:00 UTC): the 8th starts, the action is overdue.
        clock.Now = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);
        Assert.True(await Overdue());
    }

    [Fact]
    public async Task ORG_11_in_Papeete_a_request_due_on_an_entered_day_is_overdue_only_the_next_day()
    {
        // The due date entered in the form is a day, stored at midnight UTC: 7 December runs until midnight in Papeete.
        var clock = new FixedClock { Now = new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc) };   // 7 December, 14:00 in Papeete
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
        clock.Now = new DateTime(2026, 12, 8, 9, 59, 0, DateTimeKind.Utc);   // 23:59 on the 7th in Papeete
        Assert.False(await Overdue());
        clock.Now = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);   // midnight on the 8th in Papeete
        Assert.True(await Overdue());
    }

    [Fact]
    public async Task ORG_13_the_log_export_gives_the_organisation_s_time_and_names_its_time_zone()
    {
        var admin = api.Client();
        await Json(await admin.PutAsJsonAsync("/api/admin/settings/organisation", Settings("Pacific/Noumea")));
        var entry = (await Json(await admin.GetAsync("/api/admin/audit?type=setting"))).GetProperty("items").EnumerateArray()
            .First(e => e.GetProperty("field").GetString() == "timeZone" && e.GetProperty("newValue").GetString() == "Pacific/Noumea");
        var at = entry.GetProperty("at").GetDateTime().ToUniversalTime();
        var local = TimeZoneInfo.ConvertTimeFromUtc(at, TimeZoneInfo.FindSystemTimeZoneById("Pacific/Noumea"));

        var res = await admin.GetAsync("/api/admin/audit/export?type=setting");
        Assert.True(res.IsSuccessStatusCode);
        var lines = (await res.Content.ReadAsStringAsync()).TrimStart('\uFEFF').Split("\r\n");
        Assert.StartsWith("Date (Pacific/Noumea);Author;", lines[0]);
        Assert.Contains(lines, l => l.StartsWith(local.ToString("dd/MM/yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture))
                                    && l.Contains(";timeZone;") && l.Contains(";Pacific/Noumea;"));
    }
}

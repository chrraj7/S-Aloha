using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Security incidents and regulatory notifications: INC-40 to INC-44, DRG-01 to DRG-13.</summary>
[Collection("api-pratiques")]
public class RegulatoryNotificationsTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Str(JsonElement e, string p) => e.GetProperty(p).GetString()!;
    private static async Task<string> Message(HttpResponseMessage res) => (await res.Content.ReadAsStringAsync());

    private static object Incident(string title, bool security = true, string status = "New") => new
    {
        title, description = "d", impact = "High", urgency = "High", category = "", affectedService = "", status, isSecurity = security
    };

    private HttpClient Manager => api.Client("Manager", "rssi.drg");
    private HttpClient User => api.Client("User", "agent.drg");

    private async Task<JsonElement> Qualify(HttpClient client, int incident, bool nis2, bool gdpr, DateTime? awareAt = null) =>
        await Json(await client.PostAsJsonAsync($"/api/incidents/{incident}/qualification", new
        {
            nis2Important = nis2, nis2Reason = nis2 ? null : "Pas d'impact significatif",
            personalDataBreach = gdpr, personalDataBreachReason = gdpr ? null : "Aucune donnée personnelle",
            awareAt
        }));

    private async Task<List<JsonElement>> DeclarationsOf(HttpClient client, int incident) =>
        (await Json(await client.GetAsync($"/api/regulatory-notifications?incident={incident}"))).EnumerateArray().ToList();

    private static object Update(JsonElement d, object changes)
    {
        var dto = JsonSerializer.Deserialize<Dictionary<string, object?>>(d.GetRawText())!;
        foreach (var p in changes.GetType().GetProperties()) dto[char.ToLowerInvariant(p.Name[0]) + p.Name[1..]] = p.GetValue(changes);
        return dto;
    }

    [Fact]
    public async Task INC_40_INC_41_INC_42_INC_44_qualification_by_a_manager_creates_the_notifications()
    {
        var incident = await Json(await User.PostAsJsonAsync("/api/incidents", Incident("Rançongiciel sur le serveur de fichiers")));
        Assert.True(incident.GetProperty("isSecurity").GetBoolean());   // INC-40: any role
        var id = Id(incident);
        // INC-41: awaiting qualification, the incident is in the managers' Urgent.
        var console = await Json(await Manager.GetAsync("/api/console"));
        Assert.Contains(console.GetProperty("management").GetProperty("regulatory").EnumerateArray(), r => Id(r) == id && Str(r, "status").StartsWith("To qualify"));

        Assert.Equal(HttpStatusCode.Forbidden, (await User.PostAsJsonAsync($"/api/incidents/{id}/qualification",
            new { nis2Important = true, personalDataBreach = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Manager.PostAsJsonAsync($"/api/incidents/{id}/qualification",
            new { nis2Important = false, personalDataBreach = true })).StatusCode);   // "no" without a reason
        var plain = await Json(await User.PostAsJsonAsync("/api/incidents", Incident("Imprimante en panne", security: false)));
        Assert.Equal(HttpStatusCode.BadRequest, (await Manager.PostAsJsonAsync($"/api/incidents/{Id(plain)}/qualification",
            new { nis2Important = true, personalDataBreach = true })).StatusCode);

        var result = await Qualify(Manager, id, nis2: true, gdpr: true);
        Assert.Equal(2, result.GetProperty("created").GetArrayLength());
        Assert.True(result.GetProperty("proposeMajor").GetBoolean());   // INC-44
        var declarations = await DeclarationsOf(User, id);
        Assert.Equal(new[] { "GDPR", "NIS 2" }, declarations.Select(d => Str(d, "regime")).Order());
        Assert.All(declarations, d => Assert.Equal(("To declare", Str(incident, "reference")), (Str(d, "status"), Str(d, "incidentReference"))));
        Assert.Equal(("ANSSI", "CNIL"), (Str(declarations.Single(d => Str(d, "regime") == "NIS 2"), "authority"),
            Str(declarations.Single(d => Str(d, "regime") == "GDPR"), "authority")));
        // DRG-01: the notification is linked to the incident.
        var links = (await Json(await User.GetAsync($"/api/links?type=incident&id={id}"))).EnumerateArray().Select(l => Str(l, "reference"));
        Assert.Contains(Str(declarations[0], "reference"), links);
        // Qualified: it stays so, and is no longer to be qualified.
        var after = await Json(await User.GetAsync($"/api/incidents/{id}"));
        Assert.Equal(HttpStatusCode.BadRequest, (await User.PutAsJsonAsync($"/api/incidents/{id}", Update(after, new { isSecurity = false }))).StatusCode);
        console = await Json(await Manager.GetAsync("/api/console"));
        Assert.DoesNotContain(console.GetProperty("management").GetProperty("regulatory").EnumerateArray(), r => Str(r, "type") == "incident" && Id(r) == id);
        // DRG-03: a single notification per regime; a requalification does not recreate one.
        Assert.Equal(HttpStatusCode.Conflict, (await Manager.PostAsJsonAsync("/api/regulatory-notifications",
            new { title = "NIS 2 bis", incidentId = id, regime = "NIS 2", perimeterId = incident.GetProperty("perimeterId").GetInt32() })).StatusCode);
        Assert.Empty((await Qualify(Manager, id, nis2: true, gdpr: true)).GetProperty("created").EnumerateArray());
    }

    [Fact]
    public async Task DRG_10_deadlines_in_calendar_hours()
    {
        var id = Id(await Json(await User.PostAsJsonAsync("/api/incidents", Incident("Compte administrateur compromis"))));
        var monday = new DateTime(2026, 10, 19, 8, 0, 0, DateTimeKind.Utc);   // Monday
        await Qualify(Manager, id, nis2: true, gdpr: true, awareAt: monday);
        var all = await DeclarationsOf(Manager, id);
        var nis2 = all.Single(d => Str(d, "regime") == "NIS 2");
        Assert.Equal(monday.AddDays(1), nis2.GetProperty("earlyWarningDueAt").GetDateTime());   // Tuesday, same time
        Assert.Equal(monday.AddDays(3), nis2.GetProperty("notificationDueAt").GetDateTime());   // Thursday
        Assert.Equal(monday.AddDays(3).AddMonths(1), nis2.GetProperty("finalReportDueAt").GetDateTime());
        var gdpr = all.Single(d => Str(d, "regime") == "GDPR");
        Assert.Equal((JsonValueKind.Null, monday.AddHours(72)), (gdpr.GetProperty("earlyWarningDueAt").ValueKind, gdpr.GetProperty("notificationDueAt").GetDateTime()));
        // Deadline passed: flagged on the record (DRG-11).
        Assert.True(nis2.GetProperty("steps")[0].GetProperty("late").GetBoolean());
        // English edition: the three legal steps carry their English name, final report included.
        Assert.Equal(["Early warning", "Notification", "Final report"], nis2.GetProperty("steps").EnumerateArray().Select(s => Str(s, "step")).ToArray());
    }

    [Fact]
    public async Task DRG_07_English_edition_the_sent_versions_take_the_English_name_of_their_step()
    {
        // EnglishNotificationSteps migration: a version frozen under the old names ("Alerte précoce", escaped by the
        // JSON serialiser, and "Rapport final") takes the English name; "Notification" does not change.
        var id = Id(await Json(await User.PostAsJsonAsync("/api/incidents", Incident("Versions figées sous les anciens noms"))));
        await Qualify(Manager, id, nis2: true, gdpr: false);
        var did = Id((await DeclarationsOf(Manager, id)).Single());
        var at = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        var earlier = JsonSerializer.Serialize(new[] { "Alerte précoce", "Notification", "Rapport final" }
            .Select(step => new SAloha.Api.Modules.RegulatoryNotifications.RegulatoryNotification.SentVersion(step, at, "Résumé", null, null)).ToList());
        Assert.Contains("Alerte pr\\u00E9coce", earlier);
        await using (var db = api.Database())
        {
            await db.RegulatoryNotifications.Where(x => x.Id == did).ExecuteUpdateAsync(s => s.SetProperty(x => x.SentVersions, earlier));
            foreach (var op in new SAloha.Api.Core.Data.Migrations.EnglishNotificationSteps().UpOperations
                .OfType<Microsoft.EntityFrameworkCore.Migrations.Operations.SqlOperation>())
                await db.Database.ExecuteSqlRawAsync(op.Sql);
        }
        var d = await Json(await Manager.GetAsync($"/api/regulatory-notifications/{did}"));
        Assert.Equal(["Early warning", "Notification", "Final report"], d.GetProperty("sentVersions").EnumerateArray().Select(v => Str(v, "step")).ToArray());
    }

    [Fact]
    public async Task DRG_05_DRG_06_DRG_07_NIS2_early_warning_then_notification_content_frozen()
    {
        var id = Id(await Json(await User.PostAsJsonAsync("/api/incidents", Incident("Exfiltration suspectée"))));
        var aware = DateTime.UtcNow.AddHours(-2);
        await Qualify(Manager, id, nis2: true, gdpr: false, awareAt: aware);
        var d = (await DeclarationsOf(Manager, id)).Single();
        var did = Id(d);
        // DRG-06: no notification without an early warning.
        Assert.Equal(HttpStatusCode.BadRequest, (await Manager.PutAsJsonAsync($"/api/regulatory-notifications/{did}",
            Update(d, new { status = "Notification sent", notificationSentAt = DateTime.UtcNow, summary = "s", impact = "i", measuresTaken = "m" }))).StatusCode);
        // DRG-07: any role completes the content; only a manager records a submission.
        d = await Json(await User.PutAsJsonAsync($"/api/regulatory-notifications/{did}",
            Update(d, new { summary = "Chiffrement des partages", suspectedMalicious = true, crossBorderImpact = false })));
        Assert.Equal(HttpStatusCode.BadRequest, (await User.PutAsJsonAsync($"/api/regulatory-notifications/{did}",
            Update(d, new { earlyWarningSentAt = DateTime.UtcNow }))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await User.PutAsJsonAsync($"/api/regulatory-notifications/{did}",
            Update(d, new { status = "Early warning sent" }))).StatusCode);
        // DRG-05: neither before becoming aware, nor in the future.
        Assert.Equal(HttpStatusCode.BadRequest, (await Manager.PutAsJsonAsync($"/api/regulatory-notifications/{did}",
            Update(d, new { status = "Early warning sent", earlyWarningSentAt = aware.AddHours(-1) }))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Manager.PutAsJsonAsync($"/api/regulatory-notifications/{did}",
            Update(d, new { status = "Early warning sent", earlyWarningSentAt = DateTime.UtcNow.AddHours(2) }))).StatusCode);
        var sent = DateTime.UtcNow.AddMinutes(-10);
        d = await Json(await Manager.PutAsJsonAsync($"/api/regulatory-notifications/{did}",
            Update(d, new { status = "Early warning sent", earlyWarningSentAt = sent, authorityCaseRef = "ANSSI-2026-042" })));
        var version = Assert.Single(d.GetProperty("sentVersions").EnumerateArray());
        Assert.Equal(("Early warning", "Chiffrement des partages"), (Str(version, "step"), Str(version, "summary")));
        Assert.Equal("Notification", Str(d, "nextStep"));
        // INC-43: the incident does not close as long as the notification is in progress.
        var incident = await Json(await Manager.GetAsync($"/api/incidents/{id}"));
        incident = await Json(await Manager.PutAsJsonAsync($"/api/incidents/{id}",
            Update(incident, new { status = "Resolved", resolution = "Restauré", resolutionCode = "Fix applied" })));
        var close = await Manager.PutAsJsonAsync($"/api/incidents/{id}", Update(incident, new { status = "Closed" }));
        Assert.Equal(HttpStatusCode.BadRequest, close.StatusCode);
        Assert.Contains(Str(d, "reference"), await Message(close));
    }

    [Fact]
    public async Task DRG_04_DRG_12_GDPR_late_with_a_reason_then_closed()
    {
        var id = Id(await Json(await User.PostAsJsonAsync("/api/incidents", Incident("Base clients exposée"))));
        await Qualify(Manager, id, nis2: false, gdpr: true, awareAt: DateTime.UtcNow.AddHours(-80));
        var d = (await DeclarationsOf(Manager, id)).Single();
        var content = new
        {
            summary = "Base exposée", impact = "Clients", measuresTaken = "Accès coupé",
            personalDataCategories = "Identité, coordonnées", dataSubjectsCount = 1200
        };
        d = await Json(await User.PutAsJsonAsync($"/api/regulatory-notifications/{Id(d)}", Update(d, content)));
        // DRG-12: after 72 h, the GDPR notification requires the reasons for the delay.
        var late = await Manager.PutAsJsonAsync($"/api/regulatory-notifications/{Id(d)}",
            Update(d, new { status = "Notification sent", notificationSentAt = DateTime.UtcNow }));
        Assert.Equal(HttpStatusCode.BadRequest, late.StatusCode);
        Assert.Contains("delay", await Message(late));
        d = await Json(await Manager.PutAsJsonAsync($"/api/regulatory-notifications/{Id(d)}",
            Update(d, new { status = "Notification sent", notificationSentAt = DateTime.UtcNow, lateReason = "Périmètre établi au 3e jour" })));
        Assert.True(d.GetProperty("steps")[0].GetProperty("late").GetBoolean());
        // REP-44, DRG-20: the late notification counts in the deadline compliance.
        var report = await Json(await Manager.GetAsync("/api/reports/dashboard/compliance"));
        var gdprStats = report.GetProperty("regulatory").EnumerateArray().Single(r => Str(r, "regime") == "GDPR");
        var notification = gdprStats.GetProperty("steps").EnumerateArray().Single(x => Str(x, "step") == "Notification");
        Assert.True(notification.GetProperty("sent").GetInt32() > notification.GetProperty("onTime").GetInt32());
        d = await Json(await Manager.PutAsJsonAsync($"/api/regulatory-notifications/{Id(d)}", Update(d, new { status = "Closed" })));
        // DRG-07: closed, the notification can no longer be edited — SOC-15 forbids it to a User (403),
        // DRG-07 to a manager (400).
        Assert.Equal(HttpStatusCode.Forbidden, (await User.PutAsJsonAsync($"/api/regulatory-notifications/{Id(d)}",
            Update(d, new { summary = "Other" }))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Manager.PutAsJsonAsync($"/api/regulatory-notifications/{Id(d)}",
            Update(d, new { summary = "Other" }))).StatusCode);

        // DRG-04: "not required" requires a reason.
        var other = Id(await Json(await User.PostAsJsonAsync("/api/incidents", Incident("Hameçonnage signalé"))));
        await Qualify(Manager, other, nis2: true, gdpr: false);
        var n = (await DeclarationsOf(Manager, other)).Single();
        Assert.Equal(HttpStatusCode.BadRequest, (await Manager.PutAsJsonAsync($"/api/regulatory-notifications/{Id(n)}",
            Update(n, new { status = "Not required" }))).StatusCode);
    }

    [Fact]
    public async Task DRG_11_DRG_13_close_deadline_in_urgent_and_notified()
    {
        var id = Id(await Json(await User.PostAsJsonAsync("/api/incidents", Incident("Intrusion sur le VPN"))));
        await Qualify(Manager, id, nis2: true, gdpr: false, awareAt: DateTime.UtcNow.AddHours(-19));   // warning due in 5 h
        var d = (await DeclarationsOf(Manager, id)).Single();
        var regulatory = (await Json(await Manager.GetAsync("/api/console"))).GetProperty("management").GetProperty("regulatory").EnumerateArray();
        Assert.Contains(regulatory, r => Str(r, "type") == "notification" && Id(r) == Id(d) && Str(r, "status").StartsWith("Early warning: 4 h"));

        await Json(await api.Client("Admin", "admin.drg").PostAsync("/api/notifications/run", null));
        await using var db = api.Database();
        var events = await db.Notifications.Where(n => n.TargetType == "notification" && n.TargetId == Id(d)).Select(n => n.Event).ToListAsync();
        Assert.True(events.Any(e => e.StartsWith("Early warning: deadline in less than 6 h")), string.Join(" | ", events));
        Assert.True(await db.Notifications.AnyAsync(n => n.TargetType == "notification" && n.TargetId == Id(d) && n.Event == "Regulatory notification created"));
    }
}

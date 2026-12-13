using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Email notifications (SOC-22): the user's choice, immediate sending or daily summary.</summary>
[Collection("api")]
public class MailNotificationsTests(ApiFixture api, FakeSmtpServer smtp) : IClassFixture<FakeSmtpServer>
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    private Task<HttpResponseMessage> Smtp(bool enabled) => api.Client("Admin", "admin.soc22").PutAsJsonAsync("/api/admin/settings/mail", new
    {
        enabled, host = "127.0.0.1", port = smtp.Port, security = "None", fromAddress = "itsm@corp.local", fromName = "S-Aloha", publicUrl = "https://itsm.corp.local/"
    });

    private async Task Run() => await Json(await api.Client("Admin", "admin.soc22").PostAsync("/api/notifications/run", null));
    private List<string> To(string address) => smtp.Messages.Where(m => m.Contains(address)).ToList();

    [Fact]
    public async Task SOC_22_immediate_emails_or_daily_summary_as_each_one_chooses()
    {
        var reader = api.Client("User", "lecteur.soc22", "GRP-SOC22");
        Assert.Equal(HttpStatusCode.BadRequest, (await reader.PutAsJsonAsync("/api/me/mail-preferences", new { mode = "Toujours", address = "a@b.c" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await reader.PutAsJsonAsync("/api/me/mail-preferences", new { mode = "Immediate" })).StatusCode);
        Assert.Equal("None", (await Json(await reader.GetAsync("/api/me/mail-preferences"))).GetProperty("mode").GetString());
        var saved = await Json(await reader.PutAsJsonAsync("/api/me/mail-preferences", new { mode = "Immediate", address = "lecteur.soc22@corp.local" }));
        Assert.Equal(("Immediate", "lecteur.soc22@corp.local"), (saved.GetProperty("mode").GetString(), saved.GetProperty("address").GetString()));

        await Json(await Smtp(true));
        try
        {
            // Assigned to them, then to their group: two notifications, sent at the next run.
            var m = api.Client("Manager", "chef.soc22");
            object Inc(string title, string type, string owner) => new { title, impact = "Low", urgency = "Low", ownerType = type, ownerId = owner, ownerDisplayName = owner };
            var mine = await Json(await m.PostAsJsonAsync("/api/incidents", Inc("Imprimante du 2e étage", "User", "lecteur.soc22")));
            await Json(await m.PostAsJsonAsync("/api/incidents", Inc("Scanner du 2e étage", "Group", "GRP-SOC22")));
            await Run();
            var mails = To("lecteur.soc22@corp.local");
            var mail = Assert.Single(mails);
            Assert.Contains(mine.GetProperty("reference").GetString()!, mail);
            Assert.Contains($"https://itsm.corp.local/incidents/{Id(mine)}", mail);
            Assert.Contains("Scanner du 2e", mail);
            await Run();
            Assert.Single(To("lecteur.soc22@corp.local"));   // nothing new: no second email

            // Daily summary: nothing before 24 h, then a summary.
            var daily = api.Client("User", "resume.soc22");
            await Json(await daily.PutAsJsonAsync("/api/me/mail-preferences", new { mode = "Daily digest", address = "resume.soc22@corp.local" }));
            await Json(await m.PostAsJsonAsync("/api/incidents", Inc("Badge refusé", "User", "resume.soc22")));
            await Run();
            Assert.Empty(To("resume.soc22@corp.local"));
            await using (var db = api.Database())
            {
                var p = await db.MailPreferences.SingleAsync(x => x.Username == "resume.soc22");
                p.SentUntil = DateTime.UtcNow.AddHours(-25);
                await db.SaveChangesAsync();
            }
            await Run();
            Assert.Contains("Badge refus", Assert.Single(To("resume.soc22@corp.local")));   // subject and accents MIME-encoded: we look for an ASCII part

            // "None": nothing more; the choice without an address is not kept.
            await Json(await reader.PutAsJsonAsync("/api/me/mail-preferences", new { mode = "None" }));
            await using var check = api.Database();
            Assert.False(await check.MailPreferences.AnyAsync(x => x.Username == "lecteur.soc22"));
        }
        finally { await Json(await Smtp(false)); }
    }
}

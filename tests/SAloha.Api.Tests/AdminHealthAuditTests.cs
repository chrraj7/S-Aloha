using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>Administration: health (ADM-20, ADM-21), global audit log and export (ADM-30, ADM-31).</summary>
[Collection("api")]
public class AdminHealthAuditTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    [Fact]
    public async Task ADM_20_health_lists_each_component_without_a_secret()
    {
        var health = await Json(await api.Client("Admin", "admin.adm20").GetAsync("/api/admin/health"));
        var components = health.GetProperty("components").EnumerateArray()
            .ToDictionary(c => c.GetProperty("name").GetString()!, c => c.GetProperty("state").GetString()!);
        Assert.Equal("OK", components["Database"]);
        // The directory of the test configuration does not exist: out of service, without making the page fail.
        Assert.Equal("Out of service", components["Directory"]);
        Assert.Equal("OK", components["Discovery vault"]);
        Assert.Contains("Dated notifications", components.Keys);
        Assert.Equal("Out of service", health.GetProperty("state").GetString());
        Assert.False(string.IsNullOrEmpty(health.GetProperty("version").GetString()));
        var raw = health.GetRawText();
        Assert.DoesNotContain("Password", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("cle-du-coffre", raw);

        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager", "chef.adm20").GetAsync("/api/admin/health")).StatusCode);
    }

    [Fact]
    public async Task ADM_30_ADM_31_global_log_filtered_paginated_and_exported()
    {
        var author = api.Client("User", "auteur.adm30");
        var created = await Json(await author.PostAsJsonAsync("/api/incidents", new
        {
            title = "Journal adm30", description = "d", impact = "Low", urgency = "Low", category = "Test", affectedService = "Test"
        }));
        var reference = created.GetProperty("reference").GetString()!;
        var admin = api.Client("Admin", "admin.adm30");

        var page = await Json(await admin.GetAsync("/api/admin/audit?author=auteur.adm30&type=incident"));
        Assert.True(page.GetProperty("total").GetInt32() >= 1);
        Assert.All(page.GetProperty("items").EnumerateArray(), i => Assert.Equal("incident", i.GetProperty("entityType").GetString()));
        Assert.Contains(page.GetProperty("items").EnumerateArray(), i => i.GetProperty("reference").GetString() == reference
            && i.GetProperty("action").GetString() == "Creation");
        Assert.Equal(0, (await Json(await admin.GetAsync("/api/admin/audit?author=auteur.adm30&type=change"))).GetProperty("total").GetInt32());
        // Past period: nothing.
        Assert.Equal(0, (await Json(await admin.GetAsync("/api/admin/audit?author=auteur.adm30&from=2020-01-01&to=2020-01-31"))).GetProperty("total").GetInt32());

        var export = await admin.GetAsync($"/api/admin/audit/export?reference={reference}");
        Assert.Equal("text/csv", export.Content.Headers.ContentType!.MediaType);
        var csv = await export.Content.ReadAsStringAsync();
        // ORG-13: the date is in the organisation's time, the header names its time zone.
        Assert.Matches(@"^Date \([A-Za-z_]+(/[A-Za-z_+\-]+)*\);Author;Type;Reference;Action", csv.TrimStart('﻿'));
        Assert.Contains(reference, csv);

        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager", "chef.adm30").GetAsync("/api/admin/audit")).StatusCode);
    }

    [Fact]
    public async Task ADM_31_a_value_starting_with_a_formula_sign_is_neutralised()
    {
        var author = api.Client("User", "auteur.adm31");
        var incident = new { description = "d", impact = "Low", urgency = "Low", category = "Test", affectedService = "Test" };
        var created = await Json(await author.PostAsJsonAsync("/api/incidents", new
        {
            title = "Formule adm31", incident.description, incident.impact, incident.urgency, incident.category, incident.affectedService
        }));
        await Json(await author.PutAsJsonAsync($"/api/incidents/{created.GetProperty("id").GetInt32()}", new
        {
            title = "=1+1", incident.description, incident.impact, incident.urgency, incident.category, incident.affectedService
        }));

        var csv = await (await api.Client("Admin", "admin.adm31")
            .GetAsync($"/api/admin/audit/export?reference={created.GetProperty("reference").GetString()}")).Content.ReadAsStringAsync();
        var line = csv.Split("\r\n").Single(l => l.Contains(";title;"));
        // Empty reason, then the origin of the change (OPT-08).
        Assert.EndsWith(";Formule adm31;'=1+1;;Manual", line);
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>Changes, MVP exit: actual dates (CHG-14), post-implementation review (CHG-15), linked CIs (CHG-16), separation of duties (CHG-21).</summary>
[Collection("api-pratiques")]
public class ChangeLifecycleTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task<string> Refused(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == HttpStatusCode.BadRequest, $"Attendu 400, reçu {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static readonly DateTime Slot = DateTime.UtcNow.Date.AddDays(60).AddHours(20);

    private static object Change(string type, string? status, DateTime? actualStart = null, DateTime? actualEnd = null,
        string? outcome = null, string? pir = null, string? ownerType = null, string? ownerId = null) => new
        {
            title = "CHG cycle", changeType = type, risk = "Medium", status, outcome, pirNotes = pir,
            ownerType, ownerId, ownerDisplayName = ownerId,
            plannedStart = Slot, plannedEnd = Slot.AddHours(2), implementationPlan = "Appliquer", backoutPlan = "Restaurer",
            actualStart, actualEnd
        };

    /// <summary>Normal or Emergency change taken up to Scheduled: requester, linked CI, authorised by another manager.</summary>
    private async Task<(HttpClient Requester, string Url)> Planned(string type, string tag, string? ownerType = null, string? ownerId = null)
    {
        var requester = api.Client("Manager", $"demandeur.{tag}");
        var c = await Json(await requester.PostAsJsonAsync("/api/changes", Change(type, null, ownerType: ownerType, ownerId: ownerId)));
        var url = $"/api/changes/{Id(c)}";
        await ChangeTestData.LinkCiAsync(requester, Id(c));
        await Json(await requester.PutAsJsonAsync(url, Change(type, "Assessed", ownerType: ownerType, ownerId: ownerId)));
        await Json(await api.Client("Manager", $"autorite.{tag}").PutAsJsonAsync(url, Change(type, "Authorised", ownerType: ownerType, ownerId: ownerId)));
        await Json(await requester.PutAsJsonAsync(url, Change(type, "Scheduled", ownerType: ownerType, ownerId: ownerId)));
        return (requester, url);
    }

    [Fact]
    public async Task CHG_16_a_normal_change_is_assessed_on_its_CIs()
    {
        var m = api.Client("Manager", "chg16.manager");
        var c = await Json(await m.PostAsJsonAsync("/api/changes", Change("Normal", null)));
        Assert.Contains("CI", await Refused(await m.PutAsJsonAsync($"/api/changes/{Id(c)}", Change("Normal", "Assessed"))));
        await ChangeTestData.LinkCiAsync(m, Id(c));
        await Json(await m.PutAsJsonAsync($"/api/changes/{Id(c)}", Change("Normal", "Assessed")));
    }

    [Fact]
    public async Task CHG_21_the_requester_does_not_authorise_their_own_change()
    {
        var m = api.Client("Manager", "chg21.manager");
        var c = await Json(await m.PostAsJsonAsync("/api/changes", Change("Normal", null)));
        var url = $"/api/changes/{Id(c)}";
        await ChangeTestData.LinkCiAsync(m, Id(c));
        await Json(await m.PutAsJsonAsync(url, Change("Normal", "Assessed")));
        Assert.Contains("cannot authorise it themselves", await Refused(await m.PutAsJsonAsync(url, Change("Normal", "Authorised"))));
        // The Admin, however, can (their request and their authorisation stay traced).
        var admin = api.Client("Admin", "chg21.admin");
        var own = await Json(await admin.PostAsJsonAsync("/api/changes", Change("Normal", null)));
        await ChangeTestData.LinkCiAsync(admin, Id(own));
        await Json(await admin.PutAsJsonAsync($"/api/changes/{Id(own)}", Change("Normal", "Assessed")));
        await Json(await admin.PutAsJsonAsync($"/api/changes/{Id(own)}", Change("Normal", "Authorised")));
    }

    [Fact]
    public async Task CHG_14_actual_dates_and_overrun()
    {
        var (r, url) = await Planned("Normal", "chg14");
        Assert.Contains("actual start", await Refused(await r.PutAsJsonAsync(url, Change("Normal", "Implemented"))));
        Assert.Contains("actual end comes before", await Refused(await r.PutAsJsonAsync(url, Change("Normal", "Implemented", Slot, Slot.AddHours(-1)))));
        await Json(await r.PutAsJsonAsync(url, Change("Normal", "Implemented", Slot)));
        Assert.Contains("actual end", await Refused(await r.PutAsJsonAsync(url, Change("Normal", "Closed", Slot, outcome: "Successful"))));
        // Finished one hour after the planned end: overrun flagged.
        var closed = await Json(await r.PutAsJsonAsync(url, Change("Normal", "Closed", Slot, Slot.AddHours(3), "Successful")));
        Assert.True(closed.GetProperty("overrun").GetBoolean());
        // In the register too.
        var listed = (await Json(await r.GetAsync("/api/changes"))).EnumerateArray().Single(c => Id(c) == Id(closed));
        Assert.True(listed.GetProperty("overrun").GetBoolean());
    }

    [Fact]
    public async Task CHG_15_post_implementation_review_of_an_emergency_or_failed_change()
    {
        var (r, url) = await Planned("Normal", "chg15");
        await Json(await r.PutAsJsonAsync(url, Change("Normal", "Implemented", Slot)));
        Assert.Contains("post-implementation review", await Refused(await r.PutAsJsonAsync(url, Change("Normal", "Closed", Slot, Slot.AddHours(1), "Failed"))));
        var closed = await Json(await r.PutAsJsonAsync(url, Change("Normal", "Closed", Slot, Slot.AddHours(1), "Failed", "Retour arrière appliqué ; test de charge manquant.")));
        Assert.False(closed.GetProperty("overrun").GetBoolean());

        var (u, urgent) = await Planned("Emergency", "chg15u");
        await Json(await u.PutAsJsonAsync(urgent, Change("Emergency", "Implemented", Slot)));
        Assert.Contains("post-implementation review", await Refused(await u.PutAsJsonAsync(urgent, Change("Emergency", "Closed", Slot, Slot.AddHours(1), "Successful"))));
    }

    [Fact]
    public async Task CHG_15_an_implemented_emergency_change_does_not_leave_Emergency_to_avoid_the_review()
    {
        object Body(string type, string status, DateTime? end = null, string? pir = null) =>
            Change(type, status, Slot, end, end is null ? null : "Successful", pir, "User", "resp.chg15t");
        var (_, url) = await Planned("Emergency", "chg15t", "User", "resp.chg15t");
        var owner = api.Client("User", "resp.chg15t");
        await Json(await owner.PutAsJsonAsync(url, Body("Emergency", "Implemented")));

        // In one submission: closing while calling it Normal, without a review, is refused.
        Assert.Contains("stays Emergency", await Refused(await owner.PutAsJsonAsync(url, Body("Normal", "Closed", Slot.AddHours(1)))));
        // In two submissions: the type alone does not change either.
        Assert.Contains("stays Emergency", await Refused(await owner.PutAsJsonAsync(url, Body("Normal", "Implemented"))));
        // A manager neither.
        Assert.Contains("stays Emergency", await Refused(await api.Client("Manager", "gest.chg15t").PutAsJsonAsync(url, Body("Normal", "Implemented"))));
        var kept = await Json(await owner.GetAsync(url));
        Assert.Equal(("Emergency", "Implemented"), (kept.GetProperty("changeType").GetString(), kept.GetProperty("status").GetString()));
        // Control: still Emergency, the review is required, then the closure goes through with it.
        Assert.Contains("post-implementation review", await Refused(await owner.PutAsJsonAsync(url, Body("Emergency", "Closed", Slot.AddHours(1)))));
        await Json(await owner.PutAsJsonAsync(url, Body("Emergency", "Closed", Slot.AddHours(1), "Correctif d'urgence appliqué ; supervision à renforcer.")));
    }

    [Fact]
    public async Task CHG_14_only_the_owner_and_a_manager_implement_and_close()
    {
        object Body(string status, string? ownerId = "resp.chg259", string ownerType = "User", DateTime? end = null) =>
            Change("Normal", status, Slot, end, end is null ? null : "Successful", ownerType: ownerType, ownerId: ownerId);
        var (_, url) = await Planned("Normal", "chg259", "User", "resp.chg259");
        var tiers = api.Client("User", "tiers.chg259");
        var owner = api.Client("User", "resp.chg259");

        // A third-party User does not implement (§ 4: Owner, Manager), even by designating themselves in the same submission.
        Assert.Contains("change owner", await Refused(await tiers.PutAsJsonAsync(url, Body("Implemented"))));
        Assert.Contains("change owner", await Refused(await tiers.PutAsJsonAsync(url, Body("Implemented", "tiers.chg259"))));
        Assert.Equal("Scheduled", (await Json(await owner.GetAsync(url))).GetProperty("status").GetString());
        // The owner does.
        await Json(await owner.PutAsJsonAsync(url, Body("Implemented")));
        // Nor the closure by a third party.
        Assert.Contains("change owner", await Refused(await tiers.PutAsJsonAsync(url, Body("Closed", end: Slot.AddHours(1)))));
        Assert.Equal("Closed", (await Json(await owner.PutAsJsonAsync(url, Body("Closed", end: Slot.AddHours(1))))).GetProperty("status").GetString());

        // Owner of the group type: a member of the group implements.
        var (_, grp) = await Planned("Normal", "chg259g", "Group", "GRP-CHG259");
        await Json(await api.Client("User", "membre.chg259", "GRP-CHG259").PutAsJsonAsync(grp, Body("Implemented", "GRP-CHG259", "Group")));

        // A manager of the perimeter, who is not the owner, does.
        var (_, m) = await Planned("Normal", "chg259m", "User", "resp.chg259");
        await Json(await api.Client("Manager", "gest.chg259").PutAsJsonAsync(m, Body("Implemented")));
    }
}

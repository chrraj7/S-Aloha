using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>
/// Reassignment of a committed record (CHG-07, REQ-25, CSI-11): only the owner from
/// before the submission, a member of the owner group or a manager changes its owner.
/// </summary>
[Collection("api")]
public class OwnerReassignmentTests(ApiFixture api)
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
    private static string? Str(JsonElement e, string p) => e.GetProperty(p).GetString();
    private static readonly DateTime Slot = DateTime.UtcNow.Date.AddDays(75).AddHours(20);

    /// <summary>
    /// The shared scenario: the third party does not designate themselves (nor remove the owner), the
    /// current owner and a manager reassign, and the third party who became owner acts.
    /// </summary>
    private async Task Reassignment(string url, Func<string?, string, string?, object> body, string status, string next,
        string owner, string tiers, string message)
    {
        var third = api.Client("User", tiers);
        // The detour in two submissions: designating oneself without changing the status, then moving on.
        Assert.Contains(message, await Refused(await third.PutAsJsonAsync(url, body(status, "User", tiers))));
        Assert.Contains(message, await Refused(await third.PutAsJsonAsync(url, body(status, "Group", "GRP-TIERS"))));
        Assert.Contains(message, await Refused(await third.PutAsJsonAsync(url, body(status, "User", null))));
        var kept = await Json(await third.GetAsync(url));
        Assert.Equal((owner, status), (Str(kept, "ownerId"), Str(kept, "status")));
        // The third party still edits the record without touching the owner (the case of the account does not matter).
        await Json(await third.PutAsJsonAsync(url, body(status, "User", owner.ToUpperInvariant())));
        // The current owner hands over; the new owner then makes the transition.
        Assert.Equal(tiers, Str(await Json(await api.Client("User", owner).PutAsJsonAsync(url, body(status, "User", tiers))), "ownerId"));
        Assert.Contains(message, await Refused(await api.Client("User", owner).PutAsJsonAsync(url, body(status, "User", owner))));
        // A manager of the perimeter reassigns too.
        Assert.Equal(owner, Str(await Json(await api.Client("Manager", $"gest.{tiers}").PutAsJsonAsync(url, body(status, "User", owner))), "ownerId"));
        Assert.Equal(next, Str(await Json(await api.Client("User", owner).PutAsJsonAsync(url, body(next, "User", owner))), "status"));
    }

    [Fact]
    public async Task CHG_07_an_authorised_change_is_reassigned_only_by_its_owner_or_a_manager()
    {
        object Body(string? status, string ownerType, string? ownerId) => new
        {
            title = "CHG réaffectation", changeType = "Normal", risk = "Medium", status, ownerType, ownerId, ownerDisplayName = ownerId,
            plannedStart = Slot, plannedEnd = Slot.AddHours(2), implementationPlan = "Appliquer", backoutPlan = "Restaurer",
            actualStart = status == "Implemented" ? Slot : (DateTime?)null
        };
        var requester = api.Client("Manager", "demandeur.chg269");
        var c = await Json(await requester.PostAsJsonAsync("/api/changes", Body(null, "User", "resp.chg269")));
        var url = $"/api/changes/{Id(c)}";
        await ChangeTestData.LinkCiAsync(requester, Id(c));
        await Json(await requester.PutAsJsonAsync(url, Body("Assessed", "User", "resp.chg269")));
        // Before authorisation, the owner can be changed freely.
        await Json(await api.Client("User", "tiers.chg269").PutAsJsonAsync(url, Body("Assessed", "User", "tiers.chg269")));
        await Json(await api.Client("User", "tiers.chg269").PutAsJsonAsync(url, Body("Assessed", "User", "resp.chg269")));
        await Json(await api.Client("Manager", "autorite.chg269").PutAsJsonAsync(url, Body("Authorised", "User", "resp.chg269")));
        await Json(await requester.PutAsJsonAsync(url, Body("Scheduled", "User", "resp.chg269")));

        await Reassignment(url, Body, "Scheduled", "Implemented", "resp.chg269", "tiers.chg269", "reassigns it");
    }

    [Fact]
    public async Task REQ_25_a_request_in_progress_is_reassigned_only_by_its_owner_or_a_manager()
    {
        object Body(string? status, string ownerType, string? ownerId) => new
        {
            title = "Accès à l'outil de paie", requestedItem = "Accès applicatif", status, ownerType, ownerId, ownerDisplayName = ownerId
        };
        var manager = api.Client("Manager", "req269.manager");
        var r = await Json(await api.Client("User", "req269.demandeur").PostAsJsonAsync("/api/requests", Body("Submitted", "User", "tech.req269")));
        var url = $"/api/requests/{Id(r)}";
        await Json(await manager.PutAsJsonAsync(url, Body("Approved", "User", "tech.req269")));
        // Before fulfilment, the owner can be changed freely.
        await Json(await api.Client("User", "tiers.req269").PutAsJsonAsync(url, Body("Approved", "User", "tiers.req269")));
        await Json(await api.Client("User", "tiers.req269").PutAsJsonAsync(url, Body("In progress", "User", "tech.req269")));

        await Reassignment(url, Body, "In progress", "Fulfilled", "tech.req269", "tiers.req269", "reassigns it");
    }

    [Fact]
    public async Task CSI_11_a_validated_improvement_changes_owner_only_through_its_owner_or_a_manager()
    {
        object Body(string? status, string ownerType, string? ownerId) => new
        {
            title = "Supervision des sauvegardes", step = 2, priority = "Medium", status, benefit = "b", baseline = "5 j", target = "2 j",
            value = 2, effort = 2, ownerType, ownerId, ownerDisplayName = ownerId
        };
        var manager = api.Client("Manager", "csi269.manager");
        var a = await Json(await manager.PostAsJsonAsync("/api/improvements", Body("Proposed", "User", "porteur.csi269")));
        var url = $"/api/improvements/{Id(a)}";
        // Proposed: the owner can be changed freely.
        await Json(await api.Client("User", "tiers.csi269").PutAsJsonAsync(url, Body("Proposed", "User", "tiers.csi269")));
        await Json(await manager.PutAsJsonAsync(url, Body("Validated", "User", "porteur.csi269")));

        await Reassignment(url, Body, "Validated", "In progress", "porteur.csi269", "tiers.csi269", "changes its owner");

        // Member of the owner group: they reassign.
        var g = await Json(await manager.PostAsJsonAsync("/api/improvements", Body("Proposed", "Group", "GRP-CSI269")));
        var gurl = $"/api/improvements/{Id(g)}";
        await Json(await manager.PutAsJsonAsync(gurl, Body("Validated", "Group", "GRP-CSI269")));
        Assert.Contains("changes its owner", await Refused(await api.Client("User", "tiers.csi269").PutAsJsonAsync(gurl, Body("Validated", "User", "tiers.csi269"))));
        await Json(await api.Client("User", "membre.csi269", "GRP-CSI269").PutAsJsonAsync(gurl, Body("Validated", "User", "tiers.csi269")));

        // Without an owner: a User does not designate themselves (neither alone, nor by committing in the same submission), they
        // still edit the rest of the record; a manager makes the first designation.
        var free = await Json(await manager.PostAsJsonAsync("/api/improvements", Body("Proposed", "User", null)));
        var furl = $"/api/improvements/{Id(free)}";
        await Json(await manager.PutAsJsonAsync(furl, Body("Validated", "User", null)));
        var third = api.Client("User", "tiers.csi269");
        Assert.Contains("a manager appoints one", await Refused(await third.PutAsJsonAsync(furl, Body("Validated", "User", "tiers.csi269"))));
        Assert.Contains("Only the improvement owner", await Refused(await third.PutAsJsonAsync(furl, Body("In progress", "User", "tiers.csi269"))));
        Assert.Contains("a manager appoints one", await Refused(await third.PutAsJsonAsync(furl, Body("Validated", "Group", "GRP-TIERS"))));
        await Json(await third.PutAsJsonAsync(furl, Body("Validated", "User", null)));
        Assert.Equal(JsonValueKind.Null, (await Json(await third.GetAsync(furl))).GetProperty("ownerId").ValueKind);
        Assert.Equal("tiers.csi269", Str(await Json(await manager.PutAsJsonAsync(furl, Body("Validated", "User", "tiers.csi269"))), "ownerId"));
        Assert.Equal("In progress", Str(await Json(await third.PutAsJsonAsync(furl, Body("In progress", "User", "tiers.csi269"))), "status"));
    }

    [Fact]
    public async Task CHG_07_an_authorised_change_without_an_owner_is_assigned_by_a_manager()
    {
        object Body(string? status, string? ownerId) => new
        {
            title = "CHG sans responsable", changeType = "Normal", risk = "Medium", status,
            ownerType = ownerId is null ? null : "User", ownerId, ownerDisplayName = ownerId,
            plannedStart = Slot, plannedEnd = Slot.AddHours(2), implementationPlan = "Appliquer", backoutPlan = "Restaurer",
            actualStart = status == "Implemented" ? Slot : (DateTime?)null
        };
        var requester = api.Client("Manager", "demandeur.chg269s");
        var c = await Json(await requester.PostAsJsonAsync("/api/changes", Body(null, null)));
        var url = $"/api/changes/{Id(c)}";
        await ChangeTestData.LinkCiAsync(requester, Id(c));
        await Json(await requester.PutAsJsonAsync(url, Body("Assessed", null)));
        await Json(await api.Client("Manager", "autorite.chg269s").PutAsJsonAsync(url, Body("Authorised", null)));
        await Json(await requester.PutAsJsonAsync(url, Body("Scheduled", null)));

        // The detour on a change without an owner: designating oneself, then implementing.
        var third = api.Client("User", "tiers.chg269s");
        Assert.Contains("a manager appoints one", await Refused(await third.PutAsJsonAsync(url, Body("Scheduled", "tiers.chg269s"))));
        var kept = await Json(await third.GetAsync(url));
        Assert.Equal(("Scheduled", JsonValueKind.Null), (Str(kept, "status"), kept.GetProperty("ownerId").ValueKind));
        // A manager assigns it; the designated owner then implements.
        await Json(await requester.PutAsJsonAsync(url, Body("Scheduled", "tiers.chg269s")));
        Assert.Equal("Implemented", Str(await Json(await third.PutAsJsonAsync(url, Body("Implemented", "tiers.chg269s"))), "status"));
    }
}

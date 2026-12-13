using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>
/// Request edited after approval (decision of 2026-11-09, #257): back to Submitted
/// (REQ-04), Fulfilled request frozen, beneficiary changed by the requester or a manager.
/// </summary>
[Collection("api-pratiques")]
public class RequestReworkTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string? Str(JsonElement e, string p) => e.GetProperty(p).GetString();

    private static object Request(string item, string? status = null, string? requestedFor = null, string? contestReason = null) => new
    {
        title = "Matériel", requestedItem = item, status, requestedFor, requestedForDisplayName = requestedFor,
        ownerType = "User", ownerId = "tech.req04r", ownerDisplayName = "Tech", contestReason
    };

    private HttpClient Manager => api.Client("Manager", "chef.req04r");

    private async Task<string> Approved(HttpClient requester, string item = "Souris")
    {
        var r = await Json(await requester.PostAsJsonAsync("/api/requests", Request(item)));
        var url = $"/api/requests/{Id(r)}";
        await Json(await Manager.PutAsJsonAsync(url, Request(item, "Approved")));
        return url;
    }

    [Fact]
    public async Task REQ_04_item_changed_after_approval_brings_the_request_back_to_submitted()
    {
        var requester = api.Client("User", "demandeur.req04r");
        // Approved: changing the item clears the approval.
        var url = await Approved(requester);
        var back = await Json(await requester.PutAsJsonAsync(url, Request("Serveur de calcul GPU", "In progress")));
        Assert.Equal("Submitted", Str(back, "status"));
        Assert.Equal(JsonValueKind.Null, back.GetProperty("approvedBy").ValueKind);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PutAsJsonAsync(url, Request("Serveur de calcul GPU", "In progress"))).StatusCode);
        // Control: the title alone does not touch the approval.
        var other = await Approved(requester);
        var kept = await Json(await requester.PutAsJsonAsync(other, new
        {
            title = "Matériel (précisé)", requestedItem = "Souris", ownerType = "User", ownerId = "tech.req04r", ownerDisplayName = "Tech"
        }));
        Assert.Equal("Approved", Str(kept, "status"));
        // In progress: same return, including by a manager.
        await Json(await requester.PutAsJsonAsync(other, Request("Souris", "In progress")));
        Assert.Equal("Submitted", Str(await Json(await Manager.PutAsJsonAsync(other, Request("Clavier", "In progress"))), "status"));
    }

    [Fact]
    public async Task REQ_10_the_beneficiary_changes_only_through_the_requester_or_a_manager()
    {
        var requester = api.Client("User", "demandeur.req10r");
        var url = await Approved(requester);
        var tiers = api.Client("User", "tiers.req10r");
        var refused = await tiers.PutAsJsonAsync(url, Request("Souris", requestedFor: "tiers.req10r"));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("beneficiary", await refused.Content.ReadAsStringAsync());
        // The requester changes it: the request goes back to approval.
        var moved = await Json(await requester.PutAsJsonAsync(url, Request("Souris", requestedFor: "collegue.req10r")));
        Assert.Equal(("collegue.req10r", "Submitted"), (Str(moved, "requestedFor"), Str(moved, "status")));
    }

    [Fact]
    public async Task Fulfilled_request_item_and_beneficiary_frozen()
    {
        var requester = api.Client("User", "demandeur.satr");
        var url = await Approved(requester);
        await Json(await Manager.PutAsJsonAsync(url, Request("Souris", "In progress")));
        await Json(await Manager.PutAsJsonAsync(url, Request("Souris", "Fulfilled")));
        // The detour from the issue: a third party makes themselves beneficiary to dispute.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await api.Client("User", "tiers.satr").PutAsJsonAsync(url, Request("Souris", requestedFor: "tiers.satr"))).StatusCode);
        // Neither the requester nor a manager change the item of a fulfilled request.
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PutAsJsonAsync(url, Request("Clavier"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Manager.PutAsJsonAsync(url, Request("Souris", requestedFor: "collegue.satr"))).StatusCode);
        // The dispute, without changing anything else, stays possible (REQ-10).
        var contested = await Json(await requester.PutAsJsonAsync(url, Request("Souris", "In progress", contestReason: "Souris sans fil attendue")));
        Assert.Equal("In progress", Str(contested, "status"));
    }

    /// <summary>
    /// Body of the record: the form fields and <c>serviceId</c>, never <c>affectedService</c>.
    /// </summary>
    private static object Form(string? status = null, string? contestReason = null, int? serviceId = null) => new
    {
        title = "Matériel", requestedItem = "Souris", status, serviceId,
        ownerType = "User", ownerId = "tech.req04r", ownerDisplayName = "Tech", contestReason
    };

    [Fact]
    public async Task REQ_04_the_record_saved_without_touching_anything_keeps_a_service_outside_the_catalogue()
    {
        const string label = "Outil maison hors catalogue";
        var requester = api.Client("User", "demandeur.req04s");
        var r = await Json(await requester.PostAsJsonAsync("/api/requests", new { title = "Matériel", requestedItem = "Souris", affectedService = label }));
        var url = $"/api/requests/{Id(r)}";
        await Json(await Manager.PutAsJsonAsync(url, Form("Approved")));
        // The record opened then saved as is: neither service cleared nor approval lost.
        var saved = await Json(await requester.PutAsJsonAsync(url, Form()));
        Assert.Equal((label, "Approved"), (Str(saved, "affectedService"), Str(saved, "status")));
        await Json(await Manager.PutAsJsonAsync(url, Form("In progress")));
        await Json(await Manager.PutAsJsonAsync(url, Form("Fulfilled")));
        // REQ-10: the dispute through the record stays possible.
        var contested = await Json(await requester.PutAsJsonAsync(url, Form("In progress", "Souris sans fil attendue")));
        Assert.Equal((label, "In progress"), (Str(contested, "affectedService"), Str(contested, "status")));
        // Neighbouring case: an empty label sent on purpose removes the service, and it is a change (REQ-04).
        var cleared = await Json(await requester.PutAsJsonAsync(url, new
        {
            title = "Matériel", requestedItem = "Souris", affectedService = "", ownerType = "User", ownerId = "tech.req04r", ownerDisplayName = "Tech"
        }));
        Assert.Equal(("", "Submitted"), (Str(cleared, "affectedService"), Str(cleared, "status")));
    }

    [Fact]
    public async Task REQ_04_the_record_still_removes_a_service_from_the_catalogue()
    {
        var svc = await Json(await api.Client().PostAsJsonAsync("/api/services", new
        {
            title = "Workstation req04s", status = "In service", criticality = "Medium", ownerType = "User", ownerId = "o", ownerDisplayName = "O"
        }));
        var requester = api.Client("User", "demandeur.req04t");
        var r = await Json(await requester.PostAsJsonAsync("/api/requests", Form(serviceId: Id(svc))));
        Assert.Equal("Workstation req04s", Str(r, "affectedService"));
        // "No service" chosen in the record: the label copied from the catalogue does not attach it again.
        var removed = await Json(await requester.PutAsJsonAsync($"/api/requests/{Id(r)}", Form()));
        Assert.Equal(JsonValueKind.Null, removed.GetProperty("serviceId").ValueKind);
        Assert.Equal("", Str(removed, "affectedService"));
    }
}

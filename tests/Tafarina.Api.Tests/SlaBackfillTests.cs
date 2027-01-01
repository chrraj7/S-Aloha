using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Modules.IncidentManagement;

namespace Tafarina.Api.Tests;

/// <summary>
/// #961 : le rattrapage des échéances SLA du démarrage (INC-21, SLM-13) ne reprend pas à chaque démarrage les
/// incidents d'un service sans SLA, et ne compte que les échéances qu'il pose.
/// </summary>
[Collection("api")]
public class SlaBackfillTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    private static async Task<JsonElement> Service(HttpClient m, string title) => await Json(await m.PostAsJsonAsync("/api/services", new
    {
        title, criticality = "Moyenne", status = "En service", ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
    }));

    private static async Task<int> Incident(HttpClient m, string title, string service) => Id(await Json(await m.PostAsJsonAsync("/api/incidents", new
    {
        title, description = "d", impact = "Moyen", urgency = "Moyenne", affectedService = service,
        ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
    })));

    [Fact]
    public async Task INC_21_le_rattrapage_ne_reprend_pas_les_incidents_sans_SLA_et_compte_les_echeances_posees()
    {
        var m = api.Client("Manager");
        var tag = Guid.NewGuid().ToString("N")[..6];
        await Service(m, $"Sans SLA {tag}");
        var covered = await Service(m, $"Avec SLA {tag}");
        object Sla(string? status) => new
        {
            title = $"SLA {tag}", serviceId = Id(covered), customer = "RH", status, validFrom = DateTime.UtcNow.Date.AddDays(-1),
            resolutionHoursP1 = 4, resolutionHoursP2 = 8, resolutionHoursP3 = 24, resolutionHoursP4 = 72
        };
        var sla = await Json(await m.PostAsJsonAsync("/api/agreements", Sla(null)));
        await Json(await m.PutAsJsonAsync($"/api/agreements/{Id(sla)}", Sla("En vigueur")));
        var bare = await Incident(m, $"Hors SLA {tag}", $"Sans SLA {tag}");
        var late = await Incident(m, $"Sous SLA {tag}", $"Avec SLA {tag}");

        // L'échéance de l'incident sous SLA est effacée, comme pour un incident antérieur à INC-21.
        await using (var db = api.Database())
            await db.Incidents.Where(i => i.Id == late).ExecuteUpdateAsync(s => s.SetProperty(i => i.ResolutionDueAt, (DateTime?)null));

        await using (var db = api.Database())
            Assert.True(await IncidentSla.BackfillAsync(db) >= 1);
        await using (var db = api.Database())
        {
            Assert.NotNull((await db.Incidents.AsNoTracking().SingleAsync(i => i.Id == late)).ResolutionDueAt);
            Assert.Null((await db.Incidents.AsNoTracking().SingleAsync(i => i.Id == bare)).ResolutionDueAt);
            // Démarrage suivant : plus rien à poser, rien d'annoncé. Avant #961, l'incident hors SLA revenait chaque fois.
            Assert.Equal(0, await IncidentSla.BackfillAsync(db));
        }
    }

    [Fact]
    public async Task INC_21_le_rattrapage_lit_les_SLA_une_fois_pour_tous_les_incidents()
    {
        // #961 : chaque échéance relisait le fuseau, les SLA du service et le service, deux fois par incident.
        var m = api.Client("Manager");
        var tag = Guid.NewGuid().ToString("N")[..6];
        var covered = await Service(m, $"Lot SLA {tag}");
        object Sla(string? status) => new
        {
            title = $"SLA lot {tag}", serviceId = Id(covered), customer = "RH", status, validFrom = DateTime.UtcNow.Date.AddDays(-1),
            resolutionHoursP1 = 4, resolutionHoursP2 = 8, resolutionHoursP3 = 24, resolutionHoursP4 = 72,
            responseHoursP1 = 1, responseHoursP2 = 2, responseHoursP3 = 4, responseHoursP4 = 8
        };
        var sla = await Json(await m.PostAsJsonAsync("/api/agreements", Sla(null)));
        await Json(await m.PutAsJsonAsync($"/api/agreements/{Id(sla)}", Sla("En vigueur")));
        var ids = new List<int> { await Incident(m, $"Lot {tag} 00", $"Lot SLA {tag}") };
        async Task<Dictionary<int, (DateTime?, DateTime?)>> Erase()
        {
            await using var db = api.Database();
            var due = await db.Incidents.AsNoTracking().Where(i => ids.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id, i => (i.ResolutionDueAt, i.ResponseDueAt));
            await db.Incidents.Where(i => ids.Contains(i.Id)).ExecuteUpdateAsync(s => s
                .SetProperty(i => i.ResolutionDueAt, (DateTime?)null).SetProperty(i => i.ResponseDueAt, (DateTime?)null));
            return due;
        }
        async Task<int> Backfill(ResilienceTests.SqlCounter sql)
        {
            await using var db = api.Database();
            sql.Take();
            await IncidentSla.BackfillAsync(db);
            return sql.Take();
        }

        using var sql = new ResilienceTests.SqlCounter(api);
        await Erase();
        var before = await Backfill(sql);
        for (var i = 1; i <= 20; i++) ids.Add(await Incident(m, $"Lot {tag} {i:00}", $"Lot SLA {tag}"));
        var declared = await Erase();
        var after = await Backfill(sql);
        Assert.True(after - before < 20, $"{before} commandes SQL pour un incident, {after} pour vingt et un : les SLA sont relus par incident.");

        // Mêmes échéances que celles posées à la déclaration.
        await using var check = api.Database();
        var rebuilt = await check.Incidents.AsNoTracking().Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => (i.ResolutionDueAt, i.ResponseDueAt));
        Assert.All(ids.Skip(1), id => Assert.Equal(declared[id], rebuilt[id]));
        Assert.All(rebuilt.Values, d => { Assert.NotNull(d.ResolutionDueAt); Assert.NotNull(d.ResponseDueAt); });
    }
}

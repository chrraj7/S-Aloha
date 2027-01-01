using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Tafarina.Api.Tests;

/// <summary>Tableau de bord du reporting (REP-xx) et indicateurs d'incident qui l'alimentent (INC-21, INC-23, INC-27).</summary>
[Collection("api")]
public class DashboardTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }
    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    // Service propre au test : la base est partagée, le filtre de service isole les comptes.
    private readonly string _svc = $"Paie {Guid.NewGuid():N}"[..14];

    private object Incident(string title, string? status = null, bool major = false, DateTime? occurredAt = null) => new
    {
        title, description = "d", status, impact = "Élevé", urgency = "Moyenne", category = "Réseau",
        affectedService = _svc, isMajor = major, occurredAt,
        resolution = status is "Résolu" ? "Redémarrage" : null, resolutionCode = status is "Résolu" ? "Correctif appliqué" : null,
        ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
    };

    private async Task ServiceWithSla(HttpClient m)
    {
        var svc = await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = _svc, criticality = "Élevée", status = "En service",
            ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
        }));
        object Sla(string? status) => new
        {
            title = "SLA paie", serviceId = Id(svc), customer = "RH", status, validFrom = DateTime.UtcNow.Date.AddDays(-1),
            resolutionHoursP1 = 4, resolutionHoursP2 = 8, resolutionHoursP3 = 24, resolutionHoursP4 = 72
        };
        var sla = await Json(await m.PostAsJsonAsync("/api/agreements", Sla(null)));
        await Json(await m.PutAsJsonAsync($"/api/agreements/{Id(sla)}", Sla("En vigueur")));
    }

    [Fact]
    public async Task INC_21_echeance_de_resolution_tiree_du_SLA_du_service()
    {
        var m = api.Client("Manager");
        await ServiceWithSla(m);
        var inc = await Json(await m.PostAsJsonAsync("/api/incidents", Incident("Paie lente")));
        var hours = new Dictionary<string, int> { ["P1"] = 4, ["P2"] = 8, ["P3"] = 24, ["P4"] = 72 }[inc.GetProperty("priority").GetString()!];
        var due = inc.GetProperty("resolutionDueAt").GetDateTime() - inc.GetProperty("createdAt").GetDateTime();
        Assert.Equal(hours, due.TotalHours, 3);

        // Sans SLA pour le service : pas d'échéance.
        var other = await Json(await m.PostAsJsonAsync("/api/incidents", new
        {
            title = "Hors SLA", impact = "Faible", urgency = "Faible", affectedService = "Service sans SLA", isMajor = false
        }));
        Assert.Equal(JsonValueKind.Null, other.GetProperty("resolutionDueAt").ValueKind);
    }

    [Fact]
    public async Task REP_14_un_service_renomme_garde_ses_incidents_sous_son_nom_courant()
    {
        // #938 : avant la correction, le tableau de bord groupait sur le nom recopié dans l'incident ;
        // renommé, le service comptait deux lignes, et le filtre sur le nouveau nom perdait les anciens incidents.
        var m = api.Client("Manager");
        var renamed = $"{_svc} bis";
        var svc = await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = _svc, criticality = "Élevée", status = "En service",
            ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
        }));
        await Json(await m.PostAsJsonAsync("/api/incidents", Incident("Bulletins bloqués")));
        await Json(await m.PutAsJsonAsync($"/api/services/{Id(svc)}", new
        {
            title = renamed, criticality = "Élevée", status = "En service",
            ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
        }));
        var after = await Json(await m.PostAsJsonAsync("/api/incidents", new
        {
            title = "Virements en attente", description = "d", impact = "Élevé", urgency = "Moyenne", category = "Réseau",
            affectedService = renamed, ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
        }));
        Assert.Equal(Id(svc), after.GetProperty("serviceId").GetInt32());

        var tab = await Json(await m.GetAsync($"/api/reports/dashboard/incidents?service={Uri.EscapeDataString(renamed)}"));
        var line = Assert.Single(tab.GetProperty("byService").EnumerateArray());
        Assert.Equal((renamed, 2), (line.GetProperty("label").GetString(), line.GetProperty("count").GetInt32()));
        Assert.Equal(2, tab.GetProperty("burnUp").EnumerateArray().Last().GetProperty("created").GetInt32());
        // Sans filtre, l'ancien nom n'a plus de ligne à lui.
        var all = await Json(await m.GetAsync("/api/reports/dashboard/incidents"));
        Assert.DoesNotContain(all.GetProperty("byService").EnumerateArray(), l => l.GetProperty("label").GetString() == _svc);
    }

    [Fact]
    public async Task INC_27_debut_constate_jamais_posterieur_a_la_declaration()
    {
        var res = await api.Client("User").PostAsJsonAsync("/api/incidents", Incident("Futur", occurredAt: DateTime.UtcNow.AddHours(2)));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains("début constaté", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task REP_10_a_15_onglet_incidents_MTTD_FCR_backlog_et_suivi()
    {
        var m = api.Client("Manager");
        await ServiceWithSla(m);
        // Résolu d'emblée : premier contact (INC-23), détecté 2 h après le début (INC-27).
        var occurred = DateTime.UtcNow.AddHours(-2);
        var first = await Json(await m.PostAsJsonAsync("/api/incidents", Incident("Premier contact", occurredAt: occurred)));
        var fcr = await Json(await m.PutAsJsonAsync($"/api/incidents/{Id(first)}", Incident("Premier contact", "Résolu", occurredAt: occurred)));
        Assert.True(fcr.GetProperty("firstContactResolution").GetBoolean());
        // Pris en charge puis résolu : pas au premier contact.
        var second = await Json(await m.PostAsJsonAsync("/api/incidents", Incident("Escaladé")));
        await Json(await m.PutAsJsonAsync($"/api/incidents/{Id(second)}", Incident("Escaladé", "En cours")));
        var resolved = await Json(await m.PutAsJsonAsync($"/api/incidents/{Id(second)}", Incident("Escaladé", "Résolu")));
        Assert.False(resolved.GetProperty("firstContactResolution").GetBoolean());
        // Majeur ouvert : à suivre.
        await Json(await m.PostAsJsonAsync("/api/incidents", Incident("Paie arrêtée", major: true)));

        var tab = await Json(await api.Client("User").GetAsync($"/api/reports/dashboard/incidents?service={Uri.EscapeDataString(_svc)}"));
        var k = tab.GetProperty("kpis");
        Assert.Equal(2, k.GetProperty("resolved").GetInt32());
        Assert.Equal(50, k.GetProperty("fcr").GetDouble());
        Assert.Equal(2, k.GetProperty("mttdHours").GetDouble(), 1);
        Assert.Equal(1, k.GetProperty("open").GetInt32());
        Assert.Equal(1, tab.GetProperty("backlog")[0].GetProperty("count").GetInt32());
        var burnUp = tab.GetProperty("burnUp").EnumerateArray().Last();
        Assert.Equal(3, burnUp.GetProperty("created").GetInt32());
        Assert.Equal(2, burnUp.GetProperty("resolved").GetInt32());
        var watch = Assert.Single(tab.GetProperty("watch").EnumerateArray());
        Assert.True(watch.GetProperty("isMajor").GetBoolean());

        // Synthèse : le majeur ouvert pèse sur le score et alerte l'onglet Incidents.
        var overview = await Json(await m.GetAsync($"/api/reports/dashboard/overview?service={Uri.EscapeDataString(_svc)}"));
        Assert.Equal(1, overview.GetProperty("kpis").GetProperty("majorIncidentsOpen").GetInt32());
        Assert.Equal(100, overview.GetProperty("kpis").GetProperty("slaRate").GetDouble());
        // Les projets, sans service, comptent quel que soit le filtre : on vérifie la pénalité et la somme.
        var health = overview.GetProperty("health");
        var factors = health.GetProperty("factors").EnumerateArray().ToList();
        Assert.Equal(25, factors.Single(f => f.GetProperty("label").GetString() == "Incidents majeurs ouverts").GetProperty("penalty").GetInt32());
        Assert.Equal(100 - factors.Sum(f => f.GetProperty("penalty").GetInt32()), health.GetProperty("score").GetInt32());
        Assert.Equal("bad", overview.GetProperty("badges").GetProperty("incidents").GetProperty("tone").GetString());
        Assert.Equal(30, overview.GetProperty("volume").GetArrayLength());
        var critical = overview.GetProperty("priorityMatrix")[0];
        Assert.Equal("Critique", critical.GetProperty("level").GetString());
        Assert.Equal(1, critical.GetProperty("incidents").GetInt32());
    }

    [Fact]
    public async Task REP_20_a_25_onglet_problemes_entonnoir()
    {
        var m = api.Client("Manager");
        await Json(await m.PostAsJsonAsync("/api/problems", new
        {
            title = "Lenteurs récurrentes", description = "d", impact = "Moyen", urgency = "Moyenne", category = "Réseau", affectedService = _svc
        }));
        var tab = await Json(await m.GetAsync($"/api/reports/dashboard/problems?service={Uri.EscapeDataString(_svc)}"));
        Assert.Equal(1, tab.GetProperty("kpis").GetProperty("open").GetInt32());
        var funnel = tab.GetProperty("funnel");
        Assert.Equal("Identifié", funnel[0].GetProperty("stage").GetString());
        Assert.Equal(1, funnel[0].GetProperty("count").GetInt32());
        Assert.Equal(_svc, tab.GetProperty("topServices")[0].GetProperty("label").GetString());
    }

    [Fact]
    public async Task REP_32_tolerances_des_projets_serialisees()
    {
        var m = api.Client("Manager");
        // Projet en retard au-delà de sa tolérance de délai.
        object Dto(string? status) => new
        {
            title = $"Retard {_svc}", description = "", status, method = "Scrum", justification = "ROI",
            ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto",
            startDate = DateTime.UtcNow.Date.AddDays(-60), targetEndDate = DateTime.UtcNow.Date.AddDays(-10), toleranceDays = 2
        };
        var p = await Json(await m.PostAsJsonAsync("/api/projects", Dto(null)));
        // PRJ-08 : Hery Rakoto pilote ce projet, un autre gestionnaire le valide.
        await Json(await api.Client("Manager", "valide.rep32").PutAsJsonAsync($"/api/projects/{Id(p)}", Dto("En cours")));

        var tab = await Json(await m.GetAsync("/api/reports/dashboard/changes-projects"));
        var row = tab.GetProperty("projects").EnumerateArray().Single(x => Id(x) == Id(p));
        Assert.Equal("Hors tolérance", row.GetProperty("tolerance").GetProperty("time").GetString());
        Assert.Equal("Sans objet", row.GetProperty("tolerance").GetProperty("cost").GetString());
    }

    [Fact]
    public async Task REQ_41_une_echeance_saisie_est_tenue_jusqu_a_la_fin_de_son_jour()
    {
        // #528 : satisfaite le jour de son échéance saisie, une demande est dans les délais ; le lendemain, en retard.
        var m = api.Client("Manager", "chef.req41");
        var name = $"Prêt {Guid.NewGuid():N}"[..14];
        var svc = await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = name, criticality = "Moyenne", status = "En service", ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
        }));
        var item = await Json(await m.PostAsJsonAsync("/api/request-catalog", new
        {
            name = $"Prêt {name}", description = "d", serviceId = Id(svc), requiresApproval = false, fulfillmentGroup = "GRP-ACCUEIL"
        }));
        object R(string? status) => new
        {
            title = "Prêt", requestedItem = "", catalogItemId = Id(item), status,
            ownerType = "Group", ownerId = "GRP-ACCUEIL", ownerDisplayName = "GRP-ACCUEIL"
        };
        var ids = new List<int>();
        for (var i = 0; i < 2; i++)
        {
            var id = Id(await Json(await m.PostAsJsonAsync("/api/requests", R(null))));
            foreach (var st in new[] { "En cours", "Satisfaite" })
            {
                var cur = (await Json(await m.GetAsync($"/api/requests/{id}"))).GetProperty("status").GetString();
                if (cur != st && !(st == "En cours" && cur == "Satisfaite")) await Json(await m.PutAsJsonAsync($"/api/requests/{id}", R(st)));
            }
            ids.Add(id);
        }
        var zone = TimeZoneInfo.FindSystemTimeZoneById((await Json(await m.GetAsync("/api/organisation"))).GetProperty("timeZone").GetString()!);
        await using (var db = api.Database())
        {
            var same = await db.ServiceRequests.SingleAsync(x => x.Id == ids[0]);
            var next = await db.ServiceRequests.SingleAsync(x => x.Id == ids[1]);
            var day = DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(same.FulfilledAt!.Value, zone).Date, DateTimeKind.Utc);
            same.DueDate = day;                 // due le jour de la satisfaction
            next.DueDate = day.AddDays(-1);     // due la veille
            await db.SaveChangesAsync();
        }
        var k = (await Json(await m.GetAsync($"/api/reports/dashboard/requests?service={Uri.EscapeDataString(name)}"))).GetProperty("kpis");
        Assert.Equal(2, k.GetProperty("dated").GetInt32());
        Assert.Equal(50, k.GetProperty("onTime").GetDouble());
    }

    [Fact]
    public async Task REP_60_a_63_onglet_demandes_delai_respect_approbation_satisfaction()
    {
        var m = api.Client("Manager", "chef.rep60");
        var svc = await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = _svc, criticality = "Moyenne", status = "En service",
            ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
        }));
        var item = await Json(await m.PostAsJsonAsync("/api/request-catalog", new
        {
            name = $"Badge {_svc}", description = "d", serviceId = Id(svc), requiresApproval = true, targetHours = 1000, fulfillmentGroup = "GRP-ACCUEIL"
        }));
        var requester = api.Client("User", "demandeur.rep60");
        object R(string? status, string? reason = null, DateTime? due = null) => new
        {
            title = "Badge", requestedItem = "", catalogItemId = Id(item), status, rejectionReason = reason, dueDate = due,
            ownerType = "Group", ownerId = "GRP-ACCUEIL", ownerDisplayName = "GRP-ACCUEIL"
        };   // REQ-13 : responsable renvoyé avec la fiche
        async Task<int> Create() => Id(await Json(await requester.PostAsJsonAsync("/api/requests", R(null))));
        // Une mise à jour renvoie l'échéance calculée à l'approbation (REQ-22).
        async Task Move(HttpClient c, int id, string status)
        {
            var due = (await Json(await c.GetAsync($"/api/requests/{id}"))).GetProperty("dueDate");
            await Json(await c.PutAsJsonAsync($"/api/requests/{id}", R(status, due: due.ValueKind == JsonValueKind.Null ? null : due.GetDateTime())));
        }

        var done = await Create();
        foreach (var st in new[] { "Approuvée", "En cours", "Satisfaite" }) await Move(m, done, st);
        await Move(requester, done, "Close");
        await Json(await requester.PostAsJsonAsync($"/api/requests/{done}/satisfaction", new { score = 4 }));
        var rejected = await Create();
        await Json(await m.PutAsJsonAsync($"/api/requests/{rejected}", R("Rejetée", "Hors politique")));
        var late = await Create();
        await Move(m, late, "Approuvée");
        await using (var db = api.Database())
        {
            var e = await db.ServiceRequests.SingleAsync(x => x.Id == late);
            e.DueDate = DateTime.UtcNow.AddDays(-3);
            await db.SaveChangesAsync();
        }

        var tab = await Json(await m.GetAsync($"/api/reports/dashboard/requests?service={Uri.EscapeDataString(_svc)}"));
        var k = tab.GetProperty("kpis");
        Assert.Equal(1, k.GetProperty("fulfilled").GetInt32());
        Assert.Equal(100, k.GetProperty("onTime").GetDouble());
        Assert.Equal(66.7, k.GetProperty("approvalRate").GetDouble());
        Assert.Equal(4, k.GetProperty("satisfaction").GetDouble());
        Assert.Equal((1, 1), (k.GetProperty("open").GetInt32(), k.GetProperty("overdue").GetInt32()));
        var row = Assert.Single(tab.GetProperty("byItem").EnumerateArray());
        Assert.Equal((3, 66.7), (row.GetProperty("created").GetInt32(), row.GetProperty("approvalRate").GetDouble()));
        Assert.Equal(1, tab.GetProperty("scores")[3].GetProperty("count").GetInt32());
        Assert.Equal(late, Id(Assert.Single(tab.GetProperty("watch").EnumerateArray())));
        var overview = await Json(await m.GetAsync($"/api/reports/dashboard/overview?service={Uri.EscapeDataString(_svc)}"));
        Assert.Equal(1, overview.GetProperty("badges").GetProperty("requests").GetProperty("count").GetInt32());
    }

    [Theory]
    [InlineData("from=2026-03-02&to=2026-03-01", false)]          // début après la fin
    [InlineData("from=2024-01-01&to=2026-12-31", false)]          // plus de deux ans
    [InlineData("from=0001-01-02", false)]
    [InlineData("to=9999-12-31", false)]
    [InlineData("from=2026-03-01&to=2026-03-01", true)]           // un jour
    [InlineData("from=2025-01-01&to=2026-12-31", true)]           // deux années pleines
    [InlineData("to=2026-03-01", true)]
    public async Task REP_09_la_periode_va_d_un_jour_a_deux_ans(string query, bool accepted)
    {
        var user = api.Client("User");
        foreach (var tab in new[] { "overview", "incidents", "requests", "problems", "changes-projects", "compliance", "configuration" })
        {
            var res = await user.GetAsync($"/api/reports/dashboard/{tab}?{query}");
            Assert.Equal(accepted ? HttpStatusCode.OK : HttpStatusCode.BadRequest, res.StatusCode);
            if (!accepted) Assert.StartsWith("Période du tableau de bord", JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement.GetProperty("message").GetString());
        }
    }

    [Theory]
    [InlineData("changes-projects", "kpis")]
    [InlineData("compliance", "knowledge")]
    [InlineData("requests", "scores")]
    public async Task Onglets_accessibles_a_tout_utilisateur(string tab, string key)
    {
        var body = await Json(await api.Client("User").GetAsync($"/api/reports/dashboard/{tab}?from=2026-01-01&to=2026-12-31"));
        Assert.True(body.TryGetProperty(key, out _));
    }

    [Fact]
    public async Task ORG_12_les_courbes_comptent_chaque_jour_de_la_periode_au_changement_d_heure()
    {
        // #939 : du 15/03 au 05/04/2026, 22 jours ; avancer de 24 h en 24 h depuis minuit local en perdait le dernier
        // (heure d'été du 29/03 à Paris, fuseau par défaut de l'organisation).
        var m = api.Client("Manager");
        var zone = TimeZoneInfo.FindSystemTimeZoneById((await Json(await m.GetAsync("/api/organisation"))).GetProperty("timeZone").GetString()!);
        var incidents = await Json(await m.GetAsync("/api/reports/dashboard/incidents?from=2026-03-15&to=2026-04-05"));
        var overview = await Json(await m.GetAsync("/api/reports/dashboard/overview?from=2026-03-15&to=2026-04-05"));
        foreach (var points in new[] { incidents.GetProperty("burnUp"), overview.GetProperty("volume") })
        {
            var days = points.EnumerateArray()
                .Select(p => p.GetProperty("date").GetDateTime())
                .Select(t => TimeZoneInfo.ConvertTimeFromUtc(t.Kind == DateTimeKind.Local ? t.ToUniversalTime() : DateTime.SpecifyKind(t, DateTimeKind.Utc), zone))
                .ToList();
            Assert.Equal(22, days.Count);
            Assert.All(days, d => Assert.Equal(TimeSpan.Zero, d.TimeOfDay));   // chaque point est un minuit local
            Assert.Equal(new DateTime(2026, 4, 5), days[^1].Date);
        }
    }
}

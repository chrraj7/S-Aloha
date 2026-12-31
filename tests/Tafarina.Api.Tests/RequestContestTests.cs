using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Tafarina.Api.Tests;

/// <summary>Demandes, lot 2 : bénéficiaire (REQ-07), contestation (REQ-10), requalification (REQ-12).</summary>
[Collection("api-pratiques")]
public class RequestContestTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string? Str(JsonElement e, string p) => e.GetProperty(p).GetString();

    private static object Request(string title, string? status = null, string? requestedFor = null, string? contestReason = null) => new
    {
        title, requestedItem = "Poste de travail", status, requestedFor, requestedForDisplayName = requestedFor,
        ownerType = "User", ownerId = "tech.req", ownerDisplayName = "Tech", contestReason
    };

    [Fact]
    public async Task REQ_07_le_beneficiaire_vaut_le_demandeur_par_defaut()
    {
        var user = api.Client("User", "req07.demandeur");
        var mine = await Json(await user.PostAsJsonAsync("/api/requests", Request("Pour moi")));
        Assert.Equal("req07.demandeur", Str(mine, "requestedFor"));
        var other = await Json(await user.PostAsJsonAsync("/api/requests", Request("Pour un collègue", requestedFor: "collegue.req07")));
        Assert.Equal(("collegue.req07", "req07.demandeur"), (Str(other, "requestedFor"), Str(other, "createdBy")));
        // Modifiée sans bénéficiaire : celui-ci reste.
        var kept = await Json(await user.PutAsJsonAsync($"/api/requests/{Id(other)}", Request("Pour un collègue (précisé)")));
        Assert.Equal("collegue.req07", Str(kept, "requestedFor"));
    }

    private async Task<JsonElement> Satisfied(HttpClient requester, string title, string? requestedFor = null)
    {
        var manager = api.Client("Manager", "req10.chef");
        var r = await Json(await requester.PostAsJsonAsync("/api/requests", Request(title, requestedFor: requestedFor)));
        var url = $"/api/requests/{Id(r)}";
        await Json(await manager.PutAsJsonAsync(url, Request(title, "Approuvée", requestedFor)));
        await Json(await manager.PutAsJsonAsync(url, Request(title, "En cours", requestedFor)));
        return await Json(await manager.PutAsJsonAsync(url, Request(title, "Satisfaite", requestedFor)));
    }

    [Fact]
    public async Task REQ_25_seuls_le_responsable_et_un_gestionnaire_satisfont_la_demande()
    {
        var manager = api.Client("Manager", "req25s.manager");
        var requester = api.Client("User", "req25s.demandeur");
        object Body(string status, string ownerType = "User", string ownerId = "tech.req25s") => new
        {
            title = "Accès à l'outil de paie", requestedItem = "Accès applicatif", status, ownerType, ownerId, ownerDisplayName = ownerId
        };
        async Task<string> InProgress(string ownerType = "User", string ownerId = "tech.req25s")
        {
            var r = await Json(await requester.PostAsJsonAsync("/api/requests", Body("Soumise", ownerType, ownerId)));
            var url = $"/api/requests/{Id(r)}";
            await Json(await manager.PutAsJsonAsync(url, Body("Approuvée", ownerType, ownerId)));
            await Json(await manager.PutAsJsonAsync(url, Body("En cours", ownerType, ownerId)));
            return url;
        }

        // Ni le tiers, ni le demandeur : la satisfaction est déclarée par qui exécute (§ 4).
        var url = await InProgress();
        Assert.Equal(HttpStatusCode.BadRequest, (await api.Client("User", "req25s.tiers").PutAsJsonAsync(url, Body("Satisfaite"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PutAsJsonAsync(url, Body("Satisfaite"))).StatusCode);
        // Se désigner responsable dans la même modification ne suffit pas : le responsable d'avant compte.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await requester.PutAsJsonAsync(url, Body("Satisfaite", ownerId: "req25s.demandeur"))).StatusCode);
        Assert.Equal("En cours", Str(await Json(await requester.GetAsync(url)), "status"));
        // Le responsable, oui.
        Assert.Equal("Satisfaite", Str(await Json(await api.Client("User", "tech.req25s").PutAsJsonAsync(url, Body("Satisfaite"))), "status"));

        // Responsable de type groupe : un membre du groupe satisfait la demande.
        var grp = await InProgress("Group", "GRP-REQ25S");
        Assert.Equal("Satisfaite", Str(await Json(await api.Client("User", "membre.req25s", "GRP-REQ25S").PutAsJsonAsync(grp, Body("Satisfaite", "Group", "GRP-REQ25S"))), "status"));

        // Un gestionnaire, oui.
        var m = await InProgress();
        Assert.Equal("Satisfaite", Str(await Json(await manager.PutAsJsonAsync(m, Body("Satisfaite"))), "status"));
    }

    [Fact]
    public async Task REQ_13_aucun_envoi_ne_laisse_une_demande_en_cours_sans_responsable()
    {
        var manager = api.Client("Manager", "req13.manager");
        var requester = api.Client("User", "req13.demandeur");
        object Body(string status, string? ownerId, string? contestReason = null) => new
        {
            title = "Écran supplémentaire", requestedItem = "Poste de travail", status, contestReason,
            ownerType = ownerId is null ? null : "User", ownerId, ownerDisplayName = ownerId
        };
        async Task<string> Refused(HttpResponseMessage res)
        {
            var body = await res.Content.ReadAsStringAsync();
            Assert.True(res.StatusCode == HttpStatusCode.BadRequest, $"Attendu 400, reçu {(int)res.StatusCode} : {body}");
            return body;
        }
        var r = await Json(await requester.PostAsJsonAsync("/api/requests", Body("Soumise", null)));
        var url = $"/api/requests/{Id(r)}";
        await Json(await manager.PutAsJsonAsync(url, Body("Approuvée", null)));
        await Json(await requester.PutAsJsonAsync(url, Body("En cours", "req13.demandeur")));

        // Déjà En cours : ni le responsable ni un gestionnaire ne retirent le responsable sans en désigner un autre.
        Assert.Contains("garde un responsable", await Refused(await requester.PutAsJsonAsync(url, Body("En cours", null))));
        Assert.Contains("garde un responsable", await Refused(await manager.PutAsJsonAsync(url, Body("En cours", null))));
        Assert.Equal(("En cours", "req13.demandeur"), (Str(await Json(await requester.GetAsync(url)), "status"), Str(await Json(await requester.GetAsync(url)), "ownerId")));
        // Changer de responsable reste permis.
        Assert.Equal("tech.req13", Str(await Json(await manager.PutAsJsonAsync(url, Body("En cours", "tech.req13"))), "ownerId"));

        // Contestation (Satisfaite → En cours, REQ-10) envoyée sans responsable : refusée, la demande reste Satisfaite.
        await Json(await manager.PutAsJsonAsync(url, Body("Satisfaite", "tech.req13")));
        Assert.Contains("Désigner le responsable", await Refused(await requester.PutAsJsonAsync(url, Body("En cours", null, "Pas conforme"))));
        Assert.Equal("Satisfaite", Str(await Json(await requester.GetAsync(url)), "status"));
        Assert.Equal("En cours", Str(await Json(await requester.PutAsJsonAsync(url, Body("En cours", "tech.req13", "Pas conforme"))), "status"));

        // Une demande En cours restée sans responsable avant la règle se modifie encore, et reçoit un responsable.
        await using (var db = api.Database())
            await db.ServiceRequests.Where(x => x.Id == Id(r)).ExecuteUpdateAsync(u => u
                .SetProperty(x => x.OwnerId, (string?)null).SetProperty(x => x.OwnerType, (string?)null).SetProperty(x => x.OwnerDisplayName, (string?)null));
        await Json(await manager.PutAsJsonAsync(url, Body("En cours", null, "Pas conforme")));
        Assert.Equal("tech.req13", Str(await Json(await manager.PutAsJsonAsync(url, Body("En cours", "tech.req13", "Pas conforme"))), "ownerId"));
    }

    [Fact]
    public async Task REQ_10_contestation_motivee_par_le_demandeur_ou_le_beneficiaire_dans_les_5_jours_ouvres()
    {
        var requester = api.Client("User", "req10.demandeur");
        var r = await Satisfied(requester, "Contestée", requestedFor: "req10.beneficiaire");
        var url = $"/api/requests/{Id(r)}";
        // Un tiers ne conteste pas ; une contestation se motive.
        Assert.Equal(HttpStatusCode.BadRequest, (await api.Client("User", "req10.tiers").PutAsJsonAsync(url,
            Request("Contestée", "En cours", "req10.beneficiaire", "Pas conforme"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PutAsJsonAsync(url, Request("Contestée", "En cours", "req10.beneficiaire"))).StatusCode);
        var contested = await Json(await api.Client("User", "req10.beneficiaire").PutAsJsonAsync(url,
            Request("Contestée", "En cours", "req10.beneficiaire", "Écran livré sans station d'accueil")));
        Assert.Equal(("En cours", "Écran livré sans station d'accueil"), (Str(contested, "status"), Str(contested, "contestReason")));
        Assert.Equal(JsonValueKind.Null, contested.GetProperty("fulfilledAt").ValueKind);
        await using (var db = api.Database())
            Assert.True(await db.Notifications.AnyAsync(n => n.TargetType == "request" && n.TargetId == Id(r) && n.Event == "Demande contestée"));

        // Au-delà de 5 jours ouvrés, la contestation est refusée.
        var old = await Satisfied(requester, "Trop tard");
        await using (var db = api.Database())
        {
            var e = await db.ServiceRequests.SingleAsync(x => x.Id == Id(old));
            e.FulfilledAt = DateTime.UtcNow.AddDays(-10);
            await db.SaveChangesAsync();
        }
        var late = await requester.PutAsJsonAsync($"/api/requests/{Id(old)}", Request("Trop tard", "En cours", null, "Toujours pas"));
        Assert.Equal(HttpStatusCode.BadRequest, late.StatusCode);
        Assert.Contains("Délai de contestation", await late.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task REQ_12_requalification_en_changement_ou_en_incident()
    {
        var requester = api.Client("User", "req12.demandeur");
        var r = await Json(await requester.PostAsJsonAsync("/api/requests", Request("Nouveau lien réseau vers l'annexe")));
        var url = $"/api/requests/{Id(r)}/requalify";
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", "req12.tiers").PostAsJsonAsync(url, new { target = "change", reason = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PostAsJsonAsync(url, new { target = "change", reason = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PostAsJsonAsync(url, new { target = "problème", reason = "x" })).StatusCode);

        var result = await Json(await requester.PostAsJsonAsync(url, new { target = "change", reason = "Travaux d'infrastructure hors catalogue" }));
        var change = result.GetProperty("target");
        Assert.StartsWith("CHG-", Str(change, "reference"));
        var request = result.GetProperty("request");
        Assert.Equal("Annulée", Str(request, "status"));
        Assert.Contains(Str(change, "reference")!, Str(request, "cancelReason"));
        var created = await Json(await requester.GetAsync($"/api/changes/{Id(change)}"));
        Assert.Equal(("Demandé", "Normal"), (Str(created, "status"), Str(created, "changeType")));
        var links = (await Json(await requester.GetAsync($"/api/links?type=request&id={Id(r)}"))).EnumerateArray().Select(l => Str(l, "reference"));
        Assert.Contains(Str(change, "reference"), links);
        // Annulée : elle ne se requalifie plus.
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PostAsJsonAsync(url, new { target = "incident", reason = "x" })).StatusCode);

        var panne = await Json(await requester.PostAsJsonAsync("/api/requests", Request("Imprimante qui ne répond plus")));
        var incident = (await Json(await requester.PostAsJsonAsync($"/api/requests/{Id(panne)}/requalify",
            new { target = "incident", reason = "C'est une panne, pas une demande" }))).GetProperty("target");
        Assert.StartsWith("INC-", Str(incident, "reference"));
    }

    /// <summary>
    /// REQ-12, CHG-17, CHG-21, CHG-24 (#921) : le changement né d'une requalification a pour demandeur l'auteur de
    /// la demande, qui apprend son autorisation ou son rejet ; le gestionnaire qui a requalifié peut l'autoriser.
    /// </summary>
    [Fact]
    public async Task REQ_12_le_changement_requalifie_a_pour_demandeur_l_auteur_de_la_demande()
    {
        var requester = api.Client("User", "req12c.demandeur");
        var chefA = api.Client("Manager", "req12c.chefa");
        var chefB = api.Client("Manager", "req12c.chefb");
        var slot = DateTime.UtcNow.Date.AddDays(60).AddHours(20);
        object Change(string status, string? rejectionReason = null) => new
        {
            title = "Changement requalifié", changeType = "Normal", risk = "Moyen", status, rejectionReason,
            plannedStart = slot, plannedEnd = slot.AddHours(2), implementationPlan = "Appliquer", backoutPlan = "Restaurer"
        };
        async Task<(int Id, string Url, JsonElement Created)> Requalified(HttpClient author, string title)
        {
            var r = await Json(await author.PostAsJsonAsync("/api/requests", Request(title)));
            var target = (await Json(await chefA.PostAsJsonAsync($"/api/requests/{Id(r)}/requalify",
                new { target = "change", reason = "Hors catalogue" }))).GetProperty("target");
            var url = $"/api/changes/{Id(target)}";
            var created = await Json(await chefA.GetAsync(url));
            await ChangeTestData.LinkCiAsync(chefA, Id(target));
            await Json(await chefA.PutAsJsonAsync(url, Change("Évalué")));
            return (Id(target), url, created);
        }

        var (authorized, url, created) = await Requalified(requester, "Lien réseau vers l'annexe");
        Assert.Equal(("req12c.demandeur", "req12c.demandeur"), (Str(created, "createdBy"), Str(created, "createdByDisplayName")));
        Assert.Contains("par req12c.chefa : Hors catalogue", Str(created, "description"));
        // Celui qui a requalifié n'est pas le demandeur : il autorise.
        await Json(await chefA.PutAsJsonAsync(url, Change("Autorisé")));

        var (rejected, rejectedUrl, _) = await Requalified(requester, "Second lien réseau");
        await Json(await chefB.PutAsJsonAsync(rejectedUrl, Change("Rejeté", "Pas de budget")));
        Assert.Equal("Pas de budget", Str(await Json(await requester.GetAsync(rejectedUrl)), "rejectionReason"));
        await using (var db = api.Database())
        {
            var events = await db.Notifications.AsNoTracking().Where(n => n.TargetType == "change" && n.RecipientId == "req12c.demandeur")
                .Select(n => new { n.TargetId, n.Event }).ToListAsync();
            Assert.Contains(events, n => n.TargetId == authorized && n.Event == "Changement autorisé");
            Assert.Contains(events, n => n.TargetId == rejected && n.Event == "Changement rejeté");
        }

        // Un gestionnaire auteur de la demande reste le demandeur, même requalifiée par un autre : il n'autorise pas.
        var (_, ownUrl, own) = await Requalified(chefB, "Besoin du chef");
        Assert.Equal("req12c.chefb", Str(own, "createdBy"));
        var refused = await chefB.PutAsJsonAsync(ownUrl, Change("Autorisé"));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("ne peut pas l'autoriser lui-même", await refused.Content.ReadAsStringAsync());
    }

    /// <summary>
    /// REQ-12, INC-05 (#766) : l'incident né d'une requalification a pour utilisateur affecté le bénéficiaire
    /// de la demande (REQ-07 : le demandeur par défaut), qui apprend ainsi sa résolution.
    /// </summary>
    [Fact]
    public async Task REQ_12_INC_05_l_incident_requalifie_a_pour_utilisateur_affecte_le_beneficiaire()
    {
        var requester = api.Client("User", "req12u.demandeur");
        var manager = api.Client("Manager", "req12u.chef");
        async Task<JsonElement> Requalified(HttpClient by, object request)
        {
            var r = await Json(await requester.PostAsJsonAsync("/api/requests", request));
            var target = (await Json(await by.PostAsJsonAsync($"/api/requests/{Id(r)}/requalify",
                new { target = "incident", reason = "C'est une panne, pas une demande" }))).GetProperty("target");
            return await Json(await manager.GetAsync($"/api/incidents/{Id(target)}"));
        }

        var incident = await Requalified(manager, Request("Imprimante du service en panne", requestedFor: "req12u.benef"));
        Assert.Equal(("req12u.benef", "req12u.benef", "req12u.chef"),
            (Str(incident, "callerId"), Str(incident, "callerDisplayName"), Str(incident, "createdBy")));

        // La résolution le notifie, comme pour un incident déclaré directement (INC-05) ; le formulaire renvoie l'utilisateur affecté.
        await Json(await manager.PutAsJsonAsync($"/api/incidents/{Id(incident)}", new
        {
            title = Str(incident, "title"), description = Str(incident, "description"), impact = "Moyen", urgency = "Moyenne",
            category = "", affectedService = "", status = "Résolu", ownerType = "User", ownerId = "tech.req", ownerDisplayName = "Tech",
            callerId = "req12u.benef", callerDisplayName = "req12u.benef", resolution = "Rétabli", resolutionCode = "Correctif appliqué",
        }));
        await using (var db = api.Database())
            Assert.True(await db.Notifications.AnyAsync(n => n.TargetType == "incident" && n.TargetId == Id(incident)
                                                             && n.RecipientId == "req12u.benef" && n.Event == "Incident résolu"));

        // Sans bénéficiaire désigné, c'est le demandeur, même quand il requalifie lui-même.
        var own = await Requalified(requester, Request("Écran qui reste noir"));
        Assert.Equal("req12u.demandeur", Str(own, "callerId"));
    }

    [Fact]
    public async Task REQ_12_INC_21_l_incident_requalifie_a_son_echeance_SLA()
    {
        var m = api.Client("Manager", "req12sla.manager");
        var svc = Id(await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = "Service REQ-12 SLA", status = "En service", criticality = "Moyenne", ownerType = "User", ownerId = "svc.owner", ownerDisplayName = "Owner"
        })));
        object Sla(string? status) => new
        {
            title = "SLA REQ-12", status, serviceId = svc, customer = "REQ-12", resolutionHoursP1 = 4, resolutionHoursP2 = 8,
            resolutionHoursP3 = 24, resolutionHoursP4 = 48, validFrom = DateTime.UtcNow.Date.AddMonths(-6),
            responseHoursP1 = 1, responseHoursP2 = 2, responseHoursP3 = 4, responseHoursP4 = 8
        };
        var sla = await Json(await m.PostAsJsonAsync("/api/agreements", Sla(null)));
        await Json(await m.PutAsJsonAsync($"/api/agreements/{Id(sla)}", Sla("En vigueur")));
        // Témoin : un incident déclaré directement sur le service a son échéance.
        var direct = await Json(await m.PostAsJsonAsync("/api/incidents", new { title = "Témoin REQ-12", impact = "Moyen", urgency = "Moyenne", serviceId = svc }));
        Assert.Equal(JsonValueKind.String, direct.GetProperty("resolutionDueAt").ValueKind);
        var requester = api.Client("User", "req12sla.demandeur");
        var r = await Json(await requester.PostAsJsonAsync("/api/requests", new
        {
            title = "Messagerie inaccessible", requestedItem = "Messagerie", serviceId = svc,
            ownerType = "User", ownerId = "tech.req", ownerDisplayName = "Tech"
        }));
        var target = (await Json(await requester.PostAsJsonAsync($"/api/requests/{Id(r)}/requalify",
            new { target = "incident", reason = "C'est une panne, pas une demande" }))).GetProperty("target");

        // Comme un incident déclaré directement sur le service : échéances posées dès la création.
        var incident = await Json(await requester.GetAsync($"/api/incidents/{Id(target)}"));
        Assert.Equal(svc, incident.GetProperty("serviceId").GetInt32());
        Assert.Equal(JsonValueKind.String, incident.GetProperty("resolutionDueAt").ValueKind);
        Assert.Equal(JsonValueKind.String, incident.GetProperty("responseDueAt").ValueKind);
        Assert.NotEqual("Sans SLA", Str(incident, "slaState"));
    }
}

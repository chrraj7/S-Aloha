using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Tafarina.Api.Tests;

/// <summary>Configuration, lot 3 : attributs par type (CFG-16), import en masse (CFG-30).</summary>
[Collection("api-cmdb")]
public class ConfigurationLot3Tests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    [Fact]
    public async Task CFG_16_attributs_propres_au_type_verifies_et_gardes()
    {
        var m = api.Client("Manager", "chef.cfg16");
        Assert.Contains("memoryGb", (await Json(await m.GetAsync("/api/configuration-items/attribute-types"))).GetProperty("Serveur").GetRawText());
        object Ci(string type, object? attributes) => new { title = $"srv-cfg16-{type.Length}", ciType = type, environment = "Recette", status = "Planifié", attributes };
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync("/api/configuration-items", Ci("Serveur", new { couleur = "bleu" }))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync("/api/configuration-items", Ci("Serveur", new { memoryGb = "beaucoup" }))).StatusCode);
        var ci = await Json(await m.PostAsJsonAsync("/api/configuration-items", Ci("Serveur", new { cpu = "8", memoryGb = "31,5", role = "  ", hypervisor = "pve1" })));
        var attrs = ci.GetProperty("attributes");
        Assert.Equal(("8", "31.5", "pve1"), (attrs.GetProperty("cpu").GetString(), attrs.GetProperty("memoryGb").GetString(), attrs.GetProperty("hypervisor").GetString()));
        Assert.False(attrs.TryGetProperty("role", out _));   // valeur vide : retirée

        // Saisie sans attributs : gardés ; nouveau type : seuls ceux qu'il définit restent.
        var url = $"/api/configuration-items/{Id(ci)}";
        Assert.Equal(3, (await Json(await m.PutAsJsonAsync(url, Ci("Serveur", null)))).GetProperty("attributes").EnumerateObject().Count());
        var desk = await Json(await m.PutAsJsonAsync(url, new { title = "srv-cfg16-7", ciType = "Poste de travail", environment = "Recette", status = "Planifié" }));
        Assert.Equal(new[] { "cpu", "memoryGb" }, desk.GetProperty("attributes").EnumerateObject().Select(p => p.Name).OrderBy(x => x));
    }

    [Fact]
    public async Task CFG_30_import_en_masse_ligne_a_ligne_sans_enregistrement_partiel()
    {
        var admin = api.Client("Admin", "admin.cfg30");
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager").PostAsJsonAsync("/api/configuration-items/import", new { csv = "nom;type\nx;Serveur" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/configuration-items/import", new { csv = "hostname;kind\nx;Serveur" })).StatusCode);

        var tag = Guid.NewGuid().ToString("N")[..6];
        var bad = $"Nom;Type;Environnement;Emplacement;Propriétaire;Statut\nsrv-a-{tag};Serveur;Production;Salle 1;;Planifié\nsrv-b-{tag};Frigo;Production;;;Planifié\n"
                  + $"srv-a-{tag};Serveur;Production;;;Planifié\nsrv-c-{tag};Serveur;Production;;;En service\n";
        var refused = await admin.PostAsJsonAsync("/api/configuration-items/import", new { csv = bad });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        var report = JsonDocument.Parse(await refused.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(new[] { 3, 4, 5 }, report.GetProperty("errors").EnumerateArray().Select(e => e.GetProperty("line").GetInt32()));   // type inconnu, doublon, sans propriétaire
        await using (var db = api.Database())
            Assert.False(await db.ConfigurationItems.AnyAsync(c => c.Title.EndsWith(tag)));   // rien de créé

        var good = $"﻿nom,type,environnement,propriétaire,statut\nsrv-a-{tag},Serveur,Production,,Planifié\n\"srv-b-{tag}, secours\",Serveur,Recette,hery.rakoto,En service\n";
        var dry = await Json(await admin.PostAsJsonAsync("/api/configuration-items/import?dryRun=true", new { csv = good }));
        Assert.Equal(2, dry.GetProperty("ready").GetInt32());
        var done = await Json(await admin.PostAsJsonAsync("/api/configuration-items/import", new { csv = good }));
        Assert.Equal(2, done.GetProperty("created").GetInt32());
        await using var check = api.Database();
        var b = await check.ConfigurationItems.SingleAsync(c => c.Title == $"srv-b-{tag}, secours");
        Assert.Equal(("En service", "Recette", "hery.rakoto"), (b.Status, b.Environment, b.OwnerId));
        Assert.True(await check.AuditEntries.AnyAsync(a => a.EntityType == "ci" && a.EntityId == b.Id && a.Action == "Création"));
    }

    [Fact]
    public async Task CFG_30_le_controle_et_l_import_ne_font_pas_une_requete_par_ligne()
    {
        // #1015 : une requête par ligne au contrôle (unicité du nom), quatre de plus par CI à l'import.
        var admin = api.Client("Admin", "admin.cfg30q");
        var tag = Guid.NewGuid().ToString("N")[..6];
        static string Csv(string tag, string batch, int lines) =>
            "nom;type\n" + string.Concat(Enumerable.Range(0, lines).Select(i => $"srv-{batch}-{i:000}-{tag};Serveur\n"));
        using var sql = new ResilienceTests.SqlCounter(api);
        async Task<int> Count(string url, string csv)
        {
            sql.Take();
            await Json(await admin.PostAsJsonAsync(url, new { csv }));
            return sql.Take();
        }
        var (dryFew, dryMany) = (await Count("/api/configuration-items/import?dryRun=true", Csv(tag, "a", 5)),
            await Count("/api/configuration-items/import?dryRun=true", Csv(tag, "b", 45)));
        Assert.True(dryMany - dryFew < 10, $"Contrôle : {dryFew} commandes SQL pour 5 lignes, {dryMany} pour 45.");
        var (few, many) = (await Count("/api/configuration-items/import", Csv(tag, "c", 5)),
            await Count("/api/configuration-items/import", Csv(tag, "d", 45)));
        Assert.True(many - few < 10, $"Import : {few} commandes SQL pour 5 lignes, {many} pour 45.");

        await using var db = api.Database();
        var created = await db.ConfigurationItems.Where(c => c.Title.StartsWith("srv-d-") && c.Title.EndsWith(tag)).ToListAsync();
        Assert.Equal(45, created.Count);
        Assert.Equal(45, created.Select(c => c.Reference).Distinct().Count());
        var ids = created.Select(c => c.Id).ToList();
        Assert.Equal(45, await db.AuditEntries.CountAsync(a => a.EntityType == "ci" && ids.Contains(a.EntityId) && a.Action == "Création"));
    }

    [Fact]
    public async Task CFG_30_CFG_17_un_nom_pris_dans_un_autre_perimetre_est_refuse_quelle_que_soit_la_casse()
    {
        var admin = api.Client("Admin", "admin.cfg30p");
        var tag = Guid.NewGuid().ToString("N")[..6];
        var other = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Autre {tag}" })));
        var taken = await Json(await admin.PostAsJsonAsync("/api/configuration-items", new
        {
            title = $"SRV-Pris-{tag}", ciType = "Serveur", environment = "Production", status = "En service", perimeterId = other,
            ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
        }));
        var retired = await Json(await admin.PostAsJsonAsync("/api/configuration-items", new
        {
            title = $"srv-retire-{tag}", ciType = "Serveur", environment = "Production", status = "En service", perimeterId = other,
            ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
        }));
        await using (var db = api.Database())
            await db.ConfigurationItems.Where(c => c.Id == Id(retired)).ExecuteUpdateAsync(u => u.SetProperty(c => c.Status, "Retiré"));

        // Import dans le périmètre par défaut : le nom pris ailleurs, en Production, est refusé ; en Recette, il est libre.
        var csv = $"nom;type;environnement\nsrv-pris-{tag};Serveur;Production\nsrv-pris-{tag};Serveur;Recette\nSRV-RETIRE-{tag};Serveur;Production\n";
        var refused = await admin.PostAsJsonAsync("/api/configuration-items/import?dryRun=true", new { csv });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        var error = Assert.Single(JsonDocument.Parse(await refused.Content.ReadAsStringAsync()).RootElement.GetProperty("errors").EnumerateArray());
        Assert.Equal(2, error.GetProperty("line").GetInt32());
        Assert.Contains(taken.GetProperty("reference").GetString()!, error.GetProperty("message").GetString());

        // Sans la ligne refusée, le nom d'un CI retiré reste disponible.
        var done = await Json(await admin.PostAsJsonAsync("/api/configuration-items/import",
            new { csv = $"nom;type;environnement\nsrv-pris-{tag};Serveur;Recette\nSRV-RETIRE-{tag};Serveur;Production\n" }));
        Assert.Equal(2, done.GetProperty("created").GetInt32());
    }

    [Fact]
    public async Task CFG_30_un_import_de_plus_de_5_Mo_est_refuse_avant_d_etre_lu()
    {
        var admin = api.Client("Admin", "admin.cfg30");
        // 5 000 lignes de 200 caractères tiennent en 1 Mo : au-delà de 5 Mo, rien n'est désérialisé.
        var huge = "nom;type\n" + new string('a', 5_000_000) + ";Serveur\n";
        // Corps à longueur annoncée, comme l'envoie le navigateur.
        var body = new StringContent(JsonSerializer.Serialize(new { csv = huge }), System.Text.Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge,
            (await admin.PostAsync("/api/configuration-items/import?dryRun=true", body)).StatusCode);

        // Juste sous le plafond : le corps est lu, et le contrôle des lignes répond.
        var large = "nom;type\n" + string.Concat(Enumerable.Repeat("x;Serveur\n", 5001));
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/configuration-items/import?dryRun=true", new { csv = large })).StatusCode);
    }
}

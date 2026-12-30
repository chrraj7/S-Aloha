using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Modules.ProblemManagement;

namespace Tafarina.Api.Tests;

/// <summary>SOC-01 : références annuelles XXX-AAAA-NNNN, au-delà de 9 999 enregistrements dans l'année compris.</summary>
[Collection("api")]
public class ReferencesTests(ApiFixture api)
{
    [Fact]
    public async Task SOC_01_apres_la_9999e_reference_de_l_annee_les_creations_continuent()
    {
        // Un code propre au test : les références des pratiques des autres tests ne bougent pas.
        var code = "T" + Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();
        // Une première requête démarre l'API, qui joue les migrations.
        (await api.Client("User", "lecteur.references").GetAsync("/api/problems")).EnsureSuccessStatusCode();
        await using var db = api.Database();
        var year = OrganisationClock.TodayIn(await OrganisationClock.ZoneAsync(db), DateTime.UtcNow).Year;
        db.Problems.Add(new Problem { Title = "Dernier à quatre chiffres", Reference = $"{code}-{year}-9999" });
        await db.SaveChangesAsync();

        // Témoin, puis le passage : 10000, et 10001 (l'ordre alphabétique remettait 9999 en tête et reproposait 10000).
        var created = new List<string>();
        for (var i = 0; i < 2; i++)
            created.Add((await References.CreateAsync(db, code, () => new Problem { Title = $"Après 9999 ({i})" })).Reference);
        Assert.Equal(new[] { $"{code}-{year}-10000", $"{code}-{year}-10001" }, created);
        Assert.Equal(3, await db.Problems.CountAsync(p => p.Reference.StartsWith(code + "-")));
    }
}

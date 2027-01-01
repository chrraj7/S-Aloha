using Microsoft.EntityFrameworkCore;

namespace Tafarina.Api.Tests;

/// <summary>
/// #957 : chaque registre se trie du plus récent au plus ancien (<c>CreatedAt</c>), dans les périmètres de l'utilisateur
/// (<c>PerimeterId</c>). Sans index sur ces colonnes, chaque page triait et filtrait la table entière.
/// </summary>
[Collection("api")]
public class RegisterIndexesTests(ApiFixture api)
{
    [Fact]
    public async Task Chaque_registre_a_un_index_sur_la_date_de_creation_et_sur_le_perimetre_puis_la_date()
    {
        // Les migrations ne passent qu'au démarrage de l'API, que la première requête déclenche.
        await api.Client().GetAsync("/api/incidents");
        await using var db = api.Database();
        var tables = db.Model.GetEntityTypes().Where(t => typeof(Tafarina.Api.Core.Records.Record).IsAssignableFrom(t.ClrType))
            .Select(t => t.GetTableName()!).Distinct().OrderBy(t => t).ToList();
        Assert.Contains("Incidents", tables);

        var definitions = await db.Database
            .SqlQueryRaw<string>("SELECT tablename || ' ' || indexdef AS \"Value\" FROM pg_indexes WHERE schemaname = 'public'")
            .ToListAsync();
        var missing = new List<string>();
        foreach (var table in tables)
        {
            var mine = definitions.Where(d => d.StartsWith(table + " ")).ToList();
            if (!mine.Any(d => d.EndsWith("(\"CreatedAt\")"))) missing.Add($"{table} (CreatedAt)");
            if (!mine.Any(d => d.EndsWith("(\"PerimeterId\", \"CreatedAt\")"))) missing.Add($"{table} (PerimeterId, CreatedAt)");
        }
        Assert.True(missing.Count == 0, "Index manquants : " + string.Join(", ", missing));
    }
}

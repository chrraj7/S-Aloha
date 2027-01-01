using Microsoft.EntityFrameworkCore;

namespace Tafarina.Api.Core.Data;

/// <summary>Enregistrement porteur d'une référence unique XXX-AAAA-NNNN.</summary>
public interface IHasReference
{
    string Reference { get; set; }
}

/// <summary>
/// Références annuelles XXX-AAAA-NNNN, communes à tous les processus.
/// </summary>
public static class References
{
    private const int MaxAttempts = 10;

    /// <summary>
    /// Ajoute <paramref name="build"/>() avec la prochaine référence et enregistre.
    /// La référence part du plus grand numéro de l'année, pas du nombre
    /// d'enregistrements : compter redonnait un numéro existant dès qu'un
    /// enregistrement avait été supprimé, et l'index unique bloquait alors
    /// toutes les créations suivantes (B2, revue du 2026-10-06). Deux créations
    /// simultanées lisent le même maximum : l'index unique tranche, la perdante
    /// relit et réessaie (B3).
    /// </summary>
    public static async Task<T> CreateAsync<T>(AppDbContext db, string code, Func<T> build)
        where T : class, IHasReference
    {
        var set = db.Set<T>();
        // ORG-12 : l'année des références est celle de l'organisation (SOC-01).
        var year = Organisation.OrganisationClock.TodayIn(await Organisation.OrganisationClock.ZoneAsync(db), DateTime.UtcNow).Year;
        for (var attempt = 1; ; attempt++)
        {
            var entity = build();
            entity.Reference = await NextAsync(set, code, year);
            set.Add(entity);
            try
            {
                await db.SaveChangesAsync();
                return entity;
            }
            catch (DbUpdateException) when (attempt < MaxAttempts)
            {
                db.Entry(entity).State = EntityState.Detached;
                // Toute autre erreur d'enregistrement que la collision de
                // référence remonte telle quelle.
                if (!await set.AnyAsync(x => x.Reference == entity.Reference)) throw;
                await Task.Delay(Random.Shared.Next(5, 25 * attempt));
            }
        }
    }

    /// <summary>
    /// <paramref name="count"/> références qui se suivent, à partir de la prochaine, pour une création en lot (import CFG-30,
    /// #1015) : l'appelant les pose et enregistre. Deux créations simultanées lisent le même maximum : l'index unique
    /// tranche, et l'appelant qui perd relit et réessaie, comme <see cref="CreateAsync"/>.
    /// </summary>
    public static async Task<List<string>> ReserveAsync<T>(AppDbContext db, string code, int count)
        where T : class, IHasReference
    {
        var year = Organisation.OrganisationClock.TodayIn(await Organisation.OrganisationClock.ZoneAsync(db), DateTime.UtcNow).Year;
        var prefix = $"{code}-{year}-";
        var first = int.Parse((await NextAsync(db.Set<T>(), code, year))[prefix.Length..]);
        return Enumerable.Range(first, count).Select(n => $"{prefix}{n:D4}").ToList();
    }

    private static async Task<string> NextAsync<T>(DbSet<T> set, string code, int year) where T : class, IHasReference
    {
        var prefix = $"{code}-{year}-";
        // Numéro sur 4 chiffres au moins, complétés de zéros : à préfixe égal, la
        // longueur puis l'ordre alphabétique donnent l'ordre numérique, au-delà de
        // 9999 enregistrements dans l'année compris (alphabétiquement, 9999 passe
        // après 10000, qui serait reproposé sans fin).
        var last = await set.Where(x => x.Reference.StartsWith(prefix))
            .OrderByDescending(x => x.Reference.Length).ThenByDescending(x => x.Reference)
            .Select(x => x.Reference).FirstOrDefaultAsync();
        var n = last is null ? 0 : int.Parse(last[prefix.Length..]);
        return $"{prefix}{n + 1:D4}";
    }
}

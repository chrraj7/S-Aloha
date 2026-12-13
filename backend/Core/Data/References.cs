using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Core.Data;

/// <summary>Record carrying a unique reference XXX-YYYY-NNNN.</summary>
public interface IHasReference
{
    string Reference { get; set; }
}

/// <summary>
/// Yearly references XXX-YYYY-NNNN, common to all the practices.
/// </summary>
public static class References
{
    private const int MaxAttempts = 10;

    /// <summary>
    /// Adds <paramref name="build"/>() with the next reference and saves. The reference starts from
    /// the highest number of the year, not from the number of records: counting gave back an existing
    /// number as soon as a record had been deleted, and the unique index then blocked every following
    /// creation (B2, review of 2026-10-06). Two simultaneous creations read the same maximum: the
    /// unique index settles it, the loser reads again and retries (B3).
    /// </summary>
    public static async Task<T> CreateAsync<T>(AppDbContext db, string code, Func<T> build)
        where T : class, IHasReference
    {
        var set = db.Set<T>();
        // ORG-12: the year of the references is the organisation's (SOC-01).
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
                // Any save error other than a reference collision goes up
                // as it is.
                if (!await set.AnyAsync(x => x.Reference == entity.Reference)) throw;
                await Task.Delay(Random.Shared.Next(5, 25 * attempt));
            }
        }
    }

    private static async Task<string> NextAsync<T>(DbSet<T> set, string code, int year) where T : class, IHasReference
    {
        var prefix = $"{code}-{year}-";
        // Number on 4 digits padded with zeros: alphabetical order is numerical
        // order up to 9,999 records in the year.
        var last = await set.Where(x => x.Reference.StartsWith(prefix))
            .OrderByDescending(x => x.Reference).Select(x => x.Reference).FirstOrDefaultAsync();
        var n = last is null ? 0 : int.Parse(last[prefix.Length..]);
        return $"{prefix}{n + 1:D4}";
    }
}

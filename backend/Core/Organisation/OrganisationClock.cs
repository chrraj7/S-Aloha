using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Organisation;

/// <summary>
/// The present instant, in UTC. The tests put a fixed one in its place; the framework's clock
/// (<see cref="TimeProvider"/>, validity of tokens) does not depend on it.
/// </summary>
public class UtcClock
{
    public virtual DateTime UtcNow => DateTime.UtcNow;
}

/// <summary>
/// ORG-10, ORG-12: the organisation's time (ADR-0029). Instants stay in UTC; "today", the day after a due date and the
/// bounds of a day are computed in the organisation's time zone. A calendar date (due date, review date) is stored in
/// the database at midnight UTC of its date: <see cref="Today"/> follows this convention, to be compared with it
/// without conversion (ORG-11).
/// </summary>
public sealed class OrganisationClock(UtcClock clock, IServiceScopeFactory scopes, IConfiguration config, ILogger<OrganisationClock> log)
{
    public const string DefaultZone = "Europe/Paris";

    /// <summary>The time zone read from the database at most every 30 seconds, and right after a setting (<see cref="Invalidate"/>).</summary>
    private static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(30);

    private readonly Lock gate = new();
    private Snapshot? cache;

    private sealed record Snapshot(TimeZoneInfo Zone, string Id, string? Problem, DateTime ReadAt);

    /// <summary>ORG-10: initial value, on upgrade: <c>Discovery:TimeZone</c> if it is set, otherwise Europe/Paris.</summary>
    public static string InitialZone(IConfiguration config) =>
        string.IsNullOrWhiteSpace(config["Discovery:TimeZone"]) ? DefaultZone : config["Discovery:TimeZone"]!.Trim();

    /// <summary>A time zone known to the system, or null.</summary>
    public static TimeZoneInfo? Find(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        try { return TimeZoneInfo.FindSystemTimeZoneById(id.Trim()); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException) { return null; }
    }

    /// <summary>Date of the day in <paramref name="zone"/>, at midnight UTC (convention of calendar dates).</summary>
    public static DateTime TodayIn(TimeZoneInfo zone, DateTime utcNow) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), zone).Date, DateTimeKind.Utc);

    /// <summary>
    /// UTC instant when the day <paramref name="day"/> starts in <paramref name="zone"/>: midnight, or the first half
    /// hour that exists when summer time skips midnight.
    /// </summary>
    public static DateTime StartOfDayIn(TimeZoneInfo zone, DateTime day) => AtIn(zone, day, TimeSpan.Zero);

    /// <summary>UTC instant of the time <paramref name="time"/> of the day <paramref name="day"/> in <paramref name="zone"/> (skipped time: the next one that exists).</summary>
    public static DateTime AtIn(TimeZoneInfo zone, DateTime day, TimeSpan time)
    {
        var local = DateTime.SpecifyKind(day.Date + time, DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(local)) local = local.AddMinutes(30);
        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    /// <summary>ORG-18: last occurrence, at the latest <paramref name="utcNow"/>, of the time <paramref name="time"/> in <paramref name="zone"/>.</summary>
    public static DateTime LastOccurrenceIn(TimeZoneInfo zone, TimeSpan time, DateTime utcNow)
    {
        var today = TodayIn(zone, utcNow);
        var at = AtIn(zone, today, time);
        return at <= utcNow ? at : AtIn(zone, today.AddDays(-1), time);
    }

    /// <summary>The organisation's time zone read from the database, for code that only has the database (SLA computation, ORG-15); UTC if it cannot be found.</summary>
    public static async Task<TimeZoneInfo> ZoneAsync(AppDbContext db) =>
        Find(await db.OrganisationSettings.AsNoTracking().Select(s => s.TimeZone).FirstOrDefaultAsync() ?? DefaultZone) ?? TimeZoneInfo.Utc;

    public TimeZoneInfo Zone => Read().Zone;
    public string ZoneId => Read().Id;
    /// <summary>ORG-10: reason when the set time zone cannot be found on this system (Health "Degraded"), otherwise null.</summary>
    public string? Problem => Read().Problem;

    public DateTime UtcNow => DateTime.SpecifyKind(clock.UtcNow, DateTimeKind.Utc);
    /// <summary>The time it is for the organisation.</summary>
    public DateTime LocalNow => Local(UtcNow);
    /// <summary>ORG-12: the organisation's date of the day, at midnight UTC.</summary>
    public DateTime Today => TodayIn(Zone, UtcNow);
    /// <summary>ORG-12: the current year for the organisation (year of the references, SOC-01).</summary>
    public int Year => LocalNow.Year;

    public DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
    /// <summary>ORG-12: start, in UTC, of a day of the organisation's calendar.</summary>
    public DateTime StartOfDayUtc(DateTime day) => StartOfDayIn(Zone, day);

    /// <summary>After a setting: read the time zone again at the next read.</summary>
    public void Invalidate()
    {
        lock (gate) cache = null;
    }

    private Snapshot Read()
    {
        lock (gate)
        {
            if (cache is { } c && UtcNow - c.ReadAt < MaxAge) return c;
            string id;
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                id = db.OrganisationSettings.AsNoTracking().Select(s => s.TimeZone).FirstOrDefault() ?? InitialZone(config);
            }
            catch (Exception ex)
            {
                // Database not ready yet (start-up): the initial value, read again soon.
                log.LogDebug(ex, "Organisation's time zone not read from the database");
                id = InitialZone(config);
            }
            var zone = Find(id);
            string? problem = null;
            if (zone is null)
            {
                problem = $"Organisation's time zone not found on this system: “{id}”. Dates are computed in UTC " +
                          "until it is corrected (Administration › Organisation) or the image carries the time zone database (tzdata).";
                log.LogWarning("Organisation's time zone not found: {Zone}", id);
                zone = TimeZoneInfo.Utc;
            }
            return cache = new Snapshot(zone, id, problem, UtcNow);
        }
    }
}

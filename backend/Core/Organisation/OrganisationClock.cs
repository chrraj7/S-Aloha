using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;

namespace Tafarina.Api.Core.Organisation;

/// <summary>
/// L'instant présent, en UTC. Les tests en mettent une fixe à sa place ; l'horloge du cadre
/// (<see cref="TimeProvider"/>, validité des jetons) n'en dépend pas.
/// </summary>
public class UtcClock
{
    public virtual DateTime UtcNow => DateTime.UtcNow;
}

/// <summary>
/// ORG-10, ORG-12 : l'heure de l'organisation (ADR-0029). Les instants restent en UTC ; « aujourd'hui »,
/// le lendemain d'une échéance et les bornes d'un jour se calculent dans le fuseau de l'organisation.
/// Une date du calendrier (échéance, date de revue) est rangée en base à minuit UTC de sa date :
/// <see cref="Today"/> suit cette convention, pour se comparer à elle sans conversion (ORG-11).
/// </summary>
public sealed class OrganisationClock(UtcClock clock, IServiceScopeFactory scopes, IConfiguration config, ILogger<OrganisationClock> log)
{
    public const string DefaultZone = "Europe/Paris";

    /// <summary>Le fuseau relu en base au plus toutes les 30 secondes, et aussitôt après un réglage (<see cref="Invalidate"/>).</summary>
    private static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(30);

    private readonly Lock gate = new();
    private Snapshot? cache;

    private sealed record Snapshot(TimeZoneInfo Zone, string Id, string? Problem, DateTime ReadAt);

    /// <summary>ORG-10 : valeur initiale, à la mise à niveau : <c>Discovery:TimeZone</c> s'il est réglé, sinon Europe/Paris.</summary>
    public static string InitialZone(IConfiguration config) =>
        string.IsNullOrWhiteSpace(config["Discovery:TimeZone"]) ? DefaultZone : config["Discovery:TimeZone"]!.Trim();

    /// <summary>Un fuseau connu du système, ou null.</summary>
    public static TimeZoneInfo? Find(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        try { return TimeZoneInfo.FindSystemTimeZoneById(id.Trim()); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException) { return null; }
    }

    /// <summary>Date du jour dans <paramref name="zone"/>, à minuit UTC (convention des dates du calendrier).</summary>
    public static DateTime TodayIn(TimeZoneInfo zone, DateTime utcNow) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), zone).Date, DateTimeKind.Utc);

    /// <summary>
    /// Instant UTC où commence le jour <paramref name="day"/> dans <paramref name="zone"/> : minuit, ou la première
    /// demi-heure qui existe quand l'heure d'été saute minuit.
    /// </summary>
    public static DateTime StartOfDayIn(TimeZoneInfo zone, DateTime day) => AtIn(zone, day, TimeSpan.Zero);

    /// <summary>Instant UTC de l'heure <paramref name="time"/> du jour <paramref name="day"/> dans <paramref name="zone"/> (heure sautée : la suivante qui existe).</summary>
    public static DateTime AtIn(TimeZoneInfo zone, DateTime day, TimeSpan time)
    {
        var local = DateTime.SpecifyKind(day.Date + time, DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(local)) local = local.AddMinutes(30);
        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    /// <summary>ORG-18 : dernier passage, au plus tard <paramref name="utcNow"/>, de l'heure <paramref name="time"/> dans <paramref name="zone"/>.</summary>
    public static DateTime LastOccurrenceIn(TimeZoneInfo zone, TimeSpan time, DateTime utcNow)
    {
        var today = TodayIn(zone, utcNow);
        var at = AtIn(zone, today, time);
        return at <= utcNow ? at : AtIn(zone, today.AddDays(-1), time);
    }

    /// <summary>Le fuseau de l'organisation lu en base, pour le code qui n'a que la base (calcul des SLA, ORG-15) ; UTC s'il est introuvable.</summary>
    public static async Task<TimeZoneInfo> ZoneAsync(AppDbContext db) =>
        Find(await db.OrganisationSettings.AsNoTracking().Select(s => s.TimeZone).FirstOrDefaultAsync() ?? DefaultZone) ?? TimeZoneInfo.Utc;

    public TimeZoneInfo Zone => Read().Zone;
    public string ZoneId => Read().Id;
    /// <summary>ORG-10 : motif quand le fuseau réglé est introuvable sur ce système (Santé « Dégradé »), sinon null.</summary>
    public string? Problem => Read().Problem;

    public DateTime UtcNow => DateTime.SpecifyKind(clock.UtcNow, DateTimeKind.Utc);
    /// <summary>L'heure qu'il est pour l'organisation.</summary>
    public DateTime LocalNow => Local(UtcNow);
    /// <summary>ORG-12 : la date du jour de l'organisation, à minuit UTC.</summary>
    public DateTime Today => TodayIn(Zone, UtcNow);
    /// <summary>ORG-12 : l'année en cours pour l'organisation (année des références, SOC-01).</summary>
    public int Year => LocalNow.Year;

    public DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
    /// <summary>ORG-12 : début, en UTC, d'un jour du calendrier de l'organisation.</summary>
    public DateTime StartOfDayUtc(DateTime day) => StartOfDayIn(Zone, day);

    /// <summary>Après un réglage : relire le fuseau à la prochaine lecture.</summary>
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
                // Base pas encore prête (démarrage) : la valeur initiale, relue bientôt.
                log.LogDebug(ex, "Fuseau de l'organisation non lu en base");
                id = InitialZone(config);
            }
            var zone = Find(id);
            string? problem = null;
            if (zone is null)
            {
                problem = $"Fuseau de l'organisation introuvable sur ce système : « {id} ». Les dates sont calculées en UTC " +
                          "jusqu'à ce qu'il soit corrigé (Administration › Organisation) ou que l'image porte la base des fuseaux (tzdata).";
                log.LogWarning("Fuseau de l'organisation introuvable : {Zone}", id);
                zone = TimeZoneInfo.Utc;
            }
            return cache = new Snapshot(zone, id, problem, UtcNow);
        }
    }
}

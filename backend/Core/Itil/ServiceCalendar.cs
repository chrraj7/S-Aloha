using System.Globalization;
using System.Text.RegularExpressions;

namespace SAloha.Api.Core.Itil;

/// <summary>
/// SLM-14: structured service hours of a service — working days (1 = Monday … 7 = Sunday), opening hours,
/// public holidays and time zone. Without days or hours: 24 hours a day and 7 days a week. All SLA times are counted
/// in these hours (INC-22). Pure functions, tested without a database.
/// </summary>
public sealed partial class ServiceCalendar
{
    public static readonly ServiceCalendar AlwaysOpen = new([], null, null, [], TimeZoneInfo.Utc);

    private readonly HashSet<DayOfWeek> _days;
    private readonly TimeSpan? _open, _close;
    private readonly HashSet<DateOnly> _holidays;
    private readonly TimeZoneInfo _zone;

    private ServiceCalendar(HashSet<DayOfWeek> days, TimeSpan? open, TimeSpan? close, HashSet<DateOnly> holidays, TimeZoneInfo zone)
    {
        _days = days; _open = open; _close = close; _holidays = holidays; _zone = zone;
    }

    /// <summary>Always open: neither working days, nor opening hours, nor public holidays.</summary>
    public bool IsAlwaysOpen => _days.Count == 0 && _open is null && _holidays.Count == 0;

    [GeneratedRegex(@"^([01]\d|2[0-3]):[0-5]\d$")] private static partial Regex Time();

    /// <summary>
    /// Reads and checks the input: days "1,2,3,4,5", hours "HH:mm" (opening before closing, both or neither), public
    /// holidays "YYYY-MM-DD" separated by spaces, commas or line breaks, IANA time zone; without a time zone,
    /// <paramref name="fallback"/> (the organisation's, ORG-15), failing that UTC.
    /// </summary>
    public static (ServiceCalendar? Calendar, string? Error) Parse(string? days, string? open, string? close, string? holidays, string? zone,
        TimeZoneInfo? fallback = null)
    {
        var set = new HashSet<DayOfWeek>();
        foreach (var d in (days ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!int.TryParse(d, out var n) || n is < 1 or > 7) return (null, $"Invalid working day: “{d}” (1 = Monday … 7 = Sunday).");
            set.Add((DayOfWeek)(n % 7));
        }
        bool hasOpen = !string.IsNullOrWhiteSpace(open), hasClose = !string.IsNullOrWhiteSpace(close);
        if (hasOpen != hasClose) return (null, "Fill in the opening and closing times, or neither.");
        TimeSpan? o = null, c = null;
        if (hasOpen)
        {
            if (!Time().IsMatch(open!.Trim()) || !Time().IsMatch(close!.Trim())) return (null, "Times in HH:mm format (e.g. 08:00).");
            o = TimeSpan.Parse(open.Trim(), CultureInfo.InvariantCulture); c = TimeSpan.Parse(close.Trim(), CultureInfo.InvariantCulture);
            if (c <= o) return (null, "The closing time must follow the opening time.");
        }
        var hol = new HashSet<DateOnly>();
        foreach (var h in (holidays ?? "").Split([',', ' ', '\n', '\r', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (!DateOnly.TryParseExact(h, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return (null, $"Invalid public holiday: “{h}” (format YYYY-MM-DD).");
            hol.Add(date);
        }
        TimeZoneInfo tz;
        try { tz = string.IsNullOrWhiteSpace(zone) ? fallback ?? TimeZoneInfo.Utc : TimeZoneInfo.FindSystemTimeZoneById(zone.Trim()); }
        catch (Exception) { return (null, $"Unknown time zone: “{zone}” (e.g. Europe/Paris, Indian/Antananarivo)."); }
        return (new ServiceCalendar(set, o, c, hol, tz), null);
    }

    /// <summary>Open range of a local day, or null if the service is closed that day.</summary>
    private (DateTime From, DateTime To)? Window(DateTime localDay)
    {
        if (_holidays.Contains(DateOnly.FromDateTime(localDay))) return null;
        if (_days.Count > 0 && !_days.Contains(localDay.DayOfWeek)) return null;
        return (localDay + (_open ?? TimeSpan.Zero), localDay + (_close ?? TimeSpan.FromDays(1)));
    }

    private DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _zone);
    private DateTime Utc(DateTime local)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        // Nonexistent local time (move to summer time): the instant that follows.
        while (_zone.IsInvalidTime(local)) local = local.AddMinutes(30);
        return TimeZoneInfo.ConvertTimeToUtc(local, _zone);
    }

    /// <summary>UTC instant reached after <paramref name="duration"/> of service hours from <paramref name="startUtc"/>.</summary>
    public DateTime Add(DateTime startUtc, TimeSpan duration)
    {
        if (IsAlwaysOpen || duration <= TimeSpan.Zero) return startUtc + duration;
        var cur = Local(startUtc);
        var left = duration;
        for (var i = 0; i < 3660; i++)   // ten years of calendar at most: a calendar without an open day does not loop
        {
            if (Window(cur.Date) is { } w && cur < w.To)
            {
                if (cur < w.From) cur = w.From;
                var available = w.To - cur;
                if (left <= available) return Utc(cur + left);
                left -= available;
            }
            cur = cur.Date.AddDays(1);
        }
        return startUtc + duration;
    }

    /// <summary>Service hours elapsed between two UTC instants (time spent On hold, INC-22).</summary>
    public TimeSpan Between(DateTime fromUtc, DateTime toUtc)
    {
        if (toUtc <= fromUtc) return TimeSpan.Zero;
        if (IsAlwaysOpen) return toUtc - fromUtc;
        DateTime cur = Local(fromUtc), end = Local(toUtc);
        var total = TimeSpan.Zero;
        for (var i = 0; i < 3660 && cur < end; i++)
        {
            if (Window(cur.Date) is { } w)
            {
                var a = cur > w.From ? cur : w.From;
                var b = end < w.To ? end : w.To;
                if (b > a) total += b - a;
            }
            cur = cur.Date.AddDays(1);
        }
        return total;
    }
}

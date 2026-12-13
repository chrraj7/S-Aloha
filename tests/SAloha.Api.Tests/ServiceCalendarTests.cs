using SAloha.Api.Core.Itil;

namespace SAloha.Api.Tests;

/// <summary>SLM-14: structured service hours (pure functions, without a database).</summary>
public class ServiceCalendarTests
{
    private static ServiceCalendar Cal(string days = "1,2,3,4,5", string? open = "08:00", string? close = "18:00",
        string holidays = "", string? zone = null)
    {
        var (c, error) = ServiceCalendar.Parse(days, open, close, holidays, zone);
        Assert.Null(error);
        return c!;
    }

    private static DateTime Utc(int y, int mo, int d, int h, int mi = 0) => new(y, mo, d, h, mi, 0, DateTimeKind.Utc);

    [Fact]
    public void Scenario_SLM_14_Friday_17_00_plus_24_service_hours_gives_Wednesday_11_00()
    {
        // 16/10/2026 is a Friday: 1 h Friday + 10 h Monday + 10 h Tuesday + 3 h Wednesday.
        Assert.Equal(Utc(2026, 10, 21, 11), Cal().Add(Utc(2026, 10, 16, 17), TimeSpan.FromHours(24)));
    }

    [Fact]
    public void Outside_hours_the_count_starts_from_the_next_opening_and_skips_holidays()
    {
        // Saturday 10:00: nothing before Monday 08:00; Monday 19/10 public holiday → Tuesday 08:00 + 2 h.
        Assert.Equal(Utc(2026, 10, 20, 10), Cal(holidays: "2026-10-19").Add(Utc(2026, 10, 17, 10), TimeSpan.FromHours(2)));
        // Before opening on a working day: start at 08:00.
        Assert.Equal(Utc(2026, 10, 16, 9), Cal().Add(Utc(2026, 10, 16, 6), TimeSpan.FromHours(1)));
    }

    [Fact]
    public void Without_a_calendar_24_7_and_whole_days_without_hours()
    {
        Assert.True(ServiceCalendar.AlwaysOpen.IsAlwaysOpen);
        Assert.Equal(Utc(2026, 10, 18, 5), ServiceCalendar.AlwaysOpen.Add(Utc(2026, 10, 17, 5), TimeSpan.FromHours(24)));
        // Working days without hours: whole days, weekend excluded.
        Assert.Equal(Utc(2026, 10, 19, 12), Cal(open: null, close: null).Add(Utc(2026, 10, 16, 12), TimeSpan.FromHours(24)));
    }

    [Fact]
    public void Between_counts_only_the_service_hours()
    {
        // Friday 17:00 → Monday 09:00: 1 h + 1 h.
        Assert.Equal(TimeSpan.FromHours(2), Cal().Between(Utc(2026, 10, 16, 17), Utc(2026, 10, 19, 9)));
        Assert.Equal(TimeSpan.Zero, Cal().Between(Utc(2026, 10, 17, 9), Utc(2026, 10, 17, 12)));   // Saturday
        Assert.Equal(TimeSpan.FromHours(3), ServiceCalendar.AlwaysOpen.Between(Utc(2026, 10, 17, 9), Utc(2026, 10, 17, 12)));
    }

    [Fact]
    public void Time_zone_and_summer_time()
    {
        // Paris (UTC+2 in October): 09:00 local = 07:00 UTC.
        var paris = Cal(zone: "Europe/Paris");
        Assert.Equal(Utc(2026, 10, 16, 7), paris.Add(Utc(2026, 10, 16, 4), TimeSpan.FromHours(1)));
        // Friday 23/10, 18:00 local (closed); winter time on 25/10: Monday 26, 08:00 local = 07:00 UTC, + 1 h.
        Assert.Equal(Utc(2026, 10, 26, 8), paris.Add(Utc(2026, 10, 23, 16), TimeSpan.FromHours(1)));
        // Service open 24 h on a day of the switch to summer time (29/03/2026, 02:00 → 03:00): no exception.
        var always = Cal(days: "1,2,3,4,5,6,7", open: "00:00", close: "23:59", zone: "Europe/Paris");
        _ = always.Add(Utc(2026, 3, 29, 0, 30), TimeSpan.FromHours(3));
    }

    [Theory]
    [InlineData("8", null, null, "", null)]
    [InlineData("1", "08:00", null, "", null)]
    [InlineData("1", "18:00", "08:00", "", null)]
    [InlineData("1", "8h", "18h", "", null)]
    [InlineData("1", null, null, "25/12/2026", null)]
    [InlineData("1", null, null, "", "Mars/Olympus")]
    public void Invalid_entries_refused(string days, string? open, string? close, string holidays, string? zone)
    {
        var (c, error) = ServiceCalendar.Parse(days, open, close, holidays, zone);
        Assert.Null(c);
        Assert.NotNull(error);
    }
}

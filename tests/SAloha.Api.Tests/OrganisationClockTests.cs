using SAloha.Api.Core.Itil;
using SAloha.Api.Core.Organisation;
using SAloha.Api.Modules.ServiceRequestManagement;

namespace SAloha.Api.Tests;

/// <summary>ORG-10, ORG-12, ORG-15, ORG-18: the organisation's time (pure functions, without a database).</summary>
public class OrganisationClockTests
{
    private static readonly TimeZoneInfo Papeete = TimeZoneInfo.FindSystemTimeZoneById("Pacific/Tahiti");   // UTC−10
    private static readonly TimeZoneInfo Noumea = TimeZoneInfo.FindSystemTimeZoneById("Pacific/Noumea");    // UTC+11
    private static readonly TimeZoneInfo Paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    private static DateTime Utc(int y, int mo, int d, int h = 0, int mi = 0) => new(y, mo, d, h, mi, 0, DateTimeKind.Utc);

    [Fact]
    public void ORG_12_in_Papeete_at_14_00_on_7_December_it_is_still_the_7th()
    {
        // 2026-12-08 00:00 UTC = 7 December, 14:00 in Papeete: the UTC day is already the 8th.
        Assert.Equal(Utc(2026, 12, 7), OrganisationClock.TodayIn(Papeete, Utc(2026, 12, 8, 0)));
        Assert.Equal(Utc(2026, 12, 8), OrganisationClock.TodayIn(Papeete, Utc(2026, 12, 8, 10)));
        Assert.Equal(DateTimeKind.Utc, OrganisationClock.TodayIn(Papeete, Utc(2026, 12, 8)).Kind);
    }

    [Fact]
    public void ORG_12_in_Noumea_the_next_day_starts_at_13_00_UTC()
    {
        Assert.Equal(Utc(2026, 12, 7), OrganisationClock.TodayIn(Noumea, Utc(2026, 12, 7, 12, 59)));
        Assert.Equal(Utc(2026, 12, 8), OrganisationClock.TodayIn(Noumea, Utc(2026, 12, 7, 13, 0)));
    }

    [Fact]
    public void ORG_12_a_day_starts_at_midnight_organisation_time()
    {
        Assert.Equal(Utc(2026, 12, 6, 23), OrganisationClock.StartOfDayIn(Paris, Utc(2026, 12, 7)));   // winter, UTC+1
        Assert.Equal(Utc(2026, 7, 6, 22), OrganisationClock.StartOfDayIn(Paris, Utc(2026, 7, 7)));     // summer, UTC+2
        Assert.Equal(Utc(2026, 12, 7, 10), OrganisationClock.StartOfDayIn(Papeete, Utc(2026, 12, 7)));
    }

    [Fact]
    public void ORG_12_when_summer_time_skips_midnight_the_day_starts_at_the_first_hour_that_exists()
    {
        // Fictitious time zone, UTC−3; on 8 March, midnight jumps straight to 01:00 (UTC−2).
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(new DateTime(2000, 1, 1), new DateTime(2099, 12, 31), TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 3, 8),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 1, 0, 0), 11, 1));
        var zone = TimeZoneInfo.CreateCustomTimeZone("Essai/Minuit", TimeSpan.FromHours(-3), "Essai", "Essai", "Essai été", [rule]);
        Assert.Equal(Utc(2026, 3, 8, 3), OrganisationClock.StartOfDayIn(zone, Utc(2026, 3, 8)));   // 1 h locale, UTC−2
    }

    [Fact]
    public void ORG_18_the_summary_of_the_day_is_the_last_occurrence_of_the_set_time()
    {
        var at = new TimeSpan(7, 30, 0);
        // 07:00 in Paris (06:00 UTC): the last 07:30 is the one of the day before.
        Assert.Equal(Utc(2026, 12, 6, 6, 30), OrganisationClock.LastOccurrenceIn(Paris, at, Utc(2026, 12, 7, 6, 0)));
        Assert.Equal(Utc(2026, 12, 7, 6, 30), OrganisationClock.LastOccurrenceIn(Paris, at, Utc(2026, 12, 7, 6, 30)));
        Assert.Equal(Utc(2026, 12, 7, 17, 30), OrganisationClock.LastOccurrenceIn(Papeete, at, Utc(2026, 12, 8, 0)));
    }

    [Fact]
    public void ORG_10_an_unknown_time_zone_is_not_found()
    {
        Assert.Null(OrganisationClock.Find("Mars/Olympus"));
        Assert.Null(OrganisationClock.Find(""));
        Assert.NotNull(OrganisationClock.Find("Indian/Antananarivo"));
    }

    [Fact]
    public void ORG_15_a_service_without_a_time_zone_counts_in_the_organisation_s()
    {
        // Open from 08:00 to 18:00; 07:00 UTC = 08:00 in Paris in winter: one service hour ends at 08:00 UTC.
        var (organisation, e1) = ServiceCalendar.Parse("1,2,3,4,5", "08:00", "18:00", "", null, Paris);
        Assert.Null(e1);
        Assert.Equal(Utc(2026, 12, 7, 8), organisation!.Add(Utc(2026, 12, 7, 7), TimeSpan.FromHours(1)));
        // Without a fallback time zone (old behaviour): 07:00 UTC is before the 08:00 UTC opening.
        var (utc, e2) = ServiceCalendar.Parse("1,2,3,4,5", "08:00", "18:00", "", null);
        Assert.Null(e2);
        Assert.Equal(Utc(2026, 12, 7, 9), utc!.Add(Utc(2026, 12, 7, 7), TimeSpan.FromHours(1)));
        // A time zone specific to the service always wins.
        var (own, _) = ServiceCalendar.Parse("1,2,3,4,5", "08:00", "18:00", "", "Pacific/Tahiti", Paris);
        Assert.Equal(Utc(2026, 12, 7, 19), own!.Add(Utc(2026, 12, 7, 18), TimeSpan.FromHours(1)));
    }

    [Fact]
    public void ORG_11_a_request_due_date_entered_as_a_day_runs_until_midnight_organisation_time()
    {
        bool Overdue(TimeZoneInfo zone, DateTime due, DateTime now)
        {
            var today = OrganisationClock.TodayIn(zone, now);
            return new ServiceRequest { Status = "In progress", DueDate = due }.IsOverdue(today, OrganisationClock.StartOfDayIn(zone, today));
        }
        // Entered day (midnight UTC): to the west, not overdue on the same day; to the east, not overdue before the next day.
        Assert.False(Overdue(Papeete, Utc(2026, 12, 7), Utc(2026, 12, 8, 9, 59)));   // 7 December, 23:59 in Papeete
        Assert.True(Overdue(Papeete, Utc(2026, 12, 7), Utc(2026, 12, 8, 10)));
        Assert.False(Overdue(Noumea, Utc(2026, 12, 7), Utc(2026, 12, 7, 12, 59)));   // 7 December, 23:59 in Nouméa
        Assert.True(Overdue(Noumea, Utc(2026, 12, 7), Utc(2026, 12, 7, 13)));
        // Computed instant (template's target time): 7 December, 19:00 in Papeete; overdue from the 8th, midnight in Papeete.
        Assert.False(Overdue(Papeete, Utc(2026, 12, 8, 5), Utc(2026, 12, 8, 9, 59)));
        Assert.True(Overdue(Papeete, Utc(2026, 12, 8, 5), Utc(2026, 12, 8, 10)));
    }
}

using Tafarina.Api.Core.Itil;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Modules.ServiceRequestManagement;

namespace Tafarina.Api.Tests;

/// <summary>ORG-10, ORG-12, ORG-15, ORG-18 : l'heure de l'organisation (fonctions pures, sans base).</summary>
public class OrganisationClockTests
{
    private static readonly TimeZoneInfo Papeete = TimeZoneInfo.FindSystemTimeZoneById("Pacific/Tahiti");   // UTC−10
    private static readonly TimeZoneInfo Noumea = TimeZoneInfo.FindSystemTimeZoneById("Pacific/Noumea");    // UTC+11
    private static readonly TimeZoneInfo Paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    private static DateTime Utc(int y, int mo, int d, int h = 0, int mi = 0) => new(y, mo, d, h, mi, 0, DateTimeKind.Utc);

    [Fact]
    public void ORG_12_a_Papeete_14_h_le_7_decembre_c_est_encore_le_7()
    {
        // 2026-12-08 00:00 UTC = 7 décembre, 14 h à Papeete : le jour UTC est déjà le 8.
        Assert.Equal(Utc(2026, 12, 7), OrganisationClock.TodayIn(Papeete, Utc(2026, 12, 8, 0)));
        Assert.Equal(Utc(2026, 12, 8), OrganisationClock.TodayIn(Papeete, Utc(2026, 12, 8, 10)));
        Assert.Equal(DateTimeKind.Utc, OrganisationClock.TodayIn(Papeete, Utc(2026, 12, 8)).Kind);
    }

    [Fact]
    public void ORG_12_a_Noumea_le_lendemain_commence_a_13_h_UTC()
    {
        Assert.Equal(Utc(2026, 12, 7), OrganisationClock.TodayIn(Noumea, Utc(2026, 12, 7, 12, 59)));
        Assert.Equal(Utc(2026, 12, 8), OrganisationClock.TodayIn(Noumea, Utc(2026, 12, 7, 13, 0)));
    }

    [Fact]
    public void ORG_12_un_jour_commence_a_minuit_heure_de_l_organisation()
    {
        Assert.Equal(Utc(2026, 12, 6, 23), OrganisationClock.StartOfDayIn(Paris, Utc(2026, 12, 7)));   // hiver, UTC+1
        Assert.Equal(Utc(2026, 7, 6, 22), OrganisationClock.StartOfDayIn(Paris, Utc(2026, 7, 7)));     // été, UTC+2
        Assert.Equal(Utc(2026, 12, 7, 10), OrganisationClock.StartOfDayIn(Papeete, Utc(2026, 12, 7)));
    }

    [Fact]
    public void ORG_12_quand_l_heure_d_ete_saute_minuit_le_jour_commence_a_la_premiere_heure_qui_existe()
    {
        // Fuseau fictif, UTC−3 ; le 8 mars, minuit passe directement à 1 h (UTC−2).
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(new DateTime(2000, 1, 1), new DateTime(2099, 12, 31), TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 3, 8),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 1, 0, 0), 11, 1));
        var zone = TimeZoneInfo.CreateCustomTimeZone("Essai/Minuit", TimeSpan.FromHours(-3), "Essai", "Essai", "Essai été", [rule]);
        Assert.Equal(Utc(2026, 3, 8, 3), OrganisationClock.StartOfDayIn(zone, Utc(2026, 3, 8)));   // 1 h locale, UTC−2
    }

    [Fact]
    public void ORG_18_le_resume_du_jour_est_le_dernier_passage_de_l_heure_reglee()
    {
        var at = new TimeSpan(7, 30, 0);
        // 7 h à Paris (6 h UTC) : le dernier 7 h 30 est celui de la veille.
        Assert.Equal(Utc(2026, 12, 6, 6, 30), OrganisationClock.LastOccurrenceIn(Paris, at, Utc(2026, 12, 7, 6, 0)));
        Assert.Equal(Utc(2026, 12, 7, 6, 30), OrganisationClock.LastOccurrenceIn(Paris, at, Utc(2026, 12, 7, 6, 30)));
        Assert.Equal(Utc(2026, 12, 7, 17, 30), OrganisationClock.LastOccurrenceIn(Papeete, at, Utc(2026, 12, 8, 0)));
    }

    [Fact]
    public void ORG_10_un_fuseau_inconnu_n_est_pas_trouve()
    {
        Assert.Null(OrganisationClock.Find("Mars/Olympus"));
        Assert.Null(OrganisationClock.Find(""));
        Assert.NotNull(OrganisationClock.Find("Indian/Antananarivo"));
    }

    [Fact]
    public void ORG_15_un_service_sans_fuseau_compte_dans_celui_de_l_organisation()
    {
        // Ouvert de 8 h à 18 h ; 7 h UTC = 8 h à Paris en hiver : une heure de service finit à 8 h UTC.
        var (organisation, e1) = ServiceCalendar.Parse("1,2,3,4,5", "08:00", "18:00", "", null, Paris);
        Assert.Null(e1);
        Assert.Equal(Utc(2026, 12, 7, 8), organisation!.Add(Utc(2026, 12, 7, 7), TimeSpan.FromHours(1)));
        // Sans fuseau de repli (ancien comportement) : 7 h UTC est avant l'ouverture de 8 h UTC.
        var (utc, e2) = ServiceCalendar.Parse("1,2,3,4,5", "08:00", "18:00", "", null);
        Assert.Null(e2);
        Assert.Equal(Utc(2026, 12, 7, 9), utc!.Add(Utc(2026, 12, 7, 7), TimeSpan.FromHours(1)));
        // Un fuseau propre au service l'emporte toujours.
        var (own, _) = ServiceCalendar.Parse("1,2,3,4,5", "08:00", "18:00", "", "Pacific/Tahiti", Paris);
        Assert.Equal(Utc(2026, 12, 7, 19), own!.Add(Utc(2026, 12, 7, 18), TimeSpan.FromHours(1)));
    }

    [Fact]
    public void ORG_11_une_echeance_de_demande_saisie_au_jour_court_jusqu_a_minuit_heure_de_l_organisation()
    {
        bool Overdue(TimeZoneInfo zone, DateTime due, DateTime now)
        {
            var today = OrganisationClock.TodayIn(zone, now);
            return new ServiceRequest { Status = "En cours", DueDate = due }.IsOverdue(today, OrganisationClock.StartOfDayIn(zone, today));
        }
        // Jour saisi (minuit UTC) : à l'ouest, pas de retard le jour même ; à l'est, pas de retard avant le lendemain.
        Assert.False(Overdue(Papeete, Utc(2026, 12, 7), Utc(2026, 12, 8, 9, 59)));   // 7 décembre, 23 h 59 à Papeete
        Assert.True(Overdue(Papeete, Utc(2026, 12, 7), Utc(2026, 12, 8, 10)));
        Assert.False(Overdue(Noumea, Utc(2026, 12, 7), Utc(2026, 12, 7, 12, 59)));   // 7 décembre, 23 h 59 à Nouméa
        Assert.True(Overdue(Noumea, Utc(2026, 12, 7), Utc(2026, 12, 7, 13)));
        // Instant calculé (délai du modèle) : 7 décembre, 19 h à Papeete ; en retard à partir du 8, minuit à Papeete.
        Assert.False(Overdue(Papeete, Utc(2026, 12, 8, 5), Utc(2026, 12, 8, 9, 59)));
        Assert.True(Overdue(Papeete, Utc(2026, 12, 8, 5), Utc(2026, 12, 8, 10)));
    }
}

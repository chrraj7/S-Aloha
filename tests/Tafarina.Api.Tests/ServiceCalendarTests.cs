using Tafarina.Api.Core.Itil;

namespace Tafarina.Api.Tests;

/// <summary>SLM-14 : heures de service structurées (fonctions pures, sans base).</summary>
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
    public void Scenario_SLM_14_vendredi_17_h_plus_24_h_de_service_donne_mercredi_11_h()
    {
        // 16/10/2026 est un vendredi : 1 h vendredi + 10 h lundi + 10 h mardi + 3 h mercredi.
        Assert.Equal(Utc(2026, 10, 21, 11), Cal().Add(Utc(2026, 10, 16, 17), TimeSpan.FromHours(24)));
    }

    [Fact]
    public void Hors_plage_le_decompte_part_de_l_ouverture_suivante_et_saute_les_feries()
    {
        // Samedi 10 h : rien avant lundi 8 h ; lundi 19/10 férié → mardi 8 h + 2 h.
        Assert.Equal(Utc(2026, 10, 20, 10), Cal(holidays: "2026-10-19").Add(Utc(2026, 10, 17, 10), TimeSpan.FromHours(2)));
        // Avant l'ouverture un jour ouvré : départ à 8 h.
        Assert.Equal(Utc(2026, 10, 16, 9), Cal().Add(Utc(2026, 10, 16, 6), TimeSpan.FromHours(1)));
    }

    [Fact]
    public void Sans_calendrier_24_7_et_jours_entiers_sans_plage()
    {
        Assert.True(ServiceCalendar.AlwaysOpen.IsAlwaysOpen);
        Assert.Equal(Utc(2026, 10, 18, 5), ServiceCalendar.AlwaysOpen.Add(Utc(2026, 10, 17, 5), TimeSpan.FromHours(24)));
        // Jours ouvrés sans plage : journées entières, week-end exclu.
        Assert.Equal(Utc(2026, 10, 19, 12), Cal(open: null, close: null).Add(Utc(2026, 10, 16, 12), TimeSpan.FromHours(24)));
    }

    [Fact]
    public void Between_compte_les_seules_heures_de_service()
    {
        // Vendredi 17 h → lundi 9 h : 1 h + 1 h.
        Assert.Equal(TimeSpan.FromHours(2), Cal().Between(Utc(2026, 10, 16, 17), Utc(2026, 10, 19, 9)));
        Assert.Equal(TimeSpan.Zero, Cal().Between(Utc(2026, 10, 17, 9), Utc(2026, 10, 17, 12)));   // samedi
        Assert.Equal(TimeSpan.FromHours(3), ServiceCalendar.AlwaysOpen.Between(Utc(2026, 10, 17, 9), Utc(2026, 10, 17, 12)));
    }

    [Fact]
    public void Fuseau_horaire_et_heure_d_ete()
    {
        // Paris (UTC+2 en octobre) : 9 h locale = 7 h UTC.
        var paris = Cal(zone: "Europe/Paris");
        Assert.Equal(Utc(2026, 10, 16, 7), paris.Add(Utc(2026, 10, 16, 4), TimeSpan.FromHours(1)));
        // Vendredi 23/10, 18 h locale (fermé) ; heure d'hiver le 25/10 : lundi 26, 8 h locale = 7 h UTC, + 1 h.
        Assert.Equal(Utc(2026, 10, 26, 8), paris.Add(Utc(2026, 10, 23, 16), TimeSpan.FromHours(1)));
        // Service ouvert 24 h sur un jour de passage à l'heure d'été (29/03/2026, 2 h → 3 h) : pas d'exception.
        var always = Cal(days: "1,2,3,4,5,6,7", open: "00:00", close: "23:59", zone: "Europe/Paris");
        _ = always.Add(Utc(2026, 3, 29, 0, 30), TimeSpan.FromHours(3));
    }

    [Fact]
    public void SLM_14_une_duree_de_service_se_mesure_en_UTC_aux_deux_changements_d_heure()
    {
        // #939 : service 24 h/24 avec un férié (donc pas « toujours ouvert »), P1 de 4 h créé la nuit du changement.
        // Avant la correction, la durée s'ajoutait en heure locale : une heure de trop ou de moins.
        var paris = Cal(days: "1,2,3,4,5,6,7", open: null, close: null, holidays: "2027-12-25", zone: "Europe/Paris");
        // Heure d'été, 28/03/2027 (2 h → 3 h locale) : 4 h réelles, 03:30 UTC (02:30 avant).
        Assert.Equal(Utc(2027, 3, 28, 3, 30), paris.Add(Utc(2027, 3, 27, 23, 30), TimeSpan.FromHours(4)));
        // Heure d'hiver, 25/10/2026 (3 h → 2 h locale) : 02:30 UTC (03:30 avant).
        Assert.Equal(Utc(2026, 10, 25, 2, 30), paris.Add(Utc(2026, 10, 24, 22, 30), TimeSpan.FromHours(4)));
        // Même mesure dans l'autre sens : 4 h de service entre les deux instants, ni 3 ni 5.
        Assert.Equal(TimeSpan.FromHours(4), paris.Between(Utc(2027, 3, 27, 23, 30), Utc(2027, 3, 28, 3, 30)));
        Assert.Equal(TimeSpan.FromHours(4), paris.Between(Utc(2026, 10, 24, 22, 30), Utc(2026, 10, 25, 2, 30)));
        // Une journée entière de service le jour du changement compte 23 h ou 25 h réelles.
        Assert.Equal(TimeSpan.FromHours(23), paris.Between(Utc(2027, 3, 27, 23), Utc(2027, 3, 28, 22)));
        Assert.Equal(TimeSpan.FromHours(25), paris.Between(Utc(2026, 10, 24, 22), Utc(2026, 10, 25, 23)));
    }

    [Theory]
    [InlineData("8", null, null, "", null)]
    [InlineData("1", "08:00", null, "", null)]
    [InlineData("1", "18:00", "08:00", "", null)]
    [InlineData("1", "8h", "18h", "", null)]
    [InlineData("1", null, null, "25/12/2026", null)]
    [InlineData("1", null, null, "", "Mars/Olympus")]
    public void Saisies_invalides_refusees(string days, string? open, string? close, string holidays, string? zone)
    {
        var (c, error) = ServiceCalendar.Parse(days, open, close, holidays, zone);
        Assert.Null(c);
        Assert.NotNull(error);
    }
}

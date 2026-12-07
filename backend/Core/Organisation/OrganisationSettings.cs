using System.ComponentModel.DataAnnotations;

namespace SAloha.Api.Core.Organisation;

/// <summary>
/// ORG-01, ORG-10 à ORG-18 : réglages de l'organisation, tenus par l'Admin dans Administration ›
/// Organisation (ADR-0029). Une seule ligne (<c>Id</c> = 1), comme la messagerie (ADM-60). Cette
/// étape porte l'heure ; l'identité (nom, logo, contact) suit.
/// </summary>
public class OrganisationSettings
{
    public int Id { get; set; } = 1;
    /// <summary>ORG-10 : fuseau de l'organisation, nom IANA (« Europe/Paris »).</summary>
    [MaxLength(64)] public string TimeZone { get; set; } = OrganisationClock.DefaultZone;
    /// <summary>ORG-16 : calendrier ouvré proposé à un nouveau service (mêmes formats que SLM-14).</summary>
    [MaxLength(20)] public string DefaultWorkingDays { get; set; } = "";
    [MaxLength(5)] public string? DefaultOpeningTime { get; set; }
    [MaxLength(5)] public string? DefaultClosingTime { get; set; }
    [MaxLength(2000)] public string DefaultHolidays { get; set; } = "";
    /// <summary>ORG-18 : heure d'envoi du résumé quotidien des courriels, « HH:mm », heure de l'organisation.</summary>
    [MaxLength(5)] public string DigestTime { get; set; } = "07:30";
    public DateTime? UpdatedAt { get; set; }
    [MaxLength(200)] public string? UpdatedBy { get; set; }
}

/// <summary>Saisie de l'Admin (Administration › Organisation, carte « Heure »).</summary>
public record OrganisationSettingsDto(string? TimeZone, string? DefaultWorkingDays, string? DefaultOpeningTime,
    string? DefaultClosingTime, string? DefaultHolidays, string? DigestTime);

/// <summary>Les réglages tels que l'Admin les voit, avec l'heure de l'organisation au moment de la lecture.</summary>
public record OrganisationSettingsView(string TimeZone, string DefaultWorkingDays, string? DefaultOpeningTime,
    string? DefaultClosingTime, string DefaultHolidays, string DigestTime, DateTime LocalNow, string? Problem,
    DateTime? UpdatedAt, string? UpdatedBy);

/// <summary>ORG-16 : calendrier ouvré par défaut, lu par le formulaire d'un nouveau service.</summary>
public record OrganisationCalendarView(string TimeZone, string WorkingDays, string? OpeningTime, string? ClosingTime, string Holidays);

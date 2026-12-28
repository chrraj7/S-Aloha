using System.ComponentModel.DataAnnotations;

namespace Tafarina.Api.Core.Organisation;

/// <summary>
/// ORG-01 à ORG-18 : réglages de l'organisation, tenus par l'Admin dans Administration ›
/// Organisation (ADR-0029). Une seule ligne (<c>Id</c> = 1), comme la messagerie (ADM-60) :
/// l'identité (nom, message, contact ; les logos à part, <see cref="OrganisationLogo"/>) et l'heure.
/// </summary>
public class OrganisationSettings
{
    public int Id { get; set; } = 1;
    /// <summary>ORG-03 : nom de l'organisation ; vide, l'interface dit « Tafarina » (ORG-02).</summary>
    [MaxLength(100)] public string Name { get; set; } = "";
    /// <summary>ORG-03 : nom court (titre de l'onglet, objet des courriels) ; vide, le nom.</summary>
    [MaxLength(20)] public string ShortName { get; set; } = "";
    /// <summary>ORG-06 : message de la page de connexion, texte brut.</summary>
    [MaxLength(300)] public string LoginMessage { get; set; } = "";
    /// <summary>ORG-06 : contact du support (courriel, téléphone, lien http(s)), chacun facultatif.</summary>
    [MaxLength(200)] public string SupportEmail { get; set; } = "";
    [MaxLength(40)] public string SupportPhone { get; set; } = "";
    [MaxLength(300)] public string SupportUrl { get; set; } = "";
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

/// <summary>
/// ORG-05 : un logo de l'organisation, pour le thème clair ou le sombre (<see cref="Theme"/>). Gardé en base, pas
/// dans le stockage S3, qui est facultatif ; servi par l'API avec son type, vérifié sur la signature du fichier.
/// </summary>
public class OrganisationLogo
{
    public const string Light = "clair", Dark = "sombre";
    public static readonly string[] Themes = [Light, Dark];

    [MaxLength(6)] public string Theme { get; set; } = Light;
    public byte[] Content { get; set; } = [];
    /// <summary><c>image/png</c> ou <c>image/webp</c>, lu sur la signature, jamais sur le nom du fichier.</summary>
    [MaxLength(20)] public string ContentType { get; set; } = "";
    /// <summary>Empreinte (SHA-256, 16 caractères) : la version du logo, pour le cache du navigateur.</summary>
    [MaxLength(16)] public string Hash { get; set; } = "";
    public int Width { get; set; }
    public int Height { get; set; }
    public DateTime UpdatedAt { get; set; }
    [MaxLength(200)] public string UpdatedBy { get; set; } = "";
}

/// <summary>
/// Saisie de l'Admin (Administration › Organisation). Un champ absent (null) reste inchangé : la carte
/// « Identité » et la carte « Heure » s'enregistrent chacune à part ; une valeur vide efface un champ facultatif.
/// </summary>
public record OrganisationSettingsDto(string? TimeZone, string? DefaultWorkingDays, string? DefaultOpeningTime,
    string? DefaultClosingTime, string? DefaultHolidays, string? DigestTime,
    string? Name = null, string? ShortName = null, string? LoginMessage = null,
    string? SupportEmail = null, string? SupportPhone = null, string? SupportUrl = null);

/// <summary>Présence et version (empreinte) des deux logos ; null : pas de logo.</summary>
public record OrganisationLogosView(string? Clair, string? Sombre);

/// <summary>ORG-06 : contact du support ; une valeur vide n'est pas affichée.</summary>
public record OrganisationSupportView(string Email, string Phone, string Url);

/// <summary>Les réglages tels que l'Admin les voit, avec l'heure de l'organisation au moment de la lecture.</summary>
public record OrganisationSettingsView(string TimeZone, string DefaultWorkingDays, string? DefaultOpeningTime,
    string? DefaultClosingTime, string DefaultHolidays, string DigestTime, DateTime LocalNow, string? Problem,
    DateTime? UpdatedAt, string? UpdatedBy, string Name = "", string ShortName = "", string LoginMessage = "",
    OrganisationSupportView? Support = null, OrganisationLogosView? Logos = null);

/// <summary>
/// ORG-07 : ce qui se lit sans connexion (page de connexion, application mobile) — le nom, le nom court (à défaut,
/// le nom), le message, le contact du support, la présence et la version des logos, et le fuseau ; rien d'autre.
/// </summary>
public record OrganisationPublicView(string TimeZone, string Name, string ShortName, string LoginMessage,
    OrganisationSupportView Support, OrganisationLogosView Logos);

/// <summary>ORG-16 : calendrier ouvré par défaut, lu par le formulaire d'un nouveau service.</summary>
public record OrganisationCalendarView(string TimeZone, string WorkingDays, string? OpeningTime, string? ClosingTime, string Holidays);

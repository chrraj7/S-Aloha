using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Records;

namespace Tafarina.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// Élément de configuration (ITIL, gestion de la configuration des
/// services) : composant à gérer pour délivrer un service. Le titre porte le nom du CI.
/// </summary>
public class ConfigurationItem : Record
{
    public static readonly string[] Statuses = ["Planifié", "En service", "Hors service", "Retiré"];
    /// <summary>Transitions permises (SOC-05, § 4 de la pratique) ; liste vide : statut final.</summary>
    public static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["Planifié"] = ["En service", "Retiré"],
        ["En service"] = ["Hors service", "Retiré"],
        ["Hors service"] = ["En service", "Retiré"],
        ["Retiré"] = [],
    };
    public static readonly string[] Types =
        ["Application", "Serveur", "Base de données", "Réseau", "Stockage", "Poste de travail", "Logiciel", "Autre", "Données"];
    /// <summary>CAR-02 : types qui portent un RTO, un RPO et la sensibilité RGPD (une application, un jeu de données).</summary>
    public static readonly string[] ContinuityTypes = ["Application", "Données"];
    /// <summary>CAR-15 : automatisation de la reconstruction, niveau de confiance de la fiche.</summary>
    public static readonly string[] Automations = ["Aucune", "Partielle", "Complète"];
    public static readonly string[] Confidences = ["Faible", "Moyen", "Élevé"];
    public static readonly string[] Environments = ["Production", "Recette", "Développement", "Autre"];
    /// <summary>Statuts où les champs « En service » du portefeuille et du matériel sont exigés (CFG-43, CFG-44).</summary>
    public static readonly string[] InOperation = ["En service", "Hors service"];
    /// <summary>Types qui portent une identification réseau et matérielle (§ 3.2, § 3.4).</summary>
    public static readonly string[] HardwareTypes = ["Serveur", "Réseau", "Stockage", "Poste de travail"];
    /// <summary>CFG-44 : types dont le constructeur, le numéro de série et l'emplacement sont exigés (un Serveur peut être une VM).</summary>
    public static readonly string[] PhysicalTypes = ["Réseau", "Stockage", "Poste de travail"];
    public static readonly string[] Criticalities = ["Vitale", "Majeure", "Standard", "Mineure"];
    public static readonly string[] AppLifecycles = ["Étude", "Développement", "Homologation", "En production", "Dépréciée", "Retirée"];

    /// <summary>CFG-15 : dernière attestation de la fiche par le propriétaire ou un gestionnaire.</summary>
    public DateTime? LastVerifiedAt { get; set; }
    [MaxLength(200)] public string? LastVerifiedBy { get; set; }
    [MaxLength(30)] public string CiType { get; set; } = "Autre";
    [MaxLength(20)] public string Environment { get; set; } = "Production";
    [MaxLength(150)] public string Location { get; set; } = "";

    // Identification technique (§ 3.2) : critères de rapprochement de la découverte (CFG-41).
    [MaxLength(45)] public string? IpAddress { get; set; }
    [MaxLength(17)] public string? MacAddress { get; set; }
    [MaxLength(150)] public string? OperatingSystem { get; set; }

    // Portefeuille applicatif (§ 3.3, CFG-43, CFG-48).
    [MaxLength(20)] public string? AppCode { get; set; }
    [MaxLength(100)] public string? BusinessUnit { get; set; }
    [MaxLength(10)] public string? BusinessOwnerType { get; set; }
    [MaxLength(200)] public string? BusinessOwnerId { get; set; }
    [MaxLength(250)] public string? BusinessOwnerDisplayName { get; set; }
    [MaxLength(10)] public string? TechnicalOwnerType { get; set; }
    [MaxLength(200)] public string? TechnicalOwnerId { get; set; }
    [MaxLength(250)] public string? TechnicalOwnerDisplayName { get; set; }
    [MaxLength(10)] public string? Criticality { get; set; }
    public int? RtoHours { get; set; }
    public int? RpoHours { get; set; }
    public bool GdprSensitive { get; set; }
    public bool Nis2Scope { get; set; }
    [MaxLength(30)] public string? AppLifecycle { get; set; }

    // Actifs matériels (§ 3.4, CFG-44, CFG-47).
    [MaxLength(100)] public string? Vendor { get; set; }
    [MaxLength(100)] public string? Model { get; set; }
    [MaxLength(100)] public string? SerialNumber { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public DateTime? WarrantyExpiry { get; set; }
    public DateTime? EndOfSupport { get; set; }

    // Fiche de reconstruction (CAR-15) : tenue par sa route propre, hors de la saisie du CI.
    public decimal? RebuildHours { get; set; }
    [MaxLength(150)] public string? RecoverySite { get; set; }
    /// <summary>Procédure de reconstruction : un article de connaissance.</summary>
    public int? ProcedureArticleId { get; set; }
    [MaxLength(10)] public string? RebuildAutomation { get; set; }
    [MaxLength(100)] public string? AutomationTool { get; set; }
    [MaxLength(10)] public string? RebuildConfidence { get; set; }

    /// <summary>CFG-16 : attributs propres au type (<see cref="CiAttributes"/>), en JSON.</summary>
    public Dictionary<string, string> Attributes { get; set; } = new();

    public List<CiRelationship> Outgoing { get; set; } = new();   // ce CI → autres
    public List<CiRelationship> Incoming { get; set; } = new();   // autres → ce CI
}

/// <summary>Relation orientée entre deux CI : « source » dépend de / héberge… « cible ».</summary>
public class CiRelationship
{
    public static readonly string[] Types = ["Dépend de", "Héberge", "Fait partie de", "Se connecte à", "Possède", "Lit", "Écrit"];
    /// <summary>CAR-03 : relations d'une application vers des données.</summary>
    public static readonly string[] DataTypes = ["Possède", "Lit", "Écrit"];

    /// <summary>
    /// Sens de propagation d'une panne (CFG-05, CAR-03). « Source dépend de / se connecte à
    /// cible » et « application possède / lit / écrit données » : la panne de la cible touche la
    /// source. « Source héberge / fait partie de cible » : la panne de la source touche la cible.
    /// </summary>
    public static bool FailureFlowsFromTarget(string type) => type is "Dépend de" or "Se connecte à" or "Possède" or "Lit" or "Écrit";

    /// <summary>
    /// CAR-03 : une relation de données va d'une Application vers des Données (400) ; des données ont au plus une
    /// application propriétaire (409). Code HTTP et message, ou null.
    /// </summary>
    public static async Task<(int Status, string Message)?> DataRefusalAsync(Tafarina.Api.Core.Data.AppDbContext db,
        ConfigurationItem source, ConfigurationItem target, string type)
    {
        if (!DataTypes.Contains(type)) return null;
        if (source.CiType != "Application" || target.CiType != "Données")
            return (400, $"« {type} » relie une application à des données : la source est de type Application, la cible de type Données.");
        if (type == "Possède")
        {
            var owner = await db.CiRelationships.Where(r => r.TargetId == target.Id && r.Type == "Possède" && r.SourceId != source.Id)
                .Select(r => r.Source!.Reference).FirstOrDefaultAsync();
            if (owner is not null) return (409, $"Ces données ont déjà une application propriétaire ({owner}).");
        }
        return null;
    }

    public int Id { get; set; }
    public int SourceId { get; set; }
    public ConfigurationItem? Source { get; set; }
    public int TargetId { get; set; }
    public ConfigurationItem? Target { get; set; }
    [MaxLength(30)] public string Type { get; set; } = "Dépend de";
}

public record ConfigurationItemDto(string Title, string? Description, string? Status,
    string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    string? CiType, string? Environment, string? Location, int? PerimeterId = null,
    string? IpAddress = null, string? MacAddress = null, string? OperatingSystem = null,
    string? AppCode = null, string? BusinessUnit = null,
    string? BusinessOwnerType = null, string? BusinessOwnerId = null, string? BusinessOwnerDisplayName = null,
    string? TechnicalOwnerType = null, string? TechnicalOwnerId = null, string? TechnicalOwnerDisplayName = null,
    string? Criticality = null, int? RtoHours = null, int? RpoHours = null,
    bool GdprSensitive = false, bool Nis2Scope = false, string? AppLifecycle = null,
    string? Vendor = null, string? Model = null, string? SerialNumber = null,
    DateTime? PurchaseDate = null, DateTime? WarrantyExpiry = null, DateTime? EndOfSupport = null,
    Dictionary<string, string?>? Attributes = null) : IRecordDto;

/// <summary>CFG-30 : fichier CSV à importer et périmètre d'accueil.</summary>
public record CiImportDto(string? Csv, int? PerimeterId = null);

public record CiRelationshipDto(string TargetReference, string Type);

/// <summary>CAR-17 : test de restauration d'un CI, enregistré par son propriétaire ou un gestionnaire.</summary>
public class RestorationTest
{
    public static readonly string[] Results = ["Réussi", "Échoué"];
    public int Id { get; set; }
    public int ConfigurationItemId { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public ConfigurationItem? ConfigurationItem { get; set; }
    /// <summary>Jour du test (minuit UTC, comme les autres dates sans heure).</summary>
    public DateTime TestedOn { get; set; }
    [MaxLength(10)] public string Result { get; set; } = "Réussi";
    [MaxLength(1000)] public string Comment { get; set; } = "";
    [MaxLength(200)] public string RecordedBy { get; set; } = "";
    [MaxLength(250)] public string RecordedByDisplayName { get; set; } = "";
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    /// <summary>
    /// SCM-06 : l'étape d'exercice qui a enregistré ce test, pour le remplacer si son issue est corrigée après la fin
    /// (SCM-18, #928) ; vide pour un test saisi sur le CI, ou enregistré avant cette colonne.
    /// </summary>
    public int? ExerciseStepId { get; set; }
}

/// <summary>CAR-15 : fiche de reconstruction saisie.</summary>
public record ReconstructionDto(decimal? RebuildHours, string? RecoverySite, int? ProcedureArticleId,
    string? Automation, string? AutomationTool, string? Confidence);

/// <summary>CAR-17 : test de restauration saisi.</summary>
public record RestorationTestDto(DateTime? TestedOn, string? Result, string? Comment);

using System.ComponentModel.DataAnnotations;
using Tafarina.Api.Core.Records;

namespace Tafarina.Api.Modules.ComplianceAssessment;

/// <summary>
/// Objectif de sécurité du Référentiel Cyber France (ReCyF) de l'ANSSI, qui
/// décline les mesures de l'article 21 de la directive NIS 2. Structure seule
/// (numéro, titre, pilier) : ADR-0012.
/// </summary>
public class SecurityObjective
{
    public int Id { get; set; }                                   // numéro 1 à 20
    [MaxLength(200)] public string Title { get; set; } = "";
    [MaxLength(20)] public string Pillar { get; set; } = "";      // Gouvernance, Protection, Défense, Résilience
    public List<SecurityRequirement> Requirements { get; set; } = new();
}

/// <summary>
/// Exigence du ReCyF. Le dépôt ne porte que sa structure (code, thématique,
/// cibles, n° des mesures ISO 27002 correspondantes selon la table de
/// correspondance de l'ANSSI, sans leurs intitulés) ; son <see cref="Text"/> est importé par
/// un administrateur depuis le document de l'ANSSI (ADR-0012).
/// </summary>
public class SecurityRequirement
{
    public int Id { get; set; }
    [MaxLength(20)] public string Code { get; set; } = "";        // ex. 5.B.4-EI/EE
    public int ObjectiveId { get; set; }
    public SecurityObjective? Objective { get; set; }
    [MaxLength(150)] public string Theme { get; set; } = "";
    public bool ForImportant { get; set; }                         // applicable aux entités importantes
    public bool ForEssential { get; set; }                         // applicable aux entités essentielles
    [MaxLength(300)] public string IsoControls { get; set; } = ""; // n° séparés par des espaces, sans intitulés
    public int Order { get; set; }
    public string? Text { get; set; }
    public DateTime? TextImportedAt { get; set; }
    /// <summary>NIS-27 : niveau de l'exigence (2 à 5), réglé par l'Admin ; vide par défaut.</summary>
    public int? Level { get; set; }
    /// <summary>
    /// NIS-22, NIS-26 : absente de la structure en vigueur. Gardée en base (des réponses
    /// peuvent la viser), elle n'est plus proposée aux évaluations non validées.
    /// </summary>
    public bool Retired { get; set; }
}

/// <summary>
/// NIS-26 : version du référentiel en vigueur — la structure embarquée (par défaut) ou une
/// structure importée par l'Admin, que l'alignement au démarrage ne touche plus (ADR-0028).
/// Une seule ligne.
/// </summary>
public class ReferentialState
{
    public int Id { get; set; } = 1;
    public bool Imported { get; set; }
    [MaxLength(100)] public string Version { get; set; } = ReferentialStore.Version;
    [MaxLength(200)] public string? ImportedBy { get; set; }
    public DateTime? ImportedAt { get; set; }
    /// <summary>Version embarquée à l'import : une version embarquée plus récente est signalée.</summary>
    [MaxLength(100)] public string? EmbeddedVersion { get; set; }
}

/// <summary>
/// Évaluation de conformité NIS 2 d'un périmètre (description) au regard du
/// ReCyF : une réponse notée 0 à 3 (ou « non applicable ») par exigence
/// applicable à la catégorie d'entité.
/// </summary>
public class Assessment : Record
{
    public static readonly string[] Statuses = ["Brouillon", "En cours", "Validée"];
    public const string Important = "Entité importante";
    public const string Essential = "Entité essentielle";
    public static readonly string[] Categories = [Important, Essential];

    [MaxLength(30)] public string EntityCategory { get; set; } = Important;
    [MaxLength(200)] public string? ValidatedBy { get; set; }
    public DateTime? ValidatedAt { get; set; }
    /// <summary>NIS-16 : prochaine évaluation (12 mois après la validation par défaut).</summary>
    public DateTime? NextAssessmentDate { get; set; }
    /// <summary>NIS-18 : version du référentiel évaluée.</summary>
    [MaxLength(100)] public string ReferentialVersion { get; set; } = ReferentialStore.Version;
    /// <summary>NIS-18 : exigences applicables figées à la validation (JSON) ; null tant que non validée.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string? FrozenRequirementsJson { get; set; }
    public List<AssessmentResponse> Responses { get; set; } = new();

    public bool Applies(SecurityRequirement r) => EntityCategory == Essential ? r.ForEssential : r.ForImportant;
}

/// <summary>Réponse à une exigence : score 0 (absent) à 3 (maîtrisé), ou non applicable.</summary>
public class AssessmentResponse
{
    public int Id { get; set; }
    public int AssessmentId { get; set; }
    public Assessment? Assessment { get; set; }
    public int RequirementId { get; set; }
    public SecurityRequirement? Requirement { get; set; }
    public int? Score { get; set; }
    public bool NotApplicable { get; set; }
    public string Justification { get; set; } = "";
    [MaxLength(200)] public string UpdatedBy { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// NIS-08 : preuve d'une réponse — un enregistrement relié (changement, article, CI…),
/// désigné comme un lien du socle ; référence et titre recopiés à l'ajout.
/// </summary>
public class AssessmentEvidence
{
    public int Id { get; set; }
    public int AssessmentId { get; set; }
    public Assessment? Assessment { get; set; }
    public int RequirementId { get; set; }
    [MaxLength(20)] public string TargetType { get; set; } = "";
    public int TargetId { get; set; }
    [MaxLength(30)] public string Reference { get; set; } = "";
    [MaxLength(200)] public string Title { get; set; } = "";
    /// <summary>NIS-25 : contenu figé d'une preuve calculée (état de la découverte) ; vide pour un lien.</summary>
    public string? Content { get; set; }
    [MaxLength(200)] public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public record AssessmentDto(string Title, string? Description, string? Status,
    string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    string? EntityCategory, int? PerimeterId = null, DateTime? NextAssessmentDate = null) : IRecordDto;

public record ResponseDto(int? Score, bool NotApplicable, string? Justification);
public record GapActionDto(string Code);
public record EvidenceDto(string Reference);
public record ReferentialImportDto(string Csv);
/// <summary>NIS-26 : fichier CSV ou XLSX encodé en base64, libellé de la version, aperçu seul ou enregistrement.</summary>
public record StructureImportDto(string? FileName, string? Content, string? Version, bool Preview);
public record LevelDto(int? Level);

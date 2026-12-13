using System.ComponentModel.DataAnnotations;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ComplianceAssessment;

/// <summary>
/// Security objective of ANSSI's Référentiel Cyber France (ReCyF), which sets out
/// the measures of article 21 of the NIS 2 directive. Structure only
/// (number, title, pillar): ADR-0012.
/// </summary>
public class SecurityObjective
{
    public int Id { get; set; }                                   // number 1 to 20
    [MaxLength(200)] public string Title { get; set; } = "";
    [MaxLength(20)] public string Pillar { get; set; } = "";      // Governance, Protection, Defence, Resilience
    public List<SecurityRequirement> Requirements { get; set; } = new();
}

/// <summary>
/// ReCyF requirement. The repository only carries its structure (code, theme, targets,
/// numbers of the corresponding ISO 27002 controls according to ANSSI's mapping table,
/// without their titles); its <see cref="Text"/> is imported by an administrator from
/// ANSSI's document (ADR-0012).
/// </summary>
public class SecurityRequirement
{
    public int Id { get; set; }
    [MaxLength(20)] public string Code { get; set; } = "";        // ex. 5.B.4-EI/EE
    public int ObjectiveId { get; set; }
    public SecurityObjective? Objective { get; set; }
    [MaxLength(150)] public string Theme { get; set; } = "";
    public bool ForImportant { get; set; }                         // applicable to important entities
    public bool ForEssential { get; set; }                         // applicable to essential entities
    [MaxLength(300)] public string IsoControls { get; set; } = ""; // numbers separated by spaces, without titles
    public int Order { get; set; }
    public string? Text { get; set; }
    public DateTime? TextImportedAt { get; set; }
    /// <summary>NIS-27: level of the requirement (2 to 5), set by the Admin; empty by default.</summary>
    public int? Level { get; set; }
    /// <summary>
    /// NIS-22, NIS-26: absent from the structure in force. Kept in the database (answers may
    /// target it), it is no longer offered to assessments that are not validated.
    /// </summary>
    public bool Retired { get; set; }
}

/// <summary>
/// NIS-26: version of the framework in force — the built-in structure (by default) or a
/// structure imported by the Admin, which the start-up alignment no longer touches (ADR-0028).
/// A single row.
/// </summary>
public class ReferentialState
{
    public int Id { get; set; } = 1;
    public bool Imported { get; set; }
    [MaxLength(100)] public string Version { get; set; } = ReferentialStore.Version;
    [MaxLength(200)] public string? ImportedBy { get; set; }
    public DateTime? ImportedAt { get; set; }
    /// <summary>Built-in version at the import: a newer built-in version is flagged.</summary>
    [MaxLength(100)] public string? EmbeddedVersion { get; set; }
}

/// <summary>
/// NIS 2 compliance assessment of a perimeter (description) against ReCyF: an
/// answer scored 0 to 3 (or "not applicable") for each requirement applicable to
/// the entity category.
/// </summary>
public class Assessment : Record
{
    public static readonly string[] Statuses = ["Draft", "In progress", "Validated"];
    public const string Important = "Important entity";
    public const string Essential = "Essential entity";
    public static readonly string[] Categories = [Important, Essential];

    [MaxLength(30)] public string EntityCategory { get; set; } = Important;
    [MaxLength(200)] public string? ValidatedBy { get; set; }
    public DateTime? ValidatedAt { get; set; }
    /// <summary>NIS-16: next assessment (12 months after validation by default).</summary>
    public DateTime? NextAssessmentDate { get; set; }
    /// <summary>NIS-18: version of the framework assessed.</summary>
    [MaxLength(100)] public string ReferentialVersion { get; set; } = ReferentialStore.Version;
    /// <summary>NIS-18: applicable requirements frozen on validation (JSON); null until validated.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string? FrozenRequirementsJson { get; set; }
    public List<AssessmentResponse> Responses { get; set; } = new();

    public bool Applies(SecurityRequirement r) => EntityCategory == Essential ? r.ForEssential : r.ForImportant;
}

/// <summary>Answer to a requirement: score 0 (absent) to 3 (controlled), or not applicable.</summary>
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
/// NIS-08: evidence for an answer — a linked record (change, article, CI…), named like
/// a link of the base; reference and title copied when added.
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
    /// <summary>NIS-25: frozen content of a computed piece of evidence (state of discovery); empty for a link.</summary>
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
/// <summary>NIS-26: CSV or XLSX file encoded in base64, version label, preview only or save.</summary>
public record StructureImportDto(string? FileName, string? Content, string? Version, bool Preview);
public record LevelDto(int? Level);

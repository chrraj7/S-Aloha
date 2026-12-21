using System.ComponentModel.DataAnnotations;
using SAloha.Api.Core.Records;
using SAloha.Api.Modules.ServiceLevelManagement;

namespace SAloha.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Exercice de reprise ou de crise (SCM-01), au registre de la continuité des services. La description du socle porte le
/// scénario ; le responsable du socle est l'organisateur, toujours un utilisateur.
/// </summary>
public class ContinuityExercise : Record
{
    public static readonly string[] Statuses = ["Planifié", "Préparé", "En cours", "Réalisé", "Clos", "Annulé"];
    /// <summary>Transitions permises (SOC-05, § 4 de la pratique) ; liste vide : statut final.</summary>
    public static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["Planifié"] = ["Préparé", "Annulé"],
        ["Préparé"] = ["En cours", "Réalisé", "Annulé"],
        ["En cours"] = ["Réalisé"],
        ["Réalisé"] = ["Clos"],
        ["Clos"] = [],
        ["Annulé"] = [],
    };
    public static readonly string[] Types = ["Reprise", "Crise"];
    public const string RealActivation = "Activation réelle";
    public static readonly string[] Formats = ["Sur table", "Simulation", "Grandeur réelle", RealActivation];
    public static readonly string[] ScenarioKinds =
    [
        "Rançongiciel ou destruction logique", "Perte d'un site", "Panne matérielle majeure",
        "Défaillance d'un fournisseur ou d'un opérateur", "Perte de l'annuaire ou des moyens d'administration",
        "Erreur humaine ou corruption de données", "Autre",
    ];

    [MaxLength(20)] public string Type { get; set; } = "Reprise";
    [MaxLength(20)] public string Format { get; set; } = "Sur table";
    [MaxLength(60)] public string ScenarioKind { get; set; } = "Autre";
    /// <summary>Date prévue (minuit UTC, comme les autres dates du calendrier) ; absente d'une activation réelle.</summary>
    public DateTime? PlannedOn { get; set; }
    /// <summary>Ce que l'exercice doit montrer ; exigé à la préparation.</summary>
    public string Objectives { get; set; } = "";
    /// <summary>SCM-09 : motif de l'annulation.</summary>
    [MaxLength(1000)] public string? CancellationReason { get; set; }

    public List<ExerciseParticipant> Participants { get; set; } = [];
    public List<ExerciseService> Services { get; set; } = [];
}

/// <summary>SCM-04 : participant d'un exercice, utilisateur ou groupe de l'annuaire.</summary>
public class ExerciseParticipant
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    [MaxLength(10)] public string PrincipalType { get; set; } = "User";
    [MaxLength(200)] public string PrincipalId { get; set; } = "";
    [MaxLength(250)] public string PrincipalDisplayName { get; set; } = "";
}

/// <summary>SCM-03 : service visé par un exercice.</summary>
public class ExerciseService
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public int ServiceId { get; set; }
    public ItService? Service { get; set; }
}

public record ExerciseParticipantDto(string? PrincipalType, string? PrincipalId, string? PrincipalDisplayName);

/// <summary>
/// Exercice saisi. <c>ServiceIds</c> et <c>Participants</c> remplacent les listes enregistrées ; absents d'une modification,
/// elles ne changent pas. Le scénario est la description du socle ; sans organisateur désigné, il ne change pas.
/// </summary>
public record ContinuityExerciseDto(
    string Title, string? Type, string? Format, string? ScenarioKind, DateTime? PlannedOn, string? Scenario, string? Objectives,
    string? CancellationReason, List<int>? ServiceIds, List<ExerciseParticipantDto>? Participants,
    string? Status, string? OwnerType, string? OwnerId, string? OwnerDisplayName, int? PerimeterId) : IRecordDto
{
    string? IRecordDto.Description => Scenario;
}

public record ExerciseServiceView(int Id, string Reference, string Title, string Criticality, int? RtoHours);
public record ExerciseParticipantView(string PrincipalType, string PrincipalId, string PrincipalDisplayName);

// Réponse de l'API (A2, ADR-0016) : un champ ajouté à l'entité n'est exposé qu'en l'ajoutant ici.
public record ContinuityExerciseView(
    string Type, string Format, string ScenarioKind, DateTime? PlannedOn, string Scenario, string Objectives, string? CancellationReason,
    IReadOnlyList<ExerciseServiceView> Services, IReadOnlyList<ExerciseParticipantView> Participants,
    int Id, int PerimeterId, string Reference, string Title, string Status, string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    string CreatedBy, string CreatedByDisplayName, DateTime CreatedAt, DateTime UpdatedAt)
{
    public static ContinuityExerciseView From(ContinuityExercise e) => new(
        e.Type, e.Format, e.ScenarioKind, e.PlannedOn, e.Description, e.Objectives, e.CancellationReason,
        e.Services.Where(s => s.Service is not null).OrderBy(s => s.Service!.Title)
            .Select(s => new ExerciseServiceView(s.ServiceId, s.Service!.Reference, s.Service.Title, s.Service.Criticality, s.Service.RtoHours)).ToList(),
        e.Participants.OrderBy(p => p.PrincipalDisplayName)
            .Select(p => new ExerciseParticipantView(p.PrincipalType, p.PrincipalId, p.PrincipalDisplayName)).ToList(),
        e.Id, e.PerimeterId, e.Reference, e.Title, e.Status, e.OwnerType, e.OwnerId, e.OwnerDisplayName,
        e.CreatedBy, e.CreatedByDisplayName, e.CreatedAt, e.UpdatedAt);
}

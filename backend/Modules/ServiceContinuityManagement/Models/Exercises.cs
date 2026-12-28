using System.ComponentModel.DataAnnotations;
using Tafarina.Api.Core.Records;
using Tafarina.Api.Modules.ServiceLevelManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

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
    public static readonly string[] Results = ["Atteint", "Partiellement atteint", "Non atteint"];
    /// <summary>SCM-05 : jour de la réalisation (minuit UTC), sa durée en heures et son résultat au regard des objectifs.</summary>
    public DateTime? PerformedOn { get; set; }
    public decimal? DurationHours { get; set; }
    [MaxLength(30)] public string? Result { get; set; }
    /// <summary>SCM-13, SCM-17 : instant de départ de l'opération (T0) et instant de sa fin ; null sans conduite.</summary>
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    /// <summary>SCM-18 : T0 saisi ou corrigé après coup.</summary>
    public bool StartEnteredAfterwards { get; set; }
    /// <summary>SCM-16 : incident majeur d'origine d'une activation réelle.</summary>
    public int? IncidentId { get; set; }
    /// <summary>SCM-08 : retour d'expérience, exigé à la clôture.</summary>
    public string? Feedback { get; set; }

    public List<ExerciseParticipant> Participants { get; set; } = [];
    public List<ExerciseService> Services { get; set; } = [];

    /// <summary>Reprise à un format mesuré : elle a un plan d'exécution (SCM-12) et porte des mesures.</summary>
    public bool Measured => Type == "Reprise" && Format != "Sur table";
}

/// <summary>SCM-04 : participant d'un exercice, utilisateur ou groupe de l'annuaire.</summary>
public class ExerciseParticipant
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    [MaxLength(10)] public string PrincipalType { get; set; } = "User";
    [MaxLength(200)] public string PrincipalId { get; set; } = "";
    [MaxLength(250)] public string PrincipalDisplayName { get; set; } = "";
    /// <summary>Présence, notée à la réalisation ; null tant qu'elle ne l'est pas.</summary>
    public bool? Present { get; set; }
}

/// <summary>SCM-03 : service visé par un exercice.</summary>
public class ExerciseService
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public int ServiceId { get; set; }
    public ItService? Service { get; set; }
    /// <summary>SCM-05 : temps de reprise mesuré et perte de données constatée, en heures, à un format mesuré.</summary>
    public decimal? RecoveryHours { get; set; }
    public decimal? DataLossHours { get; set; }
    /// <summary>
    /// SCM-14 : reprise prononcée en cours d'opération — instant, par qui et à quel titre, complète ou partielle (avec ce qui
    /// reste) ; instant de remise en état, la fin de la dernière étape de la carte du service, quand la reprise est complète.
    /// </summary>
    public DateTime? RecoveredAt { get; set; }
    [MaxLength(100)] public string? RecoveredBy { get; set; }
    [MaxLength(200)] public string? RecoveredByDisplayName { get; set; }
    [MaxLength(40)] public string? RecoveredAs { get; set; }
    public bool Partial { get; set; }
    [MaxLength(500)] public string? RecoveryComment { get; set; }
    public DateTime? RestoredAt { get; set; }
    /// <summary>SCM-14 : service qu'on renonce à reprendre, et son motif.</summary>
    public bool NotRecovered { get; set; }
    [MaxLength(500)] public string? NotRecoveredReason { get; set; }
    /// <summary>SCM-18 : instant de reprise saisi après coup.</summary>
    public bool EnteredAfterwards { get; set; }
    /// <summary>
    /// SCM-20 : durée estimée de reconstruction du service (CAR-18) relevée à la réalisation, pour s'y comparer ; incomplète
    /// quand une durée manquait alors sur sa carte.
    /// </summary>
    public decimal? EstimatedHours { get; set; }
    public bool EstimateIncomplete { get; set; }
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

public record ExerciseServiceView(int Id, string Reference, string Title, string Criticality, int? RtoHours, int? RpoHours, decimal? RecoveryHours, decimal? DataLossHours,
    decimal? EstimatedHours, IReadOnlyList<string> Gaps,
    DateTime? RecoveredAt, string? RecoveredByDisplayName, string? RecoveredAs, bool Partial, string? RecoveryComment, DateTime? RestoredAt,
    int? ValidationMinutes, bool NotRecovered, string? NotRecoveredReason, bool EnteredAfterwards);
public record ExerciseParticipantView(string PrincipalType, string PrincipalId, string PrincipalDisplayName, bool? Present);

// Réponse de l'API (A2, ADR-0016) : un champ ajouté à l'entité n'est exposé qu'en l'ajoutant ici.
public record ContinuityExerciseView(
    string Type, string Format, string ScenarioKind, DateTime? PlannedOn, string Scenario, string Objectives, string? CancellationReason,
    DateTime? PerformedOn, decimal? DurationHours, string? Result, string? Feedback, DateTime? StartedAt, DateTime? EndedAt, bool StartEnteredAfterwards,
    int? IncidentId,
    IReadOnlyList<ExerciseServiceView> Services, IReadOnlyList<ExerciseParticipantView> Participants,
    int Id, int PerimeterId, string Reference, string Title, string Status, string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    string CreatedBy, string CreatedByDisplayName, DateTime CreatedAt, DateTime UpdatedAt)
{
    public static ContinuityExerciseView From(ContinuityExercise e) => new(
        e.Type, e.Format, e.ScenarioKind, e.PlannedOn, e.Description, e.Objectives, e.CancellationReason,
        e.PerformedOn, e.DurationHours, e.Result, e.Feedback, e.StartedAt, e.EndedAt, e.StartEnteredAfterwards,
        e.IncidentId,
        e.Services.Where(s => s.Service is not null).OrderBy(s => s.Service!.Title)
            .Select(s => new ExerciseServiceView(s.ServiceId, s.Service!.Reference, s.Service.Title, s.Service.Criticality, s.Service.RtoHours, s.Service.RpoHours, s.RecoveryHours, s.DataLossHours,
                s.EstimatedHours, ExerciseMeasures.Gaps(s),
                s.RecoveredAt, s.RecoveredByDisplayName ?? s.RecoveredBy, s.RecoveredAs, s.Partial, s.RecoveryComment, s.RestoredAt,
                s.RecoveredAt is { } at && s.RestoredAt is { } ready ? (int)Math.Round((at - ready).TotalMinutes) : null,
                s.NotRecovered, s.NotRecoveredReason, s.EnteredAfterwards)).ToList(),
        e.Participants.OrderBy(p => p.PrincipalDisplayName)
            .Select(p => new ExerciseParticipantView(p.PrincipalType, p.PrincipalId, p.PrincipalDisplayName, p.Present)).ToList(),
        e.Id, e.PerimeterId, e.Reference, e.Title, e.Status, e.OwnerType, e.OwnerId, e.OwnerDisplayName,
        e.CreatedBy, e.CreatedByDisplayName, e.CreatedAt, e.UpdatedAt);
}

/// <summary>
/// SCM-12 : étape du plan d'exécution d'une Reprise mesurée — un CI des cartes des services visés, ou une action libre
/// (sans CI). La durée prévue, la procédure et le site de secours sont recopiés de la fiche de reconstruction du CI (CAR-15)
/// quand le plan est dressé.
/// </summary>
public class ExerciseStep
{
    public const string Todo = "À faire";
    public const string Excluded = "Sans objet";
    public static readonly string[] Statuses = [Todo, "En cours", "Faite", "En échec", Excluded, "Non réalisée"];
    /// <summary>Rang d'une action libre dans sa vague : après les étapes des CI.</summary>
    public const int FreePosition = 10_000;

    public int Id { get; set; }
    public int ExerciseId { get; set; }
    /// <summary>Le CI de l'étape ; null pour une action libre, ou si le CI a été supprimé depuis.</summary>
    public int? ConfigurationItemId { get; set; }
    /// <summary>Périmètre du CI : qui ne le voit pas lit « CI d'un autre périmètre » (CAR-08).</summary>
    public int? CiPerimeterId { get; set; }
    [MaxLength(250)] public string Title { get; set; } = "";
    public int Wave { get; set; } = 1;
    public int Position { get; set; }
    /// <summary>La vague réunit les CI d'un cycle de dépendances : aucun ordre entre eux.</summary>
    public bool InCycle { get; set; }
    public decimal? PlannedHours { get; set; }
    public int? ProcedureArticleId { get; set; }
    [MaxLength(250)] public string? ProcedureTitle { get; set; }
    [MaxLength(200)] public string? RecoverySite { get; set; }
    [MaxLength(200)] public string? AssigneeId { get; set; }
    [MaxLength(250)] public string? AssigneeDisplayName { get; set; }
    [MaxLength(20)] public string Status { get; set; } = Todo;
    /// <summary>Motif d'une étape écartée du champ (Sans objet).</summary>
    [MaxLength(500)] public string? ExclusionReason { get; set; }
    /// <summary>Services visés dont la carte porte ce CI.</summary>
    public int[] ServiceIds { get; set; } = [];
    /// <summary>CI à reconstruire avant celui-ci, parmi ceux du plan.</summary>
    public int[] Prerequisites { get; set; } = [];
    /// <summary>
    /// SCM-06 : le test de restauration du CI a-t-il été enregistré à la réalisation ? Faux quand qui l'a enregistrée
    /// n'en avait pas le droit sur ce CI (« test non enregistré ») ; null tant qu'il n'y a rien à enregistrer.
    /// </summary>
    public bool? TestRecorded { get; set; }
    /// <summary>SCM-13 : premier lancement et dernière fin de l'étape, tentatives lancées, compte qui l'a terminée.</summary>
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int Attempts { get; set; }
    [MaxLength(200)] public string? FinishedBy { get; set; }
    /// <summary>SCM-13 : ajoutée en cours d'opération ; avec un CI, c'est une dépendance découverte.</summary>
    public bool AddedDuringOperation { get; set; }
    /// <summary>SCM-13 : lancée avant que ses prérequis soient Faits.</summary>
    public bool BeforePrerequisites { get; set; }
    /// <summary>SCM-18 : instants saisis ou corrigés après coup.</summary>
    public bool EnteredAfterwards { get; set; }
    /// <summary>
    /// SCM-17 : durée réelle d'une étape Faite, relevée à la fin de l'opération ; au-delà du seuil réglé (SCM-27), elle est
    /// « À revoir » sur la fiche de reconstruction du CI, jusqu'à ce que qui peut modifier le CI la retienne ou l'écarte.
    /// </summary>
    public decimal? MeasuredHours { get; set; }
    [MaxLength(20)] public string? DurationReview { get; set; }
    [MaxLength(200)] public string? DurationReviewedBy { get; set; }
    public const string ToReview = "À revoir";
}

/// <summary>SCM-17 : durée mesurée retenue comme durée de reconstruction du CI (<c>Retain</c>), ou écartée.</summary>
public record DurationReviewDto(bool Retain);

/// <summary>SCM-14 : reprise d'un service prononcée (instant facultatif : maintenant), ou « non repris » avec son motif.</summary>
public record ServiceRecoveryDto(DateTime? RecoveredAt, decimal? DataLossHours, string? Comment, bool? NotRecovered, string? Reason);
/// <summary>
/// SCM-16 : activation réelle ouverte depuis un incident majeur. Services visés : par défaut, celui de l'incident. T0 : par
/// défaut, la création de l'incident ; autre, avec un motif.
/// </summary>
public record ExerciseActivationDto(List<int>? ServiceIds, DateTime? StartedAt, string? Reason, string? ScenarioKind);
/// <summary>SCM-17 : fin de l'opération, avec son résultat.</summary>
public record ExerciseFinishDto(string? Result, List<RealizedPresenceDto>? Presences = null);
/// <summary>SCM-18 : T0 corrigé, avec son motif.</summary>
public record ExerciseStartCorrectionDto(DateTime? StartedAt, string? Reason);
/// <summary>SCM-18 : instants d'une étape saisis ou corrigés après coup ; <c>Outcome</c> (Faite, En échec) pose aussi son issue.</summary>
public record ExerciseStepTimesDto(DateTime? StartedAt, DateTime? EndedAt, string? Outcome);

/// <summary>
/// SCM-15 : entrée du journal d'une opération, horodatée et signée. Elle ne se modifie ni ne se retire ; celles que
/// Tafarina inscrit de lui-même (départ, étape en échec ou lancée avant ses prérequis) sont marquées automatiques.
/// </summary>
public class ExerciseLogEntry
{
    public static readonly string[] Kinds = ["Décision", "Fait marquant", "Difficulté", "Point de situation"];

    public long Id { get; set; }
    public int ExerciseId { get; set; }
    public DateTime At { get; set; }
    [MaxLength(20)] public string Kind { get; set; } = "Fait marquant";
    [MaxLength(2000)] public string Text { get; set; } = "";
    [MaxLength(100)] public string Author { get; set; } = "";
    [MaxLength(200)] public string AuthorDisplayName { get; set; } = "";
    public bool Automatic { get; set; }
    /// <summary>SCM-18 : entrée datée après coup.</summary>
    public bool EnteredAfterwards { get; set; }
}

/// <summary>Entrée du journal ; <c>At</c> : son instant, quand elle se saisit après coup (SCM-18).</summary>
public record ExerciseLogEntryDto(string? Kind, string? Text, DateTime? At = null);
public record ExerciseLogEntryView(long Id, DateTime At, string Kind, string Text, string Author, string AuthorDisplayName, bool Automatic, bool EnteredAfterwards)
{
    public static ExerciseLogEntryView From(ExerciseLogEntry l) => new(l.Id, l.At, l.Kind, l.Text, l.Author, l.AuthorDisplayName, l.Automatic, l.EnteredAfterwards);
}

/// <summary>SCM-05 : réalisation sans conduite. Mesures par service et issue par étape : à un format mesuré seulement.</summary>
public record ExerciseRealizationDto(DateTime? PerformedOn, decimal? DurationHours, string? Result,
    List<RealizedPresenceDto>? Presences, List<RealizedServiceDto>? Services, List<RealizedStepDto>? Steps);
public record RealizedPresenceDto(string? PrincipalType, string? PrincipalId, bool Present);
/// <summary>SCM-04 : présences corrigées par l'Admin après la réalisation, avec leur motif.</summary>
public record PresenceCorrectionDto(List<RealizedPresenceDto>? Presences, string? Reason);
public record RealizedServiceDto(int ServiceId, decimal? RecoveryHours, decimal? DataLossHours);
public record RealizedStepDto(int StepId, string? Outcome);

/// <summary>SCM-12 : action libre ajoutée au plan.</summary>
public record ExerciseStepDto(string? Title, int? Wave, decimal? PlannedHours, string? AssigneeId, string? AssigneeDisplayName, int? ConfigurationItemId = null);

/// <summary>
/// SCM-12 : étape modifiée — intervenant, mise hors champ (<c>Excluded</c>, avec son motif) ; titre, vague et durée prévue
/// d'une action libre seulement. Un champ absent ne change pas ; un intervenant vide le retire.
/// </summary>
public record ExerciseStepUpdateDto(string? AssigneeId, string? AssigneeDisplayName, bool? Excluded, string? ExclusionReason,
    string? Title, int? Wave, decimal? PlannedHours);

public record ExerciseStepView(int Id, int? ConfigurationItemId, string Title, bool Hidden, bool Free, int Wave, bool InCycle, decimal? PlannedHours,
    int? ProcedureArticleId, string? ProcedureTitle, string? RecoverySite, string? AssigneeId, string? AssigneeDisplayName, string Status,
    string? ExclusionReason, IReadOnlyList<int> ServiceIds, bool? TestRecorded, DateTime? StartedAt, DateTime? EndedAt, int Attempts,
    bool AddedDuringOperation, bool BeforePrerequisites, IReadOnlyList<string> FailedPrerequisites, bool EnteredAfterwards, decimal? MeasuredHours,
    string? DurationReview);

/// <summary>
/// SCM-07 : constat d'un exercice et sa suite — une amélioration, un problème ou un changement relié, ou accepté avec un
/// motif s'il est Mineur.
/// </summary>
public class ExerciseFinding
{
    public static readonly string[] Severities = ["Mineur", "Majeur"];
    public const string Accepted = "Accepté";
    /// <summary>Suite par type d'enregistrement relié.</summary>
    public static readonly Dictionary<string, string> FollowUps = new() { ["improvement"] = "Amélioration", ["problem"] = "Problème", ["change"] = "Changement" };

    public int Id { get; set; }
    public int ExerciseId { get; set; }
    [MaxLength(500)] public string Text { get; set; } = "";
    [MaxLength(10)] public string Severity { get; set; } = "Mineur";
    /// <summary>La suite donnée : Amélioration, Problème, Changement ou Accepté ; null tant que le constat n'en a pas.</summary>
    [MaxLength(20)] public string? FollowUp { get; set; }
    [MaxLength(20)] public string? LinkedType { get; set; }
    public int? LinkedId { get; set; }
    [MaxLength(20)] public string? LinkedReference { get; set; }
    [MaxLength(500)] public string? AcceptanceReason { get; set; }
    [MaxLength(100)] public string CreatedBy { get; set; } = "";
    [MaxLength(200)] public string CreatedByDisplayName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// SCM-07 : constat saisi ou modifié. <c>LinkedReference</c> relie un problème, un changement ou une amélioration existants ;
/// <c>Accepted</c> accepte un constat Mineur, avec son motif, ou retire la suite s'il vaut faux. Un champ absent ne change pas.
/// </summary>
public record ExerciseFindingDto(string? Text, string? Severity, string? LinkedReference, bool? Accepted, string? AcceptanceReason);

public record ExerciseFindingView(int Id, string Text, string Severity, string? FollowUp, string? LinkedType, int? LinkedId, string? LinkedReference,
    string? AcceptanceReason, string CreatedBy, string CreatedByDisplayName, DateTime CreatedAt)
{
    public static ExerciseFindingView From(ExerciseFinding f) => new(f.Id, f.Text, f.Severity, f.FollowUp, f.LinkedType, f.LinkedId, f.LinkedReference,
        f.AcceptanceReason, f.CreatedBy, f.CreatedByDisplayName, f.CreatedAt);
}

/// <summary>SCM-08 : clôture, avec le retour d'expérience.</summary>
public record ExerciseClosureDto(string? Feedback);

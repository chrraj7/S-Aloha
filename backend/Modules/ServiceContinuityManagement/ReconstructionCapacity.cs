using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceConfigurationManagement;
using Tafarina.Api.Modules.ServiceLevelManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>Niveau de préparation d'un service (SCM-34) et ce qui lui manque pour le niveau suivant.</summary>
public record ServiceReadiness(int Id, string Reference, string Title, string Criticality, int PerimeterId, int? RtoHours, int? RpoHours,
    decimal? EstimatedHours, int Level, string LevelName, IReadOnlyList<string> Missing)
{
    /// <summary>SCM-36 : gain d'indice du prochain niveau, à une décimale ; null au niveau 5, qui n'a pas de suivant.</summary>
    public decimal? NextLevelGain { get; init; }
    /// <summary>SCM-31 : la dernière épreuve du service — sa date, son format, le temps de reprise mesuré et ses écarts.</summary>
    public DateTime? LastProofOn { get; init; }
    public string? LastProofFormat { get; init; }
    public decimal? LastRecoveryHours { get; init; }
    public IReadOnlyList<string> Gaps { get; init; } = [];
    /// <summary>SCM-37 : le service est éprouvé, mais un changement ou un incident majeur est survenu depuis : preuve à confirmer.</summary>
    public bool ProofToConfirm { get; init; }
    /// <summary>CAR-19 : les périmètres des CI de sa carte, qui le rattachent à leur champ ; gardés pour le calcul, non rendus.</summary>
    [JsonIgnore] public IReadOnlySet<int> CiPerimeters { get; init; } = new HashSet<int>();

    /// <summary>Le service compte dans l'indice de ce périmètre : il y est rattaché, ou l'un de ses CI l'est.</summary>
    public bool CountsIn(int perimeter) => PerimeterId == perimeter || CiPerimeters.Contains(perimeter);
}

/// <summary>SCM-36 : niveau simulé d'un service.</summary>
public record SimulatedLevelDto(int? ServiceId, int? Level);

/// <summary>SCM-36 : simulation demandée, un ou plusieurs services portés à un niveau choisi.</summary>
public record CapacitySimulationDto(List<SimulatedLevelDto>? Levels);

/// <summary>
/// SCM-35 : objectif d'un périmètre, fixé par l'un de ses gestionnaires : un indice visé et une échéance. Une ligne par
/// périmètre ; elle garde qui l'a fixée et quand.
/// </summary>
public class ReconstructionCapacityTarget
{
    public int Id { get; set; }
    public int PerimeterId { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public Perimeter? Perimeter { get; set; }
    /// <summary>Indice visé, de 1 à 100.</summary>
    public int Index { get; set; }
    /// <summary>Jour de l'échéance (minuit UTC, comme les autres dates sans heure).</summary>
    public DateTime DueOn { get; set; }
    [MaxLength(200)] public string UpdatedBy { get; set; } = "";
    [MaxLength(250)] public string UpdatedByDisplayName { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>SCM-35 : objectif saisi.</summary>
public record CapacityTargetDto(int? Index, DateTime? DueOn);

/// <summary>
/// SCM-35 : objectif lu, avec son écart : l'indice du moment moins l'indice visé (null sans service). Atteint quand l'indice
/// vaut au moins l'objectif ; en retard quand l'échéance est passée sans qu'il le soit.
/// </summary>
public record CapacityTargetView(int Index, DateTime DueOn, int? Gap, bool Reached, bool Overdue, string UpdatedBy, DateTime UpdatedAt)
{
    public static CapacityTargetView From(ReconstructionCapacityTarget t, int? index, DateTime today) => new(t.Index, t.DueOn,
        index - t.Index, index >= t.Index, t.DueOn < today && !(index >= t.Index),
        t.UpdatedByDisplayName.Length > 0 ? t.UpdatedByDisplayName : t.UpdatedBy, t.UpdatedAt);
}

/// <summary>
/// Pilotage de la capacité de reconstruction (F20, étapes 1a à 1d) : niveau de préparation de chaque service (SCM-34) et indice de
/// capacité de reconstruction (SCM-35). Tout se calcule sur la cartographie, sans rien saisir ; le niveau 5 (Éprouvé) se lit
/// de la dernière épreuve du service.
/// </summary>
public static class ReconstructionCapacity
{
    public static readonly string[] LevelNames = ["Non cartographié", "Cartographié", "Cadré", "Préparé", "Testé", "Éprouvé"];

    /// <summary>SCM-35 : poids fixes, décidés par le mainteneur le 2026-12-18.</summary>
    public static int Weight(string criticality) => criticality switch { "Élevée" => 3, "Moyenne" => 2, _ => 1 };

    private static string Hours(decimal h) => h.ToString("0.#", CultureInfo.GetCultureInfo("fr-FR"));

    /// <summary>
    /// SCM-34 : les niveaux sont cumulatifs, le premier manque arrête le calcul. Un CI d'un autre périmètre compte comme les
    /// autres (CAR-08), nommé « CI d'un autre périmètre » ; une carte tronquée plafonne le service au niveau 2.
    /// </summary>
    public static ServiceReadiness Of(ItService s, Resilience.Preparation p, LastProof? proof = null, DateTime? today = null, bool toConfirm = false)
    {
        ServiceReadiness At(int level, IReadOnlyList<string> missing) => new(s.Id, s.Reference, s.Title, s.Criticality, s.PerimeterId,
            s.RtoHours, s.RpoHours, p.Plan.EstimatedHours, level, LevelNames[level], missing)
        {
            LastProofOn = proof?.PerformedOn, LastProofFormat = proof?.Format, LastRecoveryHours = proof?.RecoveryHours, Gaps = proof?.Gaps ?? [],
            ProofToConfirm = level == 5 && toConfirm,
        };

        if (p.Count == 0) return At(0, ["Aucun CI sur la carte du service (CAR-05)."]);
        if (s.RtoHours is null || s.RpoHours is null) return At(1, ["RTO et RPO cibles du service à fixer (CAR-04)."]);
        if (p.Truncated) return At(2, [$"Carte tronquée au-delà de {CmdbMap.MaxNodes} nœuds, le service compris (CAR-05) : le niveau est plafonné à 2."]);

        var missing = new List<string>();
        if (p.Plan.Cycle.Count > 0) missing.Add($"Cycle de dépendances, aucun ordre de reconstruction : {string.Join(", ", p.Plan.Cycle)}.");
        else
        {
            if (p.Plan.MissingDurations.Count > 0) missing.Add($"Sans durée de reconstruction : {string.Join(", ", p.Plan.MissingDurations)}.");
            else if (p.Plan.ExceedsRto)
                missing.Add($"Durée estimée de {Hours(p.Plan.EstimatedHours!.Value)} h, au-delà du RTO cible ({s.RtoHours} h).");
        }
        if (p.MissingProcedures.Count > 0) missing.Add($"Sans procédure de reconstruction : {string.Join(", ", p.MissingProcedures)}.");
        if (missing.Count > 0) return At(2, missing);

        if (p.Untested.Count > 0)
            return At(3, [$"Sans test de restauration réussi depuis moins de 12 mois : {string.Join(", ", p.Untested)}."]);
        // Niveau 5 : la dernière épreuve fait foi — de moins de 12 mois, reprise complète, dans le RTO et le RPO cibles.
        if (proof is null) return At(4, ["Aucune épreuve : une Reprise à un format mesuré, de moins de 12 mois, dont la reprise du service est complète."]);
        var day = $"{proof.PerformedOn:dd/MM/yyyy}";
        if (proof.PerformedOn <= (today ?? DateTime.UtcNow.Date).AddMonths(-12)) return At(4, [$"Dernière épreuve trop ancienne ({day}, {proof.Reference}) : plus de 12 mois."]);
        if (proof.NotRecovered) return At(4, [$"Dernière épreuve ({day}, {proof.Reference}) : le service n'a pas été repris."]);
        if (!proof.Complete) return At(4, [$"Dernière épreuve ({day}, {proof.Reference}) : reprise partielle, elle ne vaut pas preuve."]);
        var offTarget = new List<string>();
        if (proof.RecoveryHours > s.RtoHours) offTarget.Add($"temps de reprise mesuré de {Hours(proof.RecoveryHours!.Value)} h, au-delà du RTO cible ({s.RtoHours} h)");
        if (proof.DataLossHours > s.RpoHours) offTarget.Add($"perte de données constatée de {Hours(proof.DataLossHours!.Value)} h, au-delà du RPO cible ({s.RpoHours} h)");
        if (offTarget.Count > 0) return At(4, [$"Dernière épreuve hors cible ({day}, {proof.Reference}) : {string.Join(" ; ", offTarget)}."]);
        return At(5, []);
    }

    /// <summary>
    /// Niveau de chaque service En service du champ, avec le gain d'indice de son prochain niveau (SCM-36) : ceux qui sont
    /// rattachés à l'un des périmètres ou que supporte l'un de leurs CI (comme CAR-19) ; tous quand
    /// <paramref name="perimeters"/> est null.
    /// </summary>
    public static async Task<List<ServiceReadiness>> RowsAsync(AppDbContext db, PerimeterScope scope, List<int>? perimeters, DateTime today)
    {
        var services = await db.Services.AsNoTracking().Where(s => s.Status == "En service").OrderBy(s => s.Title).ToListAsync();
        // SCM-34, SCM-37 : la dernière épreuve de chaque service, et ce qui est survenu depuis. Lues avant les cartes, pour que
        // chaque préparation devienne aussitôt une ligne : garder celles de tous les services épuisait la mémoire de l'API.
        var proofs = await ExerciseProofs.LastAsync(db, services.Select(s => s.Id).ToList());
        var causes = await ExerciseProofs.CausesAsync(db, proofs);
        var rows = await Resilience.PreparationAsync(db, scope, services, today, (s, p) =>
            perimeters is null || perimeters.Contains(s.PerimeterId) || p.Perimeters.Overlaps(perimeters)
                ? Of(s, p, proofs.GetValueOrDefault(s.Id), today, causes.GetValueOrDefault(s.Id) is { Count: > 0 }) with { CiPerimeters = p.Perimeters } : null);
        return WithGains(rows.OfType<ServiceReadiness>().ToList());
    }

    /// <summary>
    /// SCM-35 : 100 × Σ (poids × niveau) / (5 × Σ poids), arrondi à l'entier ; null (« sans objet ») sans service.
    /// </summary>
    public static int? Index(IEnumerable<ServiceReadiness> services)
    {
        var list = services.ToList();
        if (list.Count == 0) return null;
        var weights = list.Sum(s => Weight(s.Criticality));
        return (int)Math.Round(100m * list.Sum(s => Weight(s.Criticality) * s.Level) / (5m * weights), MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// SCM-36 : chaque service avec le gain d'indice de son prochain niveau, 100 × poids / (5 × Σ poids), les poids étant ceux
    /// de tous les services du champ.
    /// </summary>
    public static List<ServiceReadiness> WithGains(IReadOnlyCollection<ServiceReadiness> services)
    {
        var weights = services.Sum(s => Weight(s.Criticality));
        return services.Select(s => s with
        {
            NextLevelGain = s.Level >= 5 ? null : Math.Round(100m * Weight(s.Criticality) / (5m * weights), 1, MidpointRounding.AwayFromZero),
        }).ToList();
    }

    /// <summary>SCM-36 : les mêmes services, ceux de <paramref name="levels"/> portés au niveau choisi ; rien n'est enregistré.</summary>
    public static List<ServiceReadiness> Simulate(IEnumerable<ServiceReadiness> services, IReadOnlyDictionary<int, int> levels) =>
        services.Select(s => levels.TryGetValue(s.Id, out var level) ? s with { Level = level, LevelName = LevelNames[level] } : s).ToList();

    /// <summary>SCM-35 : niveau moyen pondéré, Σ (poids × niveau) / Σ poids, à une décimale ; null sans service.</summary>
    public static decimal? WeightedLevel(IEnumerable<ServiceReadiness> services)
    {
        var list = services.ToList();
        if (list.Count == 0) return null;
        return Math.Round((decimal)list.Sum(s => Weight(s.Criticality) * s.Level) / list.Sum(s => Weight(s.Criticality)), 1,
            MidpointRounding.AwayFromZero);
    }
}

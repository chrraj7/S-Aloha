using System.Globalization;
using SAloha.Api.Modules.ServiceConfigurationManagement;
using SAloha.Api.Modules.ServiceLevelManagement;

namespace SAloha.Api.Modules.ServiceContinuityManagement;

/// <summary>Niveau de préparation d'un service (SCM-34) et ce qui lui manque pour le niveau suivant.</summary>
public record ServiceReadiness(int Id, string Reference, string Title, string Criticality, int PerimeterId, int? RtoHours, int? RpoHours,
    decimal? EstimatedHours, int Level, string LevelName, IReadOnlyList<string> Missing);

/// <summary>
/// Pilotage de la capacité de reconstruction (F20, étape 1a) : niveau de préparation de chaque service (SCM-34) et indice de
/// capacité de reconstruction (SCM-35). Tout se calcule sur la cartographie, sans rien saisir. Le niveau 5 (Éprouvé) attend
/// les exercices : aucun service ne l'atteint encore.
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
    public static ServiceReadiness Of(ItService s, Resilience.Preparation p)
    {
        ServiceReadiness At(int level, IReadOnlyList<string> missing) => new(s.Id, s.Reference, s.Title, s.Criticality, s.PerimeterId,
            s.RtoHours, s.RpoHours, p.Plan.EstimatedHours, level, LevelNames[level], missing);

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
        return At(4, ["Une épreuve de moins de 12 mois, reprise complète, dans le RTO et le RPO cibles (exercices à venir)."]);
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

    /// <summary>SCM-35 : niveau moyen pondéré, Σ (poids × niveau) / Σ poids, à une décimale ; null sans service.</summary>
    public static decimal? WeightedLevel(IEnumerable<ServiceReadiness> services)
    {
        var list = services.ToList();
        if (list.Count == 0) return null;
        return Math.Round((decimal)list.Sum(s => Weight(s.Criticality) * s.Level) / list.Sum(s => Weight(s.Criticality)), 1,
            MidpointRounding.AwayFromZero);
    }
}

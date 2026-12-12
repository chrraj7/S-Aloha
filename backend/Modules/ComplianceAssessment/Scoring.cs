namespace SAloha.Api.Modules.ComplianceAssessment;

/// <summary>
/// Calcul du score de conformité (règles NIS-10 à NIS-14,
/// docs/reference/practices/nis2-compliance.md). Fonctions pures : testées
/// sans base.
/// </summary>
public static class Scoring
{
    public const int Max = 3;

    public record Maturity(int Level, string Name);

    private static readonly Maturity[] Levels =
    [
        new(1, "Initial"), new(2, "Managed"), new(3, "Defined"), new(4, "Controlled and measured"), new(5, "Optimised")
    ];

    /// <summary>NIS-12 : niveau de maturité selon le pourcentage.</summary>
    public static Maturity MaturityOf(double percent) => percent switch
    {
        >= 90 => Levels[4],
        >= 75 => Levels[3],
        >= 50 => Levels[2],
        >= 25 => Levels[1],
        _ => Levels[0]
    };

    /// <summary>
    /// NIS-10/11 : Σ scores / (3 × nombre de réponses notées), en % arrondi au
    /// dixième ; null sans réponse notée (non applicable et sans réponse
    /// exclus). Appliqué tel quel à une thématique, un objectif, un pilier ou
    /// l'évaluation : c'est une moyenne pondérée par le nombre d'exigences
    /// notées, chaque exigence pèse autant.
    /// </summary>
    public static double? Percent(IEnumerable<int?> scores)
    {
        var valid = scores.Where(s => s.HasValue).Select(s => s!.Value).ToList();
        if (valid.Count == 0) return null;
        return Math.Round(valid.Sum() * 100.0 / (Max * valid.Count), 1);
    }

    public const string ByLevels = "Levels", ByThresholds = "Thresholds";

    /// <summary>Maturité retenue, règle appliquée, et exigences sans niveau quand une partie seulement en a.</summary>
    public record MaturityResult(Maturity? Maturity, string Rule, int WithoutLevel);

    /// <summary>
    /// NIS-28 : quand toutes les exigences applicables (hors « non applicable ») ont un niveau
    /// (NIS-27), la maturité est le plus haut niveau N dont toutes les exigences de niveau ≤ N
    /// sont notées 3 ; aucun niveau 2 tenu : 1 Initial. Sinon, les seuils de NIS-12 sur le
    /// pourcentage. Vide sans réponse notée (NIS-11).
    /// </summary>
    public static MaturityResult MaturityFor(double? percent, IEnumerable<(int? Level, int? Score, bool NotApplicable)> items)
    {
        var evaluated = items.Where(i => !i.NotApplicable).ToList();
        var withoutLevel = evaluated.Count(i => i.Level is null);
        if (evaluated.Count > 0 && withoutLevel == 0)
        {
            if (percent is null) return new(null, ByLevels, 0);
            var reached = 1;
            for (var n = 2; n <= Levels.Length; n++)
            {
                if (!evaluated.Where(i => i.Level <= n).All(i => i.Score == Max)) break;
                reached = n;
            }
            return new(Levels[reached - 1], ByLevels, 0);
        }
        return new(percent is null ? null : MaturityOf(percent.Value), ByThresholds,
            withoutLevel < evaluated.Count ? withoutLevel : 0);
    }

    /// <summary>NIS-13 : écart à la cible (3) d'une exigence notée.</summary>
    public static int Gap(int score) => Max - score;
}

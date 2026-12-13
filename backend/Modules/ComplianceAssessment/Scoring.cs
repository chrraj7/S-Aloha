namespace SAloha.Api.Modules.ComplianceAssessment;

/// <summary>
/// Computation of the compliance score (rules NIS-10 to NIS-14,
/// docs/reference/practices/nis2-compliance.md). Pure functions: tested
/// without a database.
/// </summary>
public static class Scoring
{
    public const int Max = 3;

    public record Maturity(int Level, string Name);

    private static readonly Maturity[] Levels =
    [
        new(1, "Initial"), new(2, "Managed"), new(3, "Defined"), new(4, "Controlled and measured"), new(5, "Optimised")
    ];

    /// <summary>NIS-12: maturity level according to the percentage.</summary>
    public static Maturity MaturityOf(double percent) => percent switch
    {
        >= 90 => Levels[4],
        >= 75 => Levels[3],
        >= 50 => Levels[2],
        >= 25 => Levels[1],
        _ => Levels[0]
    };

    /// <summary>
    /// NIS-10/11: Σ scores / (3 × number of scored answers), as a % rounded to one decimal;
    /// null without a scored answer (not applicable and unanswered excluded). Applied as it is
    /// to a theme, an objective, a pillar or the assessment: it is an average weighted by the
    /// number of scored requirements, each requirement weighs the same.
    /// </summary>
    public static double? Percent(IEnumerable<int?> scores)
    {
        var valid = scores.Where(s => s.HasValue).Select(s => s!.Value).ToList();
        if (valid.Count == 0) return null;
        return Math.Round(valid.Sum() * 100.0 / (Max * valid.Count), 1);
    }

    public const string ByLevels = "Levels", ByThresholds = "Thresholds";

    /// <summary>Maturity kept, rule applied, and requirements without a level when only some have one.</summary>
    public record MaturityResult(Maturity? Maturity, string Rule, int WithoutLevel);

    /// <summary>
    /// NIS-28: when every applicable requirement ("not applicable" excluded) has a level
    /// (NIS-27), the maturity is the highest level N whose requirements of level ≤ N are all
    /// scored 3; no level 2 met: 1 Initial. Otherwise, the thresholds of NIS-12 on the
    /// percentage. Empty without a scored answer (NIS-11).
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

    /// <summary>NIS-13: gap to the target (3) of a scored requirement.</summary>
    public static int Gap(int score) => Max - score;
}

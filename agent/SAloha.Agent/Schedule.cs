namespace SAloha.Agent;

/// <summary>
/// Rythme d'envoi (CFG-61) : un rapport au démarrage, puis à l'intervalle rendu par l'API
/// (24 heures par défaut, de 1 à 168) avec un aléa de 10 % ; sans réseau, de nouvelles
/// tentatives à délai croissant — 5 minutes, doublé jusqu'à 1 heure. Aucun relevé n'est mis en
/// file : chaque tentative envoie un relevé du moment, le seul gardé.
/// </summary>
public sealed class Schedule(Random? random = null)
{
    public static readonly TimeSpan FirstRetry = TimeSpan.FromMinutes(5), MaxRetry = TimeSpan.FromHours(1);
    public const int DefaultIntervalHours = 24, MinIntervalHours = 1, MaxIntervalHours = 168;
    public const double Jitter = 0.10;

    private readonly Random random = random ?? Random.Shared;
    private int failures;

    public int IntervalHours { get; private set; } = DefaultIntervalHours;

    /// <summary>Après un rapport accepté : l'intervalle de l'API, à 10 % près.</summary>
    public TimeSpan AfterSuccess(int? intervalHours)
    {
        failures = 0;
        if (intervalHours is >= MinIntervalHours and <= MaxIntervalHours) IntervalHours = intervalHours.Value;
        var interval = TimeSpan.FromHours(IntervalHours);
        return interval * (1 + Jitter * (2 * random.NextDouble() - 1));
    }

    /// <summary>Après un échec réseau ou serveur : 5, 10, 20, 40 minutes, puis 1 heure.</summary>
    public TimeSpan AfterFailure()
    {
        var delay = FirstRetry * Math.Pow(2, Math.Min(failures, 10));
        failures++;
        return delay < MaxRetry ? delay : MaxRetry;
    }

    /// <summary>
    /// 429 : le délai indiqué par l'API (<c>Retry-After</c>), une minute au moins ; sans
    /// indication, comme un échec.
    /// </summary>
    public TimeSpan AfterTooMany(TimeSpan? retryAfter) =>
        retryAfter is { } r ? (r < TimeSpan.FromMinutes(1) ? TimeSpan.FromMinutes(1) : r) : AfterFailure();
}

namespace SAloha.Agent;

/// <summary>
/// Sending pace (CFG-61): a report at start-up, then at the interval returned by the API
/// (24 hours by default, from 1 to 168) with 10 % jitter; without a network, new
/// attempts with an increasing delay — 5 minutes, doubled up to 1 hour. No reading is
/// queued: each attempt sends a reading of the moment, the only one kept.
/// </summary>
public sealed class Schedule(Random? random = null)
{
    public static readonly TimeSpan FirstRetry = TimeSpan.FromMinutes(5), MaxRetry = TimeSpan.FromHours(1);
    public const int DefaultIntervalHours = 24, MinIntervalHours = 1, MaxIntervalHours = 168;
    public const double Jitter = 0.10;

    private readonly Random random = random ?? Random.Shared;
    private int failures;

    public int IntervalHours { get; private set; } = DefaultIntervalHours;

    /// <summary>After an accepted report: the API's interval, within 10 %.</summary>
    public TimeSpan AfterSuccess(int? intervalHours)
    {
        failures = 0;
        if (intervalHours is >= MinIntervalHours and <= MaxIntervalHours) IntervalHours = intervalHours.Value;
        var interval = TimeSpan.FromHours(IntervalHours);
        return interval * (1 + Jitter * (2 * random.NextDouble() - 1));
    }

    /// <summary>After a network or server failure: 5, 10, 20, 40 minutes, then 1 hour.</summary>
    public TimeSpan AfterFailure()
    {
        var delay = FirstRetry * Math.Pow(2, Math.Min(failures, 10));
        failures++;
        return delay < MaxRetry ? delay : MaxRetry;
    }

    /// <summary>
    /// 429: the delay given by the API (<c>Retry-After</c>), one minute at least; without
    /// an indication, like a failure.
    /// </summary>
    public TimeSpan AfterTooMany(TimeSpan? retryAfter) =>
        retryAfter is { } r ? (r < TimeSpan.FromMinutes(1) ? TimeSpan.FromMinutes(1) : r) : AfterFailure();
}

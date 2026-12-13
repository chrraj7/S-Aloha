namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// CFG-47: end of support of an asset — the date of its record, or that of the end of support
/// reference data whose product appears in its system, manufacturer or model; the nearest wins.
/// Warranty state in the same way. "Near": less than 6 months.
/// </summary>
public static class Obsolescence
{
    public const string Passed = "End of support passed";
    public const string Near = "End of support near";
    public const string Supported = "Supported";
    public const string Unknown = "Not specified";
    public const string WarrantyExpired = "Expired";
    public const string WarrantyNear = "Expiring soon";
    public const string WarrantyCovered = "Under warranty";
    public static readonly TimeSpan Horizon = TimeSpan.FromDays(182);

    public record Support(string State, DateTime? Date, string? Source);

    public static Support Of(ConfigurationItem ci, IReadOnlyCollection<EndOfLifeRule> rules, DateTime today)
    {
        DateTime? date = ci.EndOfSupport?.Date;
        string? source = date is null ? null : "CI record";
        var text = $"{ci.OperatingSystem} {ci.Vendor} {ci.Model}";
        var rule = rules.Where(r => text.Contains(r.Product, StringComparison.OrdinalIgnoreCase))
            .OrderBy(r => r.EndOfSupport).FirstOrDefault();
        if (rule is not null && (date is null || rule.EndOfSupport < date)) (date, source) = (rule.EndOfSupport.Date, rule.Product);
        return new Support(State(date, today, Passed, Near, Supported), date, source);
    }

    public static string Warranty(ConfigurationItem ci, DateTime today) =>
        State(ci.WarrantyExpiry?.Date, today, WarrantyExpired, WarrantyNear, WarrantyCovered);

    private static string State(DateTime? date, DateTime today, string passed, string near, string ok) =>
        date is not { } d ? Unknown : d < today ? passed : d < today + Horizon ? near : ok;
}

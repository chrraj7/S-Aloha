using System.Globalization;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>Attribute defined for a CI type (CFG-16): API key, label, kind of value.</summary>
public record CiAttribute(string Key, string Label, string Kind = CiAttributes.Text);

/// <summary>
/// CFG-16: optional attributes specific to each CI type. The dedicated columns (identification,
/// application portfolio, hardware assets, § 3.2 to 3.4) are not among them.
/// </summary>
public static class CiAttributes
{
    public const string Text = "text", Number = "number", Url = "url";
    public const int MaxLength = 200;

    public static readonly Dictionary<string, CiAttribute[]> ByType = new()
    {
        ["Server"] = [new("cpu", "Processors (cores)", Number), new("memoryGb", "Memory (GB)", Number), new("diskGb", "Disk (GB)", Number),
                       new("hypervisor", "Hypervisor"), new("role", "Role")],
        ["Application"] = [new("version", "Version"), new("publisher", "Publisher"), new("url", "Address", Url), new("license", "Licence")],
        ["Database"] = [new("engine", "Engine"), new("version", "Version"), new("sizeGb", "Size (GB)", Number), new("instance", "Instance")],
        ["Network"] = [new("firmware", "Firmware"), new("ports", "Ports", Number), new("role", "Role")],
        ["Storage"] = [new("capacityTb", "Capacity (TB)", Number), new("protocol", "Protocol"), new("raid", "RAID")],
        ["Workstation"] = [new("user", "User"), new("cpu", "Processors (cores)", Number), new("memoryGb", "Memory (GB)", Number)],
        ["Software"] = [new("version", "Version"), new("publisher", "Publisher"), new("license", "Licence"), new("installs", "Installations", Number)],
        ["Other"] = [],
        ["Data"] = [new("format", "Format"), new("volumeGb", "Volume (GB)", Number), new("retention", "Retention period")],
    };

    /// <summary>
    /// Attributes entered for <paramref name="type"/>: keys known for the type, empty values removed,
    /// numbers and addresses checked. Returns the error (400) or the attributes kept.
    /// </summary>
    public static (string? Error, Dictionary<string, string> Values) Check(string type, IReadOnlyDictionary<string, string?> input)
    {
        var defined = ByType.GetValueOrDefault(type, []).ToDictionary(a => a.Key);
        var values = new Dictionary<string, string>();
        foreach (var (key, raw) in input)
        {
            var value = raw?.Trim() ?? "";
            if (value == "") continue;
            if (!defined.TryGetValue(key, out var a))
                return ($"Attribute “{key}” unknown for type {type}" + (defined.Count == 0 ? " (no attribute defined)." : $" (expected: {string.Join(", ", defined.Keys)})."), values);
            if (value.Length > MaxLength) return ($"{a.Label}: {MaxLength} characters at most.", values);
            if (a.Kind == Number && !decimal.TryParse(value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out _))
                return ($"{a.Label}: a number is expected (“{value}”).", values);
            if (a.Kind == Url && (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")))
                return ($"{a.Label}: an http(s) address is expected (“{value}”).", values);
            values[key] = a.Kind == Number ? value.Replace(',', '.') : value;
        }
        return (null, values);
    }

    /// <summary>Change of type: only the attributes the new type defines remain.</summary>
    public static Dictionary<string, string> Keep(string type, Dictionary<string, string> current)
    {
        var keys = ByType.GetValueOrDefault(type, []).Select(a => a.Key).ToHashSet();
        return current.Where(kv => keys.Contains(kv.Key)).ToDictionary();
    }
}

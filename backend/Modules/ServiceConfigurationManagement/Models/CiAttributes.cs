using System.Globalization;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>Attribut défini pour un type de CI (CFG-16) : clé de l'API, libellé, nature de la valeur.</summary>
public record CiAttribute(string Key, string Label, string Kind = CiAttributes.Text);

/// <summary>
/// CFG-16 : attributs facultatifs propres à chaque type de CI. Les colonnes dédiées
/// (identification, portefeuille applicatif, actifs matériels, § 3.2 à 3.4) n'y figurent pas.
/// </summary>
public static class CiAttributes
{
    public const string Text = "text", Number = "number", Url = "url";
    public const int MaxLength = 200;

    public static readonly Dictionary<string, CiAttribute[]> ByType = new()
    {
        ["Server"] = [new("cpu", "Processors (cores)", Number), new("memoryGb", "Memory (GB)", Number), new("diskGb", "Disk (GB)", Number),
                       new("hypervisor", "Hyperviseur"), new("role", "Role")],
        ["Application"] = [new("version", "Version"), new("publisher", "Publisher"), new("url", "Address", Url), new("license", "Licence")],
        ["Database"] = [new("engine", "Engine"), new("version", "Version"), new("sizeGb", "Size (GB)", Number), new("instance", "Instance")],
        ["Network"] = [new("firmware", "Micrologiciel"), new("ports", "Ports", Number), new("role", "Role")],
        ["Storage"] = [new("capacityTb", "Capacity (TB)", Number), new("protocol", "Protocol"), new("raid", "RAID")],
        ["Workstation"] = [new("user", "User"), new("cpu", "Processors (cores)", Number), new("memoryGb", "Memory (GB)", Number)],
        ["Software"] = [new("version", "Version"), new("publisher", "Publisher"), new("license", "Licence"), new("installs", "Installations", Number)],
        ["Other"] = [],
        ["Data"] = [new("format", "Format"), new("volumeGb", "Volume (Go)", Number), new("retention", "Retention period")],
    };

    /// <summary>
    /// Attributs saisis pour <paramref name="type"/> : clés connues du type, valeurs vides retirées,
    /// nombres et adresses vérifiés. Renvoie l'erreur (400) ou les attributs retenus.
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

    /// <summary>Changement de type : seuls les attributs que le nouveau type définit restent.</summary>
    public static Dictionary<string, string> Keep(string type, Dictionary<string, string> current)
    {
        var keys = ByType.GetValueOrDefault(type, []).Select(a => a.Key).ToHashSet();
        return current.Where(kv => keys.Contains(kv.Key)).ToDictionary();
    }
}

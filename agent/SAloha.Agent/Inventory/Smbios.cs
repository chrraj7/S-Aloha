namespace SAloha.Agent.Inventory;

/// <summary>
/// Lecture de la table SMBIOS brute (Windows : <c>GetSystemFirmwareTable('RSMB')</c>) — sans WMI :
/// constructeur, modèle et numéro de série (structure 1), type de châssis (structure 3).
/// </summary>
public static class Smbios
{
    public sealed record Info(string? Manufacturer, string? Product, string? Serial, int? Chassis);

    /// <summary>
    /// <paramref name="raw"/> : en-tête RawSMBIOSData (8 octets, longueur de la table en 4..7),
    /// puis les structures — type, longueur de la partie formatée, poignée, champs, chaînes
    /// terminées par un double zéro.
    /// </summary>
    public static Info Parse(ReadOnlySpan<byte> raw)
    {
        if (raw.Length < 8) return new Info(null, null, null, null);
        var length = BitConverter.ToInt32(raw[4..8]);
        var table = raw[8..Math.Min(raw.Length, 8 + Math.Max(0, length))];
        string? manufacturer = null, product = null, serial = null;
        int? chassis = null;
        var at = 0;
        while (at + 4 <= table.Length)
        {
            var type = table[at];
            var formatted = table[at + 1];
            if (formatted < 4 || at + formatted > table.Length) break;
            var strings = Strings(table, at + formatted, out var next);
            if (type == 1 && formatted >= 8)
            {
                manufacturer = Pick(strings, table[at + 4]);
                product = Pick(strings, table[at + 5]);
                serial = Pick(strings, table[at + 7]);
            }
            else if (type == 3 && formatted >= 6 && chassis is null)
            {
                chassis = table[at + 5] & 0x7F; // le bit 7 signale un verrou de châssis
            }
            else if (type == 127) break; // fin de table
            at = next;
        }
        return new Info(manufacturer, product, serial, chassis);
    }

    /// <summary>Chaînes d'une structure, de <paramref name="start"/> au double zéro ; <paramref name="next"/> pointe la suivante.</summary>
    private static List<string> Strings(ReadOnlySpan<byte> table, int start, out int next)
    {
        var list = new List<string>();
        var at = start;
        if (at + 1 < table.Length && table[at] == 0 && table[at + 1] == 0) { next = at + 2; return list; }
        while (at < table.Length)
        {
            var end = table[at..].IndexOf((byte)0);
            if (end < 0) { next = table.Length; return list; }
            list.Add(System.Text.Encoding.ASCII.GetString(table.Slice(at, end)));
            at += end + 1;
            if (at < table.Length && table[at] == 0) { next = at + 1; return list; }
        }
        next = table.Length;
        return list;
    }

    private static string? Pick(List<string> strings, byte index) =>
        index > 0 && index <= strings.Count ? PostInventory.Useful(strings[index - 1]) : null;
}

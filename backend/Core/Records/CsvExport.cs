using System.Text;
using System.Text.RegularExpressions;

namespace Tafarina.Api.Core.Records;

/// <summary>Export CSV ouvert tel quel par Excel : séparateur « ; », UTF-8 avec BOM, fins de ligne CRLF.</summary>
public static partial class CsvExport
{
    [GeneratedRegex(@"^[+-]?\d+([.,]\d+)?$")]
    private static partial Regex Number();

    /// <summary>
    /// Une cellule. OWASP « CSV Injection » : un texte qui commence par = + - @ reste du texte (comme l'export du plan de
    /// reconstruction, CAR-16) ; un nombre signé reste un nombre.
    /// </summary>
    public static string Cell(string? v)
    {
        if (v is null) return "";
        if (v.Length > 0 && "=+-@\t\r".Contains(v[0]) && !Number().IsMatch(v)) v = "'" + v;
        return v.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
    }

    /// <summary>Une ligne de cellules déjà écrites, avec sa fin de ligne.</summary>
    public static StringBuilder Line(this StringBuilder csv, params string[] cells) => csv.Append(string.Join(';', cells)).Append("\r\n");

    public static byte[] Bytes(StringBuilder csv) => Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();

    public const string ContentType = "text/csv; charset=utf-8";
}

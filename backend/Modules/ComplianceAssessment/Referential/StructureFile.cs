using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace SAloha.Api.Modules.ComplianceAssessment;

/// <summary>Refused line of a structure file (NIS-26): line number (header included) and reason.</summary>
public record StructureError(int Line, string Message);

/// <summary>Refused structure file: nothing is saved (all or nothing, NIS-26).</summary>
public class StructureFileException(string message, List<StructureError>? errors = null) : Exception(message)
{
    public List<StructureError> Errors { get; } = errors ?? [];
}

/// <summary>Objective read from a structure file.</summary>
public record ParsedObjective(int Number, string Title, string Pillar);

/// <summary>Requirement read from a structure file; text and level null if the column is missing.</summary>
public record ParsedRequirement(int Line, string Code, int Objective, string Theme, bool ForImportant, bool ForEssential,
    string IsoControls, string? Text, int? Level);

/// <summary>Structure read: objectives, requirements in the order of the file, optional columns present.</summary>
public record ParsedStructure(List<ParsedObjective> Objectives, List<ParsedRequirement> Requirements, bool HasText, bool HasLevel);

/// <summary>
/// NIS-26: reading of a full structure of the NIS 2 framework, as CSV (separator ; or ,,
/// UTF-8 with or without BOM) or as an XLSX workbook (first sheet). One line per requirement;
/// columns recognised by their name, ignoring accents and case. Every faulty line is reported,
/// and the whole file is then refused.
/// </summary>
public static class StructureFile
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public const int MaxRequirements = 2000;
    public const int MinLevel = 2, MaxLevel = 5;
    public static readonly string[] Pillars = ["Governance", "Protection", "Defence", "Resilience"];

    /// <summary>Pillar names of a French file (the ANSSI structure), read as the English pillar.</summary>
    private static readonly Dictionary<string, string> FrenchPillars = new()
    {
        ["gouvernance"] = "Governance", ["defense"] = "Defence", ["resilience"] = "Resilience", ["protection"] = "Protection",
    };

    /// <summary>Headers of the export (NIS-26), read back as they are by the import.</summary>
    public static readonly string[] Header =
        ["Code", "Objective", "Objective title", "Pillar", "Theme", "Targets", "ISO controls", "Text", "Level"];

    // English headers, and the French ones of a file prepared for the French edition or from the ANSSI structure.
    private static readonly Dictionary<string, string[]> Aliases = new()
    {
        ["code"] = ["code", "reference", "ref"],
        ["objective"] = ["objective", "objective number", "objective no", "objectif", "numero objectif", "numero de l'objectif", "n° objectif", "no objectif"],
        ["title"] = ["objective title", "title of the objective", "titre de l'objectif", "titre objectif", "intitule de l'objectif"],
        ["pillar"] = ["pillar", "pilier"],
        ["theme"] = ["theme", "thematique"],
        ["targets"] = ["targets", "target", "cibles", "cible"],
        ["iso"] = ["iso controls", "iso 27002 controls", "mesures iso", "mesures iso 27002", "iso 27002", "iso27002"],
        ["text"] = ["text", "content", "texte", "contenu"],
        ["level"] = ["level", "niveau"],
    };

    private static readonly (string Key, string Label)[] Required =
    [
        ("code", "Code"), ("objective", "Objective"), ("title", "Objective title"), ("pillar", "Pillar"),
        ("theme", "Theme"), ("targets", "Targets"),
    ];

    /// <summary>Lines of the file, with their number (header: line 1).</summary>
    public static List<(int Line, List<string> Cells)> Read(string? fileName, byte[] content)
    {
        if (content.Length == 0) throw new StructureFileException("The file is empty.");
        if (content.Length > MaxBytes) throw new StructureFileException("The file exceeds 5 MiB.");
        var ext = Path.GetExtension(fileName ?? "").ToLowerInvariant();
        if (ext == ".xls")
            throw new StructureFileException(".xls format not read: save the workbook as .xlsx, or as UTF-8 CSV.");
        // Signature of a zip archive (PK\x03\x04): a workbook, whatever its name.
        var zip = content.Length > 4 && content[0] == 'P' && content[1] == 'K' && content[2] == 3 && content[3] == 4;
        if (ext == ".xlsx" || zip) return Xlsx.FirstSheet(content);
        string text;
        try { text = new UTF8Encoding(false, true).GetString(content); }
        catch (DecoderFallbackException) { throw new StructureFileException("The CSV file must be UTF-8 encoded."); }
        return Csv.ParseRows(text);
    }

    public static ParsedStructure Parse(List<(int Line, List<string> Cells)> rows)
    {
        rows = rows.Where(r => r.Cells.Any(c => c.Trim().Length > 0)).ToList();
        if (rows.Count < 2) throw new StructureFileException("The file is empty or contains only the header.");
        var header = rows[0].Cells.Select(Norm).ToList();
        var col = Aliases.ToDictionary(a => a.Key, a => header.FindIndex(h => a.Value.Contains(h)));
        var missing = Required.Where(r => col[r.Key] < 0).Select(r => $"“{r.Label}”").ToList();
        if (missing.Count > 0)
            throw new StructureFileException($"Missing column(s): {string.Join(", ", missing)}. Expected header: "
                + string.Join("; ", Header) + " (ISO controls, Text and Level optional).");
        if (rows.Count - 1 > MaxRequirements)
            throw new StructureFileException($"{rows.Count - 1} requirements: {MaxRequirements} at most.");

        var errors = new List<StructureError>();
        var objectives = new Dictionary<int, (ParsedObjective Objective, int Line)>();
        var codes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var requirements = new List<ParsedRequirement>();
        bool hasText = col["text"] >= 0, hasLevel = col["level"] >= 0;

        foreach (var (line, cells) in rows.Skip(1))
        {
            string Cell(string key) => col[key] is var i and >= 0 && i < cells.Count ? Unescape(cells[i].Trim()) : "";
            void Error(string message) => errors.Add(new StructureError(line, message));
            var before = errors.Count;

            var code = Cell("code");
            if (code.Length == 0) Error("empty code");
            else if (code.Length > 20) Error($"code “{code}” longer than 20 characters");
            else if (codes.TryGetValue(code, out var first)) Error($"duplicate code “{code}” (already line {first})");
            else codes[code] = line;

            if (!int.TryParse(Cell("objective"), NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number is < 1 or > 999)
                Error($"objective number “{Cell("objective")}” invalid (integer from 1 to 999)");
            var title = Cell("title");
            if (title.Length == 0) Error("objective without a title");
            else if (title.Length > 200) Error("objective title longer than 200 characters");
            var pillar = Pillars.FirstOrDefault(p => Norm(p) == Norm(Cell("pillar")))
                ?? FrenchPillars.GetValueOrDefault(Norm(Cell("pillar")));
            if (pillar is null) Error($"pillar “{Cell("pillar")}” unknown ({string.Join(", ", Pillars)})");

            var theme = Cell("theme");
            if (theme.Length == 0) Error("empty theme");
            else if (theme.Length > 150) Error("theme longer than 150 characters");
            var targets = Cell("targets").Replace(" ", "").ToUpperInvariant();
            if (targets is not ("EI/EE" or "EE")) Error($"targets “{Cell("targets")}” unknown (“EI/EE” or “EE”)");
            var iso = string.Join(' ', Cell("iso").Split((char[])[' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries));
            if (iso.Length > 300) Error("ISO controls longer than 300 characters");

            int? level = null;
            var rawLevel = Cell("level");
            if (rawLevel.Length > 0)
            {
                if (int.TryParse(rawLevel, NumberStyles.None, CultureInfo.InvariantCulture, out var l) && l is >= MinLevel and <= MaxLevel) level = l;
                else Error($"level “{rawLevel}” out of bounds ({MinLevel} to {MaxLevel}, or empty)");
            }

            if (number is >= 1 and <= 999 && title.Length is > 0 and <= 200 && pillar is not null)
            {
                if (!objectives.TryGetValue(number, out var known)) objectives[number] = (new ParsedObjective(number, title, pillar), line);
                else if (known.Objective.Title != title || known.Objective.Pillar != pillar)
                    Error($"objective {number} described differently from line {known.Line} (different title or pillar)");
            }
            if (errors.Count == before)
                requirements.Add(new ParsedRequirement(line, code, number, theme, targets == "EI/EE", true, iso,
                    hasText ? Cell("text") : null, level));
        }

        if (errors.Count > 0)
            throw new StructureFileException($"{errors.Select(e => e.Line).Distinct().Count()} line(s) refused: nothing is saved.", errors);
        return new ParsedStructure(objectives.Values.Select(o => o.Objective).OrderBy(o => o.Number).ToList(), requirements, hasText, hasLevel);
    }

    /// <summary>
    /// An exported cell that started with = + - @ carries an apostrophe (protection against
    /// formula injection): it is removed when read back.
    /// </summary>
    private static string Unescape(string s) =>
        s.Length > 1 && s[0] == '\'' && "=+-@\t\r".Contains(s[1]) ? s[1..] : s;

    /// <summary>Header or value compared without accents, without case, apostrophes and spaces unified.</summary>
    public static string Norm(string s)
    {
        var d = s.Trim().Replace('’', '\'').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in d)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Cell of the export: apostrophe before = + - @ (the spreadsheet does not make it a formula).</summary>
    public static string Escape(string? s)
    {
        s ??= "";
        if (s.Length > 0 && "=+-@\t\r".Contains(s[0])) s = "'" + s;
        return s.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }
}

/// <summary>
/// Reading of the first sheet of an XLSX workbook, without a library: a zip archive of XML
/// (like attachment indexing, RAG-12). XML read as a stream, without DTD or external entity.
/// Text cells (shared or inline), numbers and booleans, rendered as text.
/// </summary>
public static class Xlsx
{
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PackageRel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const long MaxPartBytes = 50L * 1024 * 1024;
    private const int MaxColumns = 50;

    private static readonly XmlReaderSettings Settings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 50_000_000,
        IgnoreComments = true, IgnoreProcessingInstructions = true,
    };

    public static List<(int Line, List<string> Cells)> FirstSheet(byte[] content)
    {
        try
        {
            using var zip = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
            var shared = SharedStrings(zip);
            var sheet = zip.GetEntry(FirstSheetPath(zip) ?? "xl/worksheets/sheet1.xml")
                ?? throw new StructureFileException("Workbook without a readable sheet.");
            return Rows(Open(sheet), shared);
        }
        catch (InvalidDataException) { throw new StructureFileException("Unreadable XLSX workbook (damaged archive)."); }
        catch (XmlException) { throw new StructureFileException("Unreadable XLSX workbook (invalid XML)."); }
    }

    private static XmlReader Open(ZipArchiveEntry entry)
    {
        if (entry.Length > MaxPartBytes) throw new StructureFileException("XLSX workbook too large once decompressed.");
        return XmlReader.Create(entry.Open(), Settings);
    }

    private static string? FirstSheetPath(ZipArchive zip)
    {
        if (zip.GetEntry("xl/workbook.xml") is not { } workbook) return null;
        string? id = null;
        using (var xml = Open(workbook))
            while (xml.Read())
                if (xml.NodeType == XmlNodeType.Element && xml.LocalName == "sheet" && xml.NamespaceURI == Main)
                { id = xml.GetAttribute("id", Rel); break; }
        if (id is null || zip.GetEntry("xl/_rels/workbook.xml.rels") is not { } rels) return null;
        using var r = Open(rels);
        while (r.Read())
            if (r.NodeType == XmlNodeType.Element && r.LocalName == "Relationship" && r.NamespaceURI == PackageRel && r.GetAttribute("Id") == id)
            {
                var target = r.GetAttribute("Target") ?? "";
                return target.StartsWith('/') ? target.TrimStart('/') : "xl/" + target;
            }
        return null;
    }

    private static List<string> SharedStrings(ZipArchive zip)
    {
        var list = new List<string>();
        if (zip.GetEntry("xl/sharedStrings.xml") is not { } entry) return list;
        using var xml = Open(entry);
        while (xml.Read())
        {
            if (xml.NodeType != XmlNodeType.Element || xml.NamespaceURI != Main || xml.LocalName != "si") continue;
            if (xml.IsEmptyElement) { list.Add(""); continue; }
            using var si = xml.ReadSubtree();
            list.Add(Text(si));
        }
        return list;
    }

    /// <summary>
    /// Text of an element (shared or inline string): its t elements, excluding the phonetic
    /// reading (rPh). Moves forward by hand: reading a content already moves the reader.
    /// </summary>
    private static string Text(XmlReader r)
    {
        var sb = new StringBuilder();
        r.Read();
        while (!r.EOF)
        {
            if (r.NodeType == XmlNodeType.Element && r.NamespaceURI == Main && r.LocalName == "rPh") { r.Skip(); continue; }
            if (r.NodeType == XmlNodeType.Element && r.NamespaceURI == Main && r.LocalName == "t") { sb.Append(r.ReadElementContentAsString()); continue; }
            r.Read();
        }
        return sb.ToString();
    }

    private static List<(int Line, List<string> Cells)> Rows(XmlReader xml, List<string> shared)
    {
        using var _ = xml;
        var rows = new List<(int, List<string>)>();
        List<string>? row = null;
        var line = 0;
        xml.Read();
        while (!xml.EOF)
        {
            var element = xml.NodeType == XmlNodeType.Element && xml.NamespaceURI == Main;
            if (element && xml.LocalName == "row")
            {
                line = int.TryParse(xml.GetAttribute("r"), out var r) ? r : line + 1;
                row = [];
                if (xml.IsEmptyElement) { rows.Add((line, row)); row = null; }
            }
            else if (xml.NodeType == XmlNodeType.EndElement && xml.NamespaceURI == Main && xml.LocalName == "row" && row is not null)
            { rows.Add((line, row)); row = null; }
            else if (element && xml.LocalName == "c" && row is not null)
            {
                var index = Column(xml.GetAttribute("r")) ?? row.Count;
                if (index >= MaxColumns) { xml.Skip(); continue; }
                var type = xml.GetAttribute("t");
                var value = "";
                if (!xml.IsEmptyElement)
                    using (var cell = xml.ReadSubtree()) value = CellValue(cell, type, shared);
                while (row.Count <= index) row.Add("");
                row[index] = value;
            }
            if (rows.Count > StructureFile.MaxRequirements + 1000)
                throw new StructureFileException($"More than {StructureFile.MaxRequirements} requirements.");
            xml.Read();
        }
        return rows;
    }

    private static string CellValue(XmlReader cell, string? type, List<string> shared)
    {
        string? v = null, inline = null;
        cell.Read();
        while (!cell.EOF)
        {
            if (cell.NodeType == XmlNodeType.Element && cell.NamespaceURI == Main && cell.LocalName == "v")
            { v = cell.ReadElementContentAsString(); continue; }
            if (cell.NodeType == XmlNodeType.Element && cell.NamespaceURI == Main && cell.LocalName == "is" && !cell.IsEmptyElement)
                using (var sub = cell.ReadSubtree()) inline = Text(sub);
            cell.Read();
        }
        return type switch
        {
            "s" => int.TryParse(v, out var i) && i >= 0 && i < shared.Count ? shared[i] : "",
            "inlineStr" => inline ?? "",
            "b" => v == "1" ? "TRUE" : "FALSE",
            _ => v ?? "",
        };
    }

    /// <summary>Column index (0 for A) of a cell reference such as "C12".</summary>
    private static int? Column(string? reference)
    {
        if (string.IsNullOrEmpty(reference)) return null;
        var n = 0;
        foreach (var c in reference)
        {
            if (c is >= 'A' and <= 'Z') n = n * 26 + (c - 'A' + 1);
            else break;
            if (n > 16384) return null;
        }
        return n == 0 ? null : n - 1;
    }
}

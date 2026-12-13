using System.Reflection;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Modules.ComplianceAssessment;

/// <summary>
/// Built-in ReCyF structure (objectives.csv, requirements.csv, translated into English in this
/// edition; the requirement codes are those of ReCyF), import of the requirement text, and full
/// structure imported by the Admin, which replaces the built-in one as the version in force
/// (NIS-26, ADR-0028). The repository does not contain the text: its commercial reuse requires
/// the authorisation of ANSSI (ADR-0012).
/// </summary>
public static class ReferentialStore
{
    /// <summary>Version of ReCyF whose structure is built in.</summary>
    public const string Version = "ReCyF v2.5 of 17/03/2026 (working version)";

    /// <summary>Label of the same version in the French edition, converted by the EnglishReferentialVersion migration.</summary>
    public const string FrenchVersion = "ReCyF v2.5 du 17/03/2026 (version de travail)";

    /// <summary>Version du référentiel en vigueur : la structure importée, sinon l'embarquée (NIS-26).</summary>
    public static async Task<string> CurrentVersionAsync(AppDbContext db) =>
        await db.ReferentialStates.AsNoTracking().FirstOrDefaultAsync() is { Imported: true } s ? s.Version : Version;

    /// <summary>
    /// NIS-22 : aligne la base sur la structure embarquée, au démarrage : ajoute ce qui
    /// manque, met à jour thématique, cibles et mesures ISO. Ne touche jamais au texte
    /// importé ni aux niveaux ; une exigence retirée de la structure reste en base (des
    /// réponses peuvent la viser), marquée retirée. Une structure importée en vigueur
    /// (NIS-26) n'est plus touchée.
    /// </summary>
    public static void EnsureStructure(AppDbContext db)
    {
        if (db.ReferentialStates.AsNoTracking().FirstOrDefault() is { Imported: true }) return;
        var objectives = db.SecurityObjectives.ToDictionary(o => o.Id);
        foreach (var row in Rows("objectives.csv"))
        {
            var id = int.Parse(row["Number"]);
            if (!objectives.TryGetValue(id, out var o))
                db.SecurityObjectives.Add(o = objectives[id] = new SecurityObjective { Id = id });
            o.Title = row["Title"]; o.Pillar = row["Pillar"];
        }
        db.SaveChanges();

        var requirements = db.SecurityRequirements.ToDictionary(r => r.Code);
        var embedded = new HashSet<string>();
        var order = 0;
        foreach (var row in Rows("requirements.csv"))
        {
            var code = row["Code"];
            if (!requirements.TryGetValue(code, out var r))
                db.SecurityRequirements.Add(r = requirements[code] = new SecurityRequirement { Code = code });
            var targets = row["Targets"];
            r.ObjectiveId = int.Parse(row["Objective"]);
            r.Theme = row["Theme"];
            r.ForImportant = targets.Split('/').Contains("EI");
            r.ForEssential = targets.Split('/').Contains("EE");
            r.IsoControls = row["Iso27002"];
            r.Order = ++order;
            r.Retired = false;
            embedded.Add(code);
        }
        foreach (var r in requirements.Values.Where(r => !embedded.Contains(r.Code))) r.Retired = true;
        db.SaveChanges();
    }

    /// <summary>Compte rendu d'un import de structure (NIS-26), aperçu ou enregistrement.</summary>
    public record StructureReport(bool Preview, string Version, int Objectives, int Requirements, int Added, int Updated,
        int Retired, int WithText, int WithLevel, bool HasText, bool HasLevel, List<StructureSample> Sample);

    public record StructureSample(string Code, int Objective, string Pillar, string Theme, string Targets, int? Level);

    /// <summary>Libellé de version déjà employé : en vigueur, embarqué, ou évalué par une évaluation (NIS-18).</summary>
    public static async Task<bool> VersionUsedAsync(AppDbContext db, string version) =>
        string.Equals(version, Version, StringComparison.OrdinalIgnoreCase)
        || string.Equals(version, await CurrentVersionAsync(db), StringComparison.OrdinalIgnoreCase)
        || await db.Assessments.AnyAsync(a => a.ReferentialVersion.ToLower() == version.ToLower());

    /// <summary>
    /// NIS-26 : importe une structure complète (déjà lue et validée, tout ou rien). En aperçu,
    /// rien n'est écrit. Sinon, la base est alignée comme au démarrage (ajouts, mises à jour,
    /// exigences absentes du fichier retirées mais gardées), le texte n'est remplacé que si le
    /// fichier en porte un, les niveaux seulement si la colonne existe ; la version importée
    /// devient la version en vigueur.
    /// </summary>
    public static async Task<StructureReport> ImportStructureAsync(AppDbContext db, ParsedStructure parsed, string version,
        bool preview, string importedBy)
    {
        var requirements = await db.SecurityRequirements.ToDictionaryAsync(r => r.Code, StringComparer.OrdinalIgnoreCase);
        var codes = parsed.Requirements.Select(r => r.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var report = new StructureReport(preview, version, parsed.Objectives.Count, parsed.Requirements.Count,
            Added: parsed.Requirements.Count(r => !requirements.ContainsKey(r.Code)),
            Updated: parsed.Requirements.Count(r => requirements.ContainsKey(r.Code)),
            Retired: requirements.Values.Count(r => !r.Retired && !codes.Contains(r.Code)),
            // Le texte du fichier, sinon celui déjà importé, qu'un texte vide ne remplace pas.
            WithText: parsed.Requirements.Count(r => !string.IsNullOrEmpty(r.Text)
                || requirements.TryGetValue(r.Code, out var x) && !string.IsNullOrEmpty(x.Text)),
            WithLevel: parsed.HasLevel ? parsed.Requirements.Count(r => r.Level is not null)
                : parsed.Requirements.Count(r => requirements.TryGetValue(r.Code, out var x) && x.Level is not null),
            parsed.HasText, parsed.HasLevel,
            Sample: parsed.Requirements.Take(20).Select(r => new StructureSample(r.Code, r.Objective,
                parsed.Objectives.First(o => o.Number == r.Objective).Pillar, r.Theme, r.ForImportant ? "EI/EE" : "EE", r.Level)).ToList());
        if (preview) return report;

        await using var tx = await db.Database.BeginTransactionAsync();
        var objectives = await db.SecurityObjectives.ToDictionaryAsync(o => o.Id);
        foreach (var o in parsed.Objectives)
        {
            if (!objectives.TryGetValue(o.Number, out var e))
                db.SecurityObjectives.Add(e = objectives[o.Number] = new SecurityObjective { Id = o.Number });
            e.Title = o.Title; e.Pillar = o.Pillar;
        }
        await db.SaveChangesAsync();

        var order = 0;
        var now = DateTime.UtcNow;
        foreach (var p in parsed.Requirements)
        {
            if (!requirements.TryGetValue(p.Code, out var r))
                db.SecurityRequirements.Add(r = requirements[p.Code] = new SecurityRequirement { Code = p.Code });
            r.ObjectiveId = p.Objective; r.Theme = p.Theme;
            r.ForImportant = p.ForImportant; r.ForEssential = p.ForEssential;
            r.IsoControls = p.IsoControls; r.Order = ++order; r.Retired = false;
            if (!string.IsNullOrEmpty(p.Text) && p.Text != r.Text) { r.Text = p.Text; r.TextImportedAt = now; }
            if (parsed.HasLevel) r.Level = p.Level;
        }
        foreach (var r in requirements.Values.Where(r => !codes.Contains(r.Code))) r.Retired = true;

        var state = await db.ReferentialStates.FirstOrDefaultAsync();
        if (state is null) db.ReferentialStates.Add(state = new ReferentialState());
        state.Imported = true; state.Version = version; state.ImportedBy = importedBy; state.ImportedAt = now;
        state.EmbeddedVersion = Version;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return report;
    }

    /// <summary>
    /// NIS-26 : structure en vigueur en CSV (séparateur ; et BOM UTF-8, mêmes colonnes que
    /// l'import, texte et niveaux compris), pour la modifier et la réimporter.
    /// </summary>
    public static async Task<string> ExportStructureAsync(AppDbContext db)
    {
        var rows = await db.SecurityRequirements.AsNoTracking().Include(r => r.Objective)
            .Where(r => !r.Retired).OrderBy(r => r.Order).ToListAsync();
        var sb = new StringBuilder("\uFEFF");
        sb.Append(string.Join(';', StructureFile.Header.Select(StructureFile.Escape))).Append("\r\n");
        foreach (var r in rows)
            sb.Append(string.Join(';', new[]
            {
                r.Code, r.ObjectiveId.ToString(), r.Objective!.Title, r.Objective.Pillar, r.Theme,
                r.ForImportant ? "EI/EE" : "EE", r.IsoControls, r.Text ?? "", r.Level?.ToString() ?? ""
            }.Select(StructureFile.Escape))).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>NIS-26 : revenir à la structure embarquée, réalignée aussitôt (NIS-22).</summary>
    public static async Task RestoreEmbeddedAsync(AppDbContext db)
    {
        var state = await db.ReferentialStates.FirstOrDefaultAsync();
        if (state is null) db.ReferentialStates.Add(state = new ReferentialState());
        state.Imported = false; state.Version = Version; state.ImportedBy = null; state.ImportedAt = null;
        state.EmbeddedVersion = null;
        await db.SaveChangesAsync();
        EnsureStructure(db);
    }

    public record ImportReport(int Updated, int Unchanged, List<string> Unknown, int WithoutText);

    /// <summary>
    /// Imports the requirement text from a CSV (separator ; or ,) whose header carries an
    /// identifier column ("Reference" or "Code") and a text column ("Content" or "Text"); the
    /// French headers of the ANSSI file ("Référence", "Contenu", "Texte") are read too. Other
    /// columns are ignored. A requirement absent from the file keeps its text.
    /// </summary>
    public static async Task<ImportReport> ImportTextAsync(AppDbContext db, string csv)
    {
        var rows = Csv.Parse(csv);
        if (rows.Count < 2) throw new FormatException("The file is empty or contains only the header.");
        var header = rows[0].Select(h => h.Trim()).ToList();
        var codeCol = IndexOf(header, "Référence", "Reference", "Code");
        var textCol = IndexOf(header, "Contenu", "Content", "Texte", "Text");
        if (codeCol < 0 || textCol < 0)
            throw new FormatException("Expected header: a “Reference” (or “Code”) column and a “Content” (or “Text”) column.");

        var requirements = await db.SecurityRequirements.ToDictionaryAsync(r => r.Code);
        int updated = 0, unchanged = 0;
        var unknown = new List<string>();
        foreach (var row in rows.Skip(1))
        {
            if (row.Count <= Math.Max(codeCol, textCol)) continue;
            var code = row[codeCol].Trim();
            var text = row[textCol].Trim();
            if (code.Length == 0 || text.Length == 0) continue;
            if (!requirements.TryGetValue(code, out var r)) { unknown.Add(code); continue; }
            if (r.Text == text) { unchanged++; continue; }
            r.Text = text; r.TextImportedAt = DateTime.UtcNow; updated++;
        }
        await db.SaveChangesAsync();
        return new ImportReport(updated, unchanged, unknown, requirements.Values.Count(r => !r.Retired && string.IsNullOrEmpty(r.Text)));
    }

    private static int IndexOf(List<string> header, params string[] names) =>
        header.FindIndex(h => names.Any(n => string.Equals(h, n, StringComparison.OrdinalIgnoreCase)));

    private static IEnumerable<Dictionary<string, string>> Rows(string file)
    {
        var name = typeof(ReferentialStore).Assembly.GetManifestResourceNames().Single(n => n.EndsWith("." + file));
        using var stream = typeof(ReferentialStore).Assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var rows = Csv.Parse(reader.ReadToEnd());
        var header = rows[0];
        return rows.Skip(1).Where(r => r.Count == header.Count)
            .Select(r => header.Select((h, i) => (h, v: r[i])).ToDictionary(x => x.h, x => x.v));
    }
}

/// <summary>
/// Lecture CSV (RFC 4180) : guillemets, guillemets doublés, retours à la ligne
/// dans un champ — le texte des exigences en contient. Séparateur deviné sur
/// la première ligne (; ou ,).
/// </summary>
public static class Csv
{
    public static List<List<string>> Parse(string text) => ParseRows(text).Select(r => r.Cells).ToList();

    /// <summary>Lignes et numéro de la ligne du fichier où chacune commence (un champ peut en couvrir plusieurs).</summary>
    public static List<(int Line, List<string> Cells)> ParseRows(string text)
    {
        // Le BOM d'un export Excel précède le guillemet du premier champ.
        text = text.TrimStart('\uFEFF');
        var firstLine = text.Split('\n')[0];
        var sep = firstLine.Count(c => c == ';') >= firstLine.Count(c => c == ',') ? ';' : ',';
        var rows = new List<(int, List<string>)>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        int line = 1, start = 1;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else
                {
                    if (c == '\n') line++;
                    field.Append(c);
                }
            }
            else if (c == '"' && field.Length == 0) quoted = true;
            else if (c == sep) { row.Add(field.ToString()); field.Clear(); }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(field.ToString()); field.Clear();
                if (row.Count > 1 || row[0].Length > 0) rows.Add((start, row));
                row = new List<string>();
                start = ++line;
            }
            else field.Append(c);
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add((start, row)); }
        return rows;
    }
}

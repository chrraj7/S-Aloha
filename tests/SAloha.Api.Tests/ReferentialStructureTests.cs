using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Security;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Modules.ComplianceAssessment;

namespace SAloha.Api.Tests;

/// <summary>
/// Configurable NIS 2 referential (ADR-0028): structure imported as CSV or XLSX (NIS-26),
/// levels of the requirements (NIS-27), maturity by levels (NIS-28). Each test that imports
/// gives back the built-in structure at the end: the database is shared by the tests.
/// </summary>
[Collection("api-pratiques")]
public class ReferentialStructureTests(ApiFixture api)
{
    private const string Url = "/api/compliance/referential";

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static object Upload(string fileName, byte[] content, string version, bool preview = false) =>
        new { fileName, content = Convert.ToBase64String(content), version, preview };

    private static readonly string[] Header = ["Code", "Objective", "Objective title", "Pillar", "Theme", "Targets", "ISO controls", "Text", "Level"];

    /// <summary>Three requirements: one from the ReCyF (level 2), two from an added objective, one of them without a level.</summary>
    private static string[][] Structure(string pillar = "Protection") =>
    [
        Header,
        ["1.1-EI/EE", "1", "Inventory of information systems", "Governance", "IS inventory", "EI/EE", "27002:2022-5.9", "Texte de l'organisation", "2"],
        ["T.1-EI/EE", "30", "Objectif de l'organisation", pillar, "Thème interne", "EI/EE", "", "Mesure interne", "3"],
        ["T.2-EE", "30", "Objectif de l'organisation", pillar, "Thème interne", "EE", "", "", ""],
    ];

    /// <summary>
    /// Minimal XLSX workbook: header in shared strings (one of them in rich text with
    /// phonetic reading), data in inline strings and numbers, sheet with a non-standard name.
    /// </summary>
    private static byte[] Workbook(string[][] rows)
    {
        const string main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            void Part(string name, string xml)
            {
                using var w = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
                w.Write(xml);
            }
            Part("xl/workbook.xml", $"<workbook xmlns=\"{main}\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">"
                + "<sheets><sheet name=\"Exigences\" sheetId=\"1\" r:id=\"rId7\"/></sheets></workbook>");
            Part("xl/_rels/workbook.xml.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                + "<Relationship Id=\"rId7\" Type=\"worksheet\" Target=\"worksheets/exigences.xml\"/></Relationships>");
            var shared = rows[0].Select(h => h == "Pillar"
                ? "<si><r><t>Pil</t></r><r><t>lar</t></r><rPh sb=\"0\" eb=\"1\"><t>ピ</t></rPh></si>"
                : $"<si><t>{SecurityElement.Escape(h)}</t></si>");
            Part("xl/sharedStrings.xml", $"<sst xmlns=\"{main}\">{string.Concat(shared)}</sst>");
            var sheet = new StringBuilder($"<worksheet xmlns=\"{main}\"><sheetData>");
            for (var i = 0; i < rows.Length; i++)
            {
                sheet.Append($"<row r=\"{i + 1}\">");
                for (var j = 0; j < rows[i].Length; j++)
                {
                    var cell = $"{(char)('A' + j)}{i + 1}";
                    var v = rows[i][j];
                    if (i == 0) sheet.Append($"<c r=\"{cell}\" t=\"s\"><v>{j}</v></c>");
                    else if (v.Length == 0) continue;
                    else if (int.TryParse(v, out _)) sheet.Append($"<c r=\"{cell}\"><v>{v}</v></c>");
                    else sheet.Append($"<c r=\"{cell}\" t=\"inlineStr\"><is><t>{SecurityElement.Escape(v)}</t></is></c>");
                }
                sheet.Append("</row>");
            }
            Part("xl/worksheets/exigences.xml", sheet.Append("</sheetData></worksheet>").ToString());
        }
        return ms.ToArray();
    }

    private static byte[] Csv(string[][] rows) =>
        Encoding.UTF8.GetBytes(string.Join("\n", rows.Select(r => string.Join(";", r.Select(c => c.Contains(';') || c.Contains('\n') ? $"\"{c}\"" : c)))));

    private async Task RestoreAsync()
    {
        await Json(await api.Client().PostAsync($"{Url}/structure/embedded", null));
        await using var db = api.Database();
        await db.SecurityRequirements.Where(r => r.Level != null).ExecuteUpdateAsync(s => s.SetProperty(r => r.Level, (int?)null));
    }

    private static List<JsonElement> Questionnaire(JsonElement q) =>
        q.GetProperty("objectives").EnumerateArray().SelectMany(o => o.GetProperty("themes").EnumerateArray())
            .SelectMany(t => t.GetProperty("requirements").EnumerateArray()).ToList();

    [Fact]
    public void NIS_26_the_faulty_rows_are_designated_and_nothing_is_read()
    {
        var rows = new[]
        {
            Header,
            new[] { "A.1", "1", "Objectif", "Governance", "Thème", "EI/EE", "", "", "" },
            new[] { "A.1", "1", "Objectif", "Governance", "Thème", "EI/EE", "", "", "" },
            new[] { "A.2", "1", "Autre titre", "Governance", "Thème", "EI/EE", "", "", "" },
            new[] { "A.3", "2", "Objectif 2", "Governance", "Thème", "EI", "", "", "" },
            new[] { "A.4", "2", "Objectif 2", "Governance", "Thème", "EE", "", "", "1" },
        };
        var ex = Assert.Throws<StructureFileException>(() => StructureFile.Parse(StructureFile.Read("s.csv", Csv(rows))));
        Assert.Equal([3, 4, 5, 6], ex.Errors.Select(e => e.Line));
        Assert.Contains("duplicate", ex.Errors[0].Message);
        Assert.Contains("described differently", ex.Errors[1].Message);
        Assert.Contains("targets", ex.Errors[2].Message);
        Assert.Contains("level", ex.Errors[3].Message);

        // A required column is missing: the message names the column (French headers are read too).
        var missing = Assert.Throws<StructureFileException>(() =>
            StructureFile.Parse(StructureFile.Read("s.csv", Encoding.UTF8.GetBytes("Code;Objectif\nA;1"))));
        Assert.Contains("Pillar", missing.Message);

        // Multi-line text: the row number of an error follows the file; apostrophe of the export removed.
        var csv = Encoding.UTF8.GetBytes("Code;Objectif;Titre de l'objectif;Pilier;Thématique;Cibles;Texte\n"
            + "B.1;1;Obj;Governance;Thème;EI/EE;\"Ligne un\nligne deux\"\n"
            + "B.2;1;Obj;Inconnu;Thème;EI/EE;x\n"
            + "B.3;1;Obj;Governance;Thème;EE;'-tiret");
        var multi = Assert.Throws<StructureFileException>(() => StructureFile.Parse(StructureFile.Read("s.csv", csv)));
        Assert.Equal(4, Assert.Single(multi.Errors).Line);
        var ok = StructureFile.Parse(StructureFile.Read("s.csv", Encoding.UTF8.GetBytes(
            "code;OBJECTIF;Titre de l’objectif;pilier;Thematique;cibles;Contenu\nB.3;1;Obj;defence;Thème;EE;'-tiret")));
        Assert.Equal("-tiret", ok.Requirements[0].Text);
        Assert.Equal("Defence", ok.Objectives[0].Pillar);

        // A file of the French edition or from the ANSSI structure: French headers and pillar names, read in English.
        var french = StructureFile.Parse(StructureFile.Read("s.csv", Encoding.UTF8.GetBytes(
            "Code;Objectif;Titre de l'objectif;Pilier;Thématique;Cibles;Mesures ISO;Texte;Niveau\n"
            + "C.1;1;Recensement;Gouvernance;Recensement des SI;EI/EE;;;2\nC.2;12;Incidents;Défense;Gestion des incidents;EE;;;\n"
            + "C.3;13;Continuité;Résilience;Continuité et reprise d'activité;EE;;;")));
        Assert.Equal(["Governance", "Defence", "Resilience"], french.Objectives.Select(o => o.Pillar));
        Assert.True(french.HasLevel);
    }

    [Fact]
    public async Task NIS_26_NIS_28_an_imported_structure_becomes_the_version_in_force()
    {
        var admin = api.Client();
        var m = api.Client("Manager", "lova.nis26");
        // An assessment validated on the built-in structure (frozen as at start-up, NIS-18).
        var validated = (await Json(await m.PostAsJsonAsync("/api/assessments",
            new { title = "NIS-26 validée", description = "SI", entityCategory = Assessment.Important }))).GetProperty("id").GetInt32();
        await using (var db = api.Database())
        {
            var e = await db.Assessments.FirstAsync(x => x.Id == validated);
            e.Status = "Validated"; e.FrozenRequirementsJson = null;
            await db.SaveChangesAsync();
            AssessmentReferential.FreezeValidated(db);
        }
        var applicableBefore = (await Json(await m.GetAsync($"/api/assessments/{validated}/score"))).GetProperty("applicable").GetInt32();
        try
        {
            // Reserved for the Admin.
            Assert.Equal(HttpStatusCode.Forbidden,
                (await m.PostAsJsonAsync($"{Url}/structure", Upload("s.xlsx", Workbook(Structure()), "ReCyF test 2.6"))).StatusCode);

            // All or nothing: an unknown pillar on row 3 refuses the workbook, nothing is saved.
            var bad = await admin.PostAsJsonAsync($"{Url}/structure", Upload("s.xlsx", Workbook(Structure("Détection")), "ReCyF test 2.6"));
            Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
            var refused = JsonDocument.Parse(await bad.Content.ReadAsStringAsync()).RootElement;
            Assert.Contains(refused.GetProperty("errors").EnumerateArray(), e => e.GetProperty("line").GetInt32() == 3);
            Assert.Equal(152, (await Json(await admin.GetAsync(Url))).GetProperty("requirements").GetInt32());

            // Preview: report, nothing written.
            var preview = await Json(await admin.PostAsJsonAsync($"{Url}/structure", Upload("s.xlsx", Workbook(Structure()), "ReCyF test 2.6", preview: true)));
            Assert.True(preview.GetProperty("preview").GetBoolean());
            Assert.Equal(3, preview.GetProperty("requirements").GetInt32());
            Assert.Equal(2, preview.GetProperty("added").GetInt32());
            Assert.Equal(151, preview.GetProperty("retired").GetInt32());
            Assert.Equal(ReferentialStore.Version, (await Json(await admin.GetAsync(Url))).GetProperty("version").GetString());

            // Saving: the imported version is in force, the missing requirements retired.
            await Json(await admin.PostAsJsonAsync($"{Url}/structure", Upload("s.xlsx", Workbook(Structure()), "ReCyF test 2.6")));
            var current = await Json(await admin.GetAsync(Url));
            Assert.Equal("ReCyF test 2.6", current.GetProperty("version").GetString());
            Assert.Equal("Imported", current.GetProperty("source").GetString());
            Assert.Equal(3, current.GetProperty("requirements").GetInt32());
            Assert.Equal(2, current.GetProperty("objectives").GetArrayLength());
            Assert.Equal(2, current.GetProperty("withLevel").GetInt32());
            Assert.Equal(HttpStatusCode.Conflict,
                (await admin.PostAsJsonAsync($"{Url}/structure", Upload("s.csv", Csv(Structure()), "recyf TEST 2.6"))).StatusCode);

            // The validated assessment keeps its requirements frozen; a new one assesses the imported structure.
            Assert.Equal(applicableBefore, (await Json(await m.GetAsync($"/api/assessments/{validated}/score"))).GetProperty("applicable").GetInt32());
            var a = await Json(await m.PostAsJsonAsync("/api/assessments",
                new { title = "NIS-28", description = "SI", entityCategory = Assessment.Important }));
            var id = a.GetProperty("id").GetInt32();
            Assert.Equal("ReCyF test 2.6", a.GetProperty("referentialVersion").GetString());
            var q = Questionnaire(await Json(await m.GetAsync($"/api/assessments/{id}/questionnaire")));
            Assert.Equal(["1.1-EI/EE", "T.1-EI/EE"], q.Select(r => r.GetProperty("code").GetString()));

            // NIS-28: level 2 held (3), level 3 not (2) → 2 Managed, by levels.
            foreach (var (r, score) in q.Zip([3, 2]))
                await Json(await m.PutAsJsonAsync($"/api/assessments/{id}/responses/{r.GetProperty("id").GetInt32()}",
                    new { score, notApplicable = false, justification = "" }));
            var s = await Json(await m.GetAsync($"/api/assessments/{id}/score"));
            Assert.Equal(2, s.GetProperty("maturity").GetProperty("level").GetInt32());
            Assert.Equal(Scoring.ByLevels, s.GetProperty("maturityRule").GetString());
            // An assessed requirement loses its level (NIS-27): thresholds, and the number of requirements without a level.
            await Json(await admin.PutAsJsonAsync($"{Url}/requirements/{q[1].GetProperty("id").GetInt32()}/level", new { level = (int?)null }));
            s = await Json(await m.GetAsync($"/api/assessments/{id}/score"));
            Assert.Equal(Scoring.ByThresholds, s.GetProperty("maturityRule").GetString());
            Assert.Equal(1, s.GetProperty("withoutLevel").GetInt32());
            Assert.Equal(Scoring.MaturityOf(s.GetProperty("percent").GetDouble()).Level, s.GetProperty("maturity").GetProperty("level").GetInt32());

            // A retired requirement can no longer be answered.
            int retired;
            await using (var db = api.Database())
                retired = (await db.SecurityRequirements.FirstAsync(r => r.Code == "1.2-EI/EE")).Id;
            Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync($"/api/assessments/{id}/responses/{retired}",
                new { score = 3, notApplicable = false, justification = "" })).StatusCode);

            // A restart does not touch the imported structure (NIS-22).
            await using (var db = api.Database()) ReferentialStore.EnsureStructure(db);
            Assert.Equal(3, (await Json(await admin.GetAsync(Url))).GetProperty("requirements").GetInt32());

            // Export read back by the import, under another label: same requirements, text and levels included.
            var export = await Json(await admin.GetAsync($"{Url}/structure/export"));
            var csv = export.GetProperty("csv").GetString()!;
            Assert.StartsWith("﻿Code;Objective;Objective title;Pillar;Theme;Targets;", csv);
            var again = await Json(await admin.PostAsJsonAsync($"{Url}/structure",
                Upload("export.csv", Encoding.UTF8.GetBytes(csv), "ReCyF test 2.6 bis", preview: true)));
            Assert.Equal(3, again.GetProperty("requirements").GetInt32());
            Assert.Equal(0, again.GetProperty("added").GetInt32());
            Assert.Equal(0, again.GetProperty("retired").GetInt32());
            Assert.Equal(1, again.GetProperty("withLevel").GetInt32());
            Assert.Equal(2, again.GetProperty("withText").GetInt32());
        }
        finally { await RestoreAsync(); }

        // Back to the built-in structure: the whole ReCyF, in force again.
        var restored = await Json(await admin.GetAsync(Url));
        Assert.Equal(ReferentialStore.Version, restored.GetProperty("version").GetString());
        Assert.Equal("Built in", restored.GetProperty("source").GetString());
        Assert.Equal(152, restored.GetProperty("requirements").GetInt32());
        Assert.Equal(20, restored.GetProperty("objectives").GetArrayLength());
    }

    [Fact]
    public async Task NIS_22_NIS_26_the_built_in_structure_is_in_English_and_its_export_reads_back()
    {
        var admin = api.Client();
        var current = await Json(await admin.GetAsync(Url));
        Assert.Equal("Built in", current.GetProperty("source").GetString());
        var objectives = current.GetProperty("objectives").EnumerateArray().ToList();
        Assert.Equal(("Inventory of information systems", "Governance"),
            (objectives[0].GetProperty("title").GetString(), objectives[0].GetProperty("pillar").GetString()));
        // The pillars of the built-in structure are those the import knows (NIS-26), never the French names.
        Assert.All(objectives, o => Assert.Contains(o.GetProperty("pillar").GetString(), StructureFile.Pillars));
        Assert.Equal("IS inventory", objectives[0].GetProperty("requirements")[0].GetProperty("theme").GetString());

        // The export of the built-in structure is read back by the import, unchanged (preview: nothing is saved).
        var csv = (await Json(await admin.GetAsync($"{Url}/structure/export"))).GetProperty("csv").GetString()!;
        var again = await Json(await admin.PostAsJsonAsync($"{Url}/structure",
            Upload("export.csv", Encoding.UTF8.GetBytes(csv), "ReCyF built-in export", preview: true)));
        Assert.Equal(152, again.GetProperty("requirements").GetInt32());
        Assert.Equal(0, again.GetProperty("added").GetInt32());
        Assert.Equal(0, again.GetProperty("retired").GetInt32());
        Assert.Equal(ReferentialStore.Version, (await Json(await admin.GetAsync(Url))).GetProperty("version").GetString());
    }

    [Fact]
    public async Task NIS_27_the_level_of_a_requirement_is_set_by_the_admin()
    {
        var admin = api.Client();
        var r = (await Json(await admin.GetAsync(Url))).GetProperty("objectives")[0].GetProperty("requirements")[0];
        var id = r.GetProperty("id").GetInt32();
        try
        {
            Assert.Equal(HttpStatusCode.Forbidden,
                (await api.Client("Manager", "lova.nis27").PutAsJsonAsync($"{Url}/requirements/{id}/level", new { level = 3 })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{Url}/requirements/{id}/level", new { level = 1 })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{Url}/requirements/{id}/level", new { level = 6 })).StatusCode);
            Assert.Equal(3, (await Json(await admin.PutAsJsonAsync($"{Url}/requirements/{id}/level", new { level = 3 }))).GetProperty("level").GetInt32());
            var after = (await Json(await admin.GetAsync(Url))).GetProperty("objectives")[0].GetProperty("requirements")[0];
            Assert.Equal(3, after.GetProperty("level").GetInt32());
            await Json(await admin.PutAsJsonAsync($"{Url}/requirements/{id}/level", new { level = (int?)null }));
            Assert.Equal(JsonValueKind.Null,
                (await Json(await admin.GetAsync(Url))).GetProperty("objectives")[0].GetProperty("requirements")[0].GetProperty("level").ValueKind);
        }
        finally { await RestoreAsync(); }
    }

    [Fact]
    public void NIS_28_maturity_by_levels_requires_3_at_each_tier()
    {
        // All levels held up to 3, not 4.
        var r = Scoring.MaturityFor(80, [(2, 3, false), (3, 3, false), (4, 2, false), (5, 3, false)]);
        Assert.Equal((3, Scoring.ByLevels, 0), (r.Maturity!.Level, r.Rule, r.WithoutLevel));
        // No level 2 held: 1 Initial; everything held: 5.
        Assert.Equal(1, Scoring.MaturityFor(90, [(2, 2, false), (3, 3, false)]).Maturity!.Level);
        Assert.Equal(5, Scoring.MaturityFor(100, [(2, 3, false), (5, 3, false)]).Maturity!.Level);
        // "Not applicable" excluded, even without a level; a requirement without an answer does not hold its tier.
        Assert.Equal(2, Scoring.MaturityFor(50, [(2, 3, false), (null, null, true), (3, null, false)]).Maturity!.Level);
        // An assessed requirement without a level: thresholds (NIS-12), and the number of requirements without a level.
        var partial = Scoring.MaturityFor(80, [(2, 3, false), (null, 3, false)]);
        Assert.Equal((4, Scoring.ByThresholds, 1), (partial.Maturity!.Level, partial.Rule, partial.WithoutLevel));
        // No level (built-in ReCyF): thresholds, without a flag; without a scored answer: no maturity.
        Assert.Equal((Scoring.ByThresholds, 0), (Scoring.MaturityFor(50, [(null, 2, false)]).Rule, Scoring.MaturityFor(50, [(null, 2, false)]).WithoutLevel));
        Assert.Null(Scoring.MaturityFor(null, [(2, null, false)]).Maturity);
    }
}

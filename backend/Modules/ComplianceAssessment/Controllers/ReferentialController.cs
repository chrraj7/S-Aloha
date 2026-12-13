using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Modules.ComplianceAssessment;

/// <summary>
/// NIS 2 framework: read by everyone, import of the requirement text by an administrator
/// (NIS-20, NIS-21; ADR-0012); structure imported, exported or restored, and levels of the
/// requirements, by an administrator (NIS-26, NIS-27; ADR-0028).
/// </summary>
[ApiController]
[Route("api/compliance/referential")]
[Authorize(Policy = "User")]
public class ReferentialController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        // Requirements retired from the structure in force: kept in the database, no longer shown (NIS-22).
        var objectives = (await db.SecurityObjectives.AsNoTracking().Include(o => o.Requirements)
            .OrderBy(o => o.Id).ToListAsync())
            .Select(o => (o, Active: o.Requirements.Where(r => !r.Retired).OrderBy(r => r.Order).ToList()))
            .Where(x => x.Active.Count > 0).ToList();
        var all = objectives.SelectMany(x => x.Active).ToList();
        var state = await db.ReferentialStates.AsNoTracking().FirstOrDefaultAsync();
        var imported = state is { Imported: true };
        return Ok(new
        {
            Version = imported ? state!.Version : ReferentialStore.Version,
            Source = imported ? "Imported" : "Built in",
            ImportedBy = imported ? state!.ImportedBy : null,
            ImportedAt = imported ? state!.ImportedAt : null,
            EmbeddedVersion = ReferentialStore.Version,
            // NIS-22: a built-in version newer than the one known at the import is flagged.
            NewerEmbedded = imported && state!.EmbeddedVersion != ReferentialStore.Version,
            Requirements = all.Count,
            WithText = all.Count(r => !string.IsNullOrEmpty(r.Text)),
            WithLevel = all.Count(r => r.Level is not null),
            LastImport = all.Max(r => r.TextImportedAt),
            Objectives = objectives.Select(x => new
            {
                x.o.Id, x.o.Title, x.o.Pillar,
                Requirements = x.Active.Select(r => new
                {
                    r.Id, r.Code, r.Theme, r.ForImportant, r.ForEssential, r.IsoControls, r.Text, r.Level
                })
            })
        });
    }

    [HttpPost("import")]
    [Authorize(Policy = "Admin")]
    [RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> Import(ReferentialImportDto dto)
    {
        try { return Ok(await ReferentialStore.ImportTextAsync(db, dto.Csv ?? "")); }
        catch (FormatException ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// NIS-26: import of a full structure, as CSV or XLSX (content in base64), under a new version
    /// label. Preview (<c>preview</c>) or save; all or nothing.
    /// </summary>
    [HttpPost("structure")]
    [Authorize(Policy = "Admin")]
    [RequestSizeLimit(8_000_000)]
    public async Task<IActionResult> ImportStructure(StructureImportDto dto)
    {
        var version = (dto.Version ?? "").Trim();
        if (version.Length == 0) return BadRequest(new { message = "Name the imported version (e.g. “ReCyF 2.6”)." });
        if (version.Length > 100) return BadRequest(new { message = "Version label longer than 100 characters." });
        if (await ReferentialStore.VersionUsedAsync(db, version))
            return Conflict(new { message = $"The label “{version}” is already used (version in force, built in or assessed): choose a new one." });
        byte[] content;
        try { content = Convert.FromBase64String(dto.Content ?? ""); }
        catch (FormatException) { return BadRequest(new { message = "Unreadable file content." }); }
        try
        {
            var parsed = StructureFile.Parse(StructureFile.Read(dto.FileName, content));
            var me = User.FindFirst("displayName")?.Value ?? User.Identity?.Name ?? "";
            return Ok(await ReferentialStore.ImportStructureAsync(db, parsed, version, dto.Preview, me));
        }
        catch (StructureFileException ex)
        {
            return BadRequest(new { message = ex.Message, errors = ex.Errors.Take(100) });
        }
    }

    /// <summary>NIS-26: structure in force, as a CSV read back by the import (text and levels included).</summary>
    [HttpGet("structure/export")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> ExportStructure() =>
        Ok(new { Version = await ReferentialStore.CurrentVersionAsync(db), Csv = await ReferentialStore.ExportStructureAsync(db) });

    /// <summary>NIS-26: going back to the built-in structure, realigned at once.</summary>
    [HttpPost("structure/embedded")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> RestoreEmbedded()
    {
        await ReferentialStore.RestoreEmbeddedAsync(db);
        return Ok(new { Version = ReferentialStore.Version });
    }

    /// <summary>NIS-27: level of a requirement in force, 2 to 5, or empty.</summary>
    [HttpPut("requirements/{id:int}/level")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> SetLevel(int id, LevelDto dto)
    {
        if (dto.Level is { } l && (l < StructureFile.MinLevel || l > StructureFile.MaxLevel))
            return BadRequest(new { message = $"The level goes from {StructureFile.MinLevel} to {StructureFile.MaxLevel}, or stays empty." });
        var r = await db.SecurityRequirements.FirstOrDefaultAsync(x => x.Id == id && !x.Retired);
        if (r is null) return NotFound();
        r.Level = dto.Level;
        await db.SaveChangesAsync();
        return Ok(new { r.Id, r.Code, r.Level });
    }
}

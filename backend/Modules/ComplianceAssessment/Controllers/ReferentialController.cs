using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;

namespace Tafarina.Api.Modules.ComplianceAssessment;

/// <summary>
/// Référentiel NIS 2 : consultation par tous, import du texte des exigences par un
/// administrateur (NIS-20, NIS-21 ; ADR-0012) ; structure importée, exportée ou rétablie, et
/// niveaux des exigences, par un administrateur (NIS-26, NIS-27 ; ADR-0028).
/// </summary>
[ApiController]
[Route("api/compliance/referential")]
[Authorize(Policy = "User")]
public class ReferentialController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        // Exigences retirées de la structure en vigueur : gardées en base, plus montrées (NIS-22).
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
            Source = imported ? "Importée" : "Embarquée",
            ImportedBy = imported ? state!.ImportedBy : null,
            ImportedAt = imported ? state!.ImportedAt : null,
            EmbeddedVersion = ReferentialStore.Version,
            // NIS-22 : une version embarquée plus récente que celle connue à l'import est signalée.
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
    /// NIS-26 : import d'une structure complète, en CSV ou XLSX (contenu en base64), sous un
    /// libellé de version nouveau. Aperçu (<c>preview</c>) ou enregistrement ; tout ou rien.
    /// </summary>
    [HttpPost("structure")]
    [Authorize(Policy = "Admin")]
    [RequestSizeLimit(8_000_000)]
    public async Task<IActionResult> ImportStructure(StructureImportDto dto)
    {
        var version = (dto.Version ?? "").Trim();
        if (version.Length == 0) return BadRequest(new { message = "Nommer la version importée (ex. « ReCyF 2.6 »)." });
        if (version.Length > 100) return BadRequest(new { message = "Libellé de version de plus de 100 caractères." });
        if (await ReferentialStore.VersionUsedAsync(db, version))
            return Conflict(new { message = $"Le libellé « {version} » est déjà employé (version en vigueur, embarquée ou évaluée) : en choisir un nouveau." });
        byte[] content;
        try { content = Convert.FromBase64String(dto.Content ?? ""); }
        catch (FormatException) { return BadRequest(new { message = "Contenu du fichier illisible." }); }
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

    /// <summary>NIS-26 : structure en vigueur, en CSV relu par l'import (texte et niveaux compris).</summary>
    [HttpGet("structure/export")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> ExportStructure() =>
        Ok(new { Version = await ReferentialStore.CurrentVersionAsync(db), Csv = await ReferentialStore.ExportStructureAsync(db) });

    /// <summary>NIS-26 : revenir à la structure embarquée, réalignée aussitôt.</summary>
    [HttpPost("structure/embedded")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> RestoreEmbedded()
    {
        await ReferentialStore.RestoreEmbeddedAsync(db);
        return Ok(new { Version = ReferentialStore.Version });
    }

    /// <summary>NIS-27 : niveau d'une exigence en vigueur, 2 à 5, ou vide.</summary>
    [HttpPut("requirements/{id:int}/level")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> SetLevel(int id, LevelDto dto)
    {
        if (dto.Level is { } l && (l < StructureFile.MinLevel || l > StructureFile.MaxLevel))
            return BadRequest(new { message = $"Le niveau va de {StructureFile.MinLevel} à {StructureFile.MaxLevel}, ou reste vide." });
        var r = await db.SecurityRequirements.FirstOrDefaultAsync(x => x.Id == id && !x.Retired);
        if (r is null) return NotFound();
        r.Level = dto.Level;
        await db.SaveChangesAsync();
        return Ok(new { r.Id, r.Code, r.Level });
    }
}

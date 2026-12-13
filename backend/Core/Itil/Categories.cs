using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Core.Itil;

/// <summary>ADM-50: incident or problem category, kept by the managers (SOC-27).</summary>
public class Category
{
    public static readonly string[] Practices = ["incident", "problem"];

    public int Id { get; set; }
    [MaxLength(20)] public string Practice { get; set; } = "incident";
    [MaxLength(100)] public string Name { get; set; } = "";
    public bool Active { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(100)] public string CreatedBy { get; set; } = "";

    /// <summary>
    /// ADM-51: a category entered or changed must be an active category of the practice — as soon as the practice has
    /// at least one; before that, the input stays free (new installation). Message (400) or null; the value is brought
    /// back to the exact name from the list.
    /// </summary>
    public static async Task<(string? Error, string Value)> CheckAsync(AppDbContext db, string practice, string? value, string? before)
    {
        var name = value?.Trim() ?? "";
        if (name == "" || string.Equals(name, before, StringComparison.OrdinalIgnoreCase)) return (null, name);
        var active = await db.Categories.AsNoTracking().Where(c => c.Practice == practice && c.Active).Select(c => c.Name).ToListAsync();
        if (active.Count == 0) return (null, name);
        var match = active.FirstOrDefault(c => string.Equals(c, name, StringComparison.OrdinalIgnoreCase));
        return match is not null ? (null, match)
            : ($"Unknown category: “{name}”. Categories: {string.Join(", ", active.Order())}.", name);
    }
}

public record CategoryView(int Id, string Practice, string Name, bool Active, int Usage);
public record CategoryDto(string Practice, string Name, bool Active = true);

/// <summary>ADM-50 to ADM-52: read by everyone (forms), kept by the managers (Settings).</summary>
[ApiController]
[Route("api/categories")]
[Authorize(Policy = "User")]
public class CategoriesController(AppDbContext db) : ControllerBase
{
    internal static Task<Dictionary<string, int>> UsageAsync(AppDbContext db, string practice) => practice == "incident"
        ? db.Incidents.AsNoTracking().Where(i => i.Category != "").GroupBy(i => i.Category.ToLower()).ToDictionaryAsync(g => g.Key, g => g.Count())
        : db.Problems.AsNoTracking().Where(p => p.Category != "").GroupBy(p => p.Category.ToLower()).ToDictionaryAsync(g => g.Key, g => g.Count());

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string practice)
    {
        if (Allowed.Check("Practice", practice, Category.Practices) is { } error) return BadRequest(new { message = error });
        var usage = await UsageAsync(db, practice);
        var list = await db.Categories.AsNoTracking().Where(c => c.Practice == practice).OrderBy(c => c.Name).ToListAsync();
        return Ok(list.Select(c => new CategoryView(c.Id, c.Practice, c.Name, c.Active, usage.GetValueOrDefault(c.Name.ToLower()))));
    }

    [HttpPost]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> Create(CategoryDto dto)
    {
        var c = new Category { CreatedBy = User.Identity?.Name ?? "" };
        if (await ApplyAsync(c, dto) is { } error) return BadRequest(new { message = error });
        db.Categories.Add(c);
        await db.SaveChangesAsync();
        return Ok(new CategoryView(c.Id, c.Practice, c.Name, c.Active, 0));
    }

    /// <summary>Rename or (de)activate. Renaming does not rewrite the existing records.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> Update(int id, CategoryDto dto)
    {
        var c = await db.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return NotFound();
        if (dto.Practice != c.Practice) return BadRequest(new { message = "A category does not change practice." });
        if (await ApplyAsync(c, dto) is { } error) return BadRequest(new { message = error });
        await db.SaveChangesAsync();
        return Ok(new CategoryView(c.Id, c.Practice, c.Name, c.Active, (await UsageAsync(db, c.Practice)).GetValueOrDefault(c.Name.ToLower())));
    }

    /// <summary>A category in use is not deleted: it is deactivated (409).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await db.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return NotFound();
        var used = (await UsageAsync(db, c.Practice)).GetValueOrDefault(c.Name.ToLower());
        if (used > 0) return Conflict(new { message = $"“{c.Name}” is used by {used} record(s): switch it off rather than delete it." });
        db.Categories.Remove(c);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<string?> ApplyAsync(Category c, CategoryDto dto)
    {
        if (Allowed.Check("Practice", dto.Practice, Category.Practices) is { } error) return error;
        var name = dto.Name?.Trim() ?? "";
        if (name == "") return "Name the category.";
        var key = name.ToLower();
        if (await db.Categories.AnyAsync(x => x.Id != c.Id && x.Practice == dto.Practice && x.Name.ToLower() == key))
            return $"The category “{name}” already exists.";
        c.Practice = dto.Practice; c.Name = name; c.Active = dto.Active;
        return Lengths.Check(c);
    }
}

/// <summary>
/// OPT-13: the categories of a practice, in the view of the public API, for the <c>features</c> container: a
/// neighbour only votes for an active category (TRI-03, ADM-51).
/// </summary>
[ApiController]
[Route("internal/categories")]
[Authorize(Policy = SAloha.Api.Core.Features.ContainerTokenHandler.Policy)]
[SAloha.Api.Core.Features.InternalFeature(SAloha.Api.Core.Features.FeatureCatalog.AssistedTriage)]
public class InternalCategoriesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string practice)
    {
        if (Allowed.Check("Practice", practice, Category.Practices) is { } error) return BadRequest(new { message = error });
        var usage = await CategoriesController.UsageAsync(db, practice);
        var list = await db.Categories.AsNoTracking().Where(c => c.Practice == practice).OrderBy(c => c.Name).ToListAsync();
        return Ok(list.Select(c => new CategoryView(c.Id, c.Practice, c.Name, c.Active, usage.GetValueOrDefault(c.Name.ToLower()))));
    }
}

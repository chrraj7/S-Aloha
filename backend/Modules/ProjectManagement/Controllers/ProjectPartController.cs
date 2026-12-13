using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ProjectManagement;

/// <summary>
/// CRUD of a project element, under /api/projects/{projectId}/…: scoped to the project,
/// component enabled (PRJ-03, 400 otherwise), rights (PRJ-04), closed or abandoned project
/// frozen (PRJ-07).
/// </summary>
[ApiController]
[Authorize(Policy = "User")]
public abstract class ProjectPartController<T, TDto, TView>(AppDbContext db) : ControllerBase where T : ProjectPart, new()
{
    /// <summary>A2 (ADR-0016): the API response for this component — never the EF entity.</summary>
    protected abstract TView View(T e);

    protected AppDbContext Db => db;
    /// <summary>ORG-12: the organisation's time.</summary>
    protected SAloha.Api.Core.Organisation.OrganisationClock Clock => HttpContext.RequestServices.GetRequiredService<SAloha.Api.Core.Organisation.OrganisationClock>();
    protected string Me => User.Identity?.Name ?? "";
    protected string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;

    /// <summary>Components one of which must be enabled to access this element.</summary>
    protected abstract string[] Components { get; }
    /// <summary>Structure of the project (phases, sprints, milestones): project manager or manager.</summary>
    protected virtual bool LeadOnly => false;
    protected abstract string? Apply(T e, TDto dto, Project project, bool creating);
    protected virtual IQueryable<T> Order(IQueryable<T> q) => q.OrderBy(x => x.Id);
    /// <summary>Checks that need the database (a single active sprint…).</summary>
    protected virtual Task<string?> ValidateAsync(T e, T? before) => Task.FromResult<string?>(null);
    protected virtual Task OnSavingAsync(T e, T? before) => Task.CompletedTask;

    private PerimeterScope? _scope;
    /// <summary>Scope of the user (PER-03), loaded once per request.</summary>
    protected async Task<PerimeterScope> ScopeAsync() =>
        _scope ??= await HttpContext.RequestServices.GetRequiredService<PerimeterAccess>().GetAsync();
    /// <summary>Project manager or manager of the project's perimeter; the scope is loaded by <see cref="ProjectAsync"/>.</summary>
    protected bool IsLead(Project p) => ProjectRights.IsLead(p, User, _scope!);

    /// <summary>The project, if the user can see it (PER-05); null otherwise.</summary>
    protected async Task<Project?> ProjectAsync(int projectId)
    {
        var p = await db.Projects.AsNoTracking().FirstOrDefaultAsync(x => x.Id == projectId);
        return p is not null && (await ScopeAsync()).Sees(p.PerimeterId) ? p : null;
    }

    /// <summary>
    /// Common guard of every route of the register: project visible, component enabled (PRJ-03) and,
    /// when writing, project not frozen (PRJ-07), then the project manager's right. An action route
    /// specific to a register (end-of-stage validation…) goes through it too.
    /// </summary>
    protected async Task<(Project? Project, IActionResult? Error)> Load(int projectId, bool writing)
    {
        var p = await ProjectAsync(projectId);
        if (p is null) return (null, NotFound());
        if (!Components.Any(p.Has))
            return (null, BadRequest(new { message = $"Component not switched on for this project ({p.Method})." }));
        if (writing && Project.Done.Contains(p.Status))
            return (null, BadRequest(new { message = $"Project {p.Status.ToLower()}: it can no longer be changed." }));
        if (writing && LeadOnly && !IsLead(p)) return (null, Forbid());
        return (p, null);
    }

    [HttpGet]
    public async Task<IActionResult> List(int projectId)
    {
        var (p, error) = await Load(projectId, false);
        if (error is not null) return error;
        return Ok((await Order(db.Set<T>().AsNoTracking().Where(x => x.ProjectId == p!.Id)).ToListAsync()).Select(View));
    }

    [HttpPost]
    public async Task<IActionResult> Create(int projectId, TDto dto)
    {
        var (p, error) = await Load(projectId, true);
        if (error is not null) return error;
        var e = new T { ProjectId = p!.Id, CreatedBy = Me };
        var message = Apply(e, dto, p, true) ?? Lengths.Check(e) ?? await ValidateAsync(e, null);
        if (message is not null) return BadRequest(new { message });
        await OnSavingAsync(e, null);
        db.Set<T>().Add(e);
        await db.SaveChangesAsync();
        return Ok(View(e));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int projectId, int id, TDto dto)
    {
        var (p, error) = await Load(projectId, true);
        if (error is not null) return error;
        var e = await db.Set<T>().FirstOrDefaultAsync(x => x.Id == id && x.ProjectId == projectId);
        if (e is null) return NotFound();
        var before = (T)db.Entry(e).OriginalValues.ToObject();
        var message = Apply(e, dto, p!, false) ?? Lengths.Check(e) ?? await ValidateAsync(e, before);
        if (message is not null) return BadRequest(new { message });
        await OnSavingAsync(e, before);
        await db.SaveChangesAsync();
        return Ok(View(e));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int projectId, int id)
    {
        var (p, error) = await Load(projectId, true);
        if (error is not null) return error;
        // Deleting stays a project manager's act, even for an element open to everyone.
        if (!IsLead(p!)) return Forbid();
        var e = await db.Set<T>().FirstOrDefaultAsync(x => x.Id == id && x.ProjectId == projectId);
        if (e is null) return NotFound();
        db.Set<T>().Remove(e);
        await db.SaveChangesAsync();
        return NoContent();
    }

    protected static string? Required(string? value, string label) =>
        string.IsNullOrWhiteSpace(value) ? $"{label}: required field." : null;
}

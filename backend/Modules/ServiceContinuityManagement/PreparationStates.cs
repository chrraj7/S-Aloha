using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;
using Tafarina.Api.Modules.KnowledgeManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// SCM-41 : l'état d'un point de préparation dans un périmètre qui tient sa préparation — l'organisation, ou un périmètre
/// que l'Admin a désigné. Sans ligne, le point est « À faire ».
/// </summary>
public class PreparationState
{
    public const string Todo = "À faire", Ready = "Prêt", NotApplicable = "Sans objet", ToReview = "À revoir";
    public static readonly string[] Statuses = [Todo, Ready, NotApplicable];

    public int Id { get; set; }
    public int PerimeterId { get; set; }
    public int PointId { get; set; }
    [MaxLength(20)] public string Status { get; set; } = Todo;
    /// <summary>Le motif d'un point Sans objet.</summary>
    [MaxLength(500)] public string? Reason { get; set; }
    [MaxLength(10)] public string? OwnerType { get; set; }
    [MaxLength(200)] public string? OwnerId { get; set; }
    [MaxLength(250)] public string? OwnerDisplayName { get; set; }
    /// <summary>La mention : où se trouve l'élément et comment s'en servir, lue des seuls gestionnaires du périmètre qui tient l'état. Jamais un secret.</summary>
    [MaxLength(500)] public string? Note { get; set; }
    /// <summary>Les articles de connaissance Publiés qui prouvent un point Prêt ; aucun pour un point sensible.</summary>
    public int[] ArticleIds { get; set; } = [];
    /// <summary>Le jour où le point a été dit Prêt, ou revu : il se revoit 12 mois après.</summary>
    public DateTime? ReviewedOn { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(250)] public string UpdatedBy { get; set; } = "";
}

public record PreparationStateDto(string? Status, string? Reason, string? OwnerType, string? OwnerId, string? OwnerDisplayName, string? Note, int[]? ArticleIds, bool? Reviewed);
/// <summary>Un article relié à un point ; <c>Hidden</c> : d'un périmètre que le lecteur ne voit pas, et plus Publié (PER-08).</summary>
public record PreparationArticle(int Id, string Reference, string Title, string Status, DateTime? ReviewDate, bool Usable, bool Hidden = false);
public record PreparationRate(int Ready, int Total, double? Percent);
public record PreparationPointState(int PointId, string Reference, string Theme, string Title, string Description, string Origin, bool Sensitive,
    string Status, string Effective, string? ToReviewWhy, string? Reason, string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    bool HasNote, string? Note, IReadOnlyList<PreparationArticle> Articles, DateTime? ReviewedOn, DateTime? ReviewDueOn);

public static class PreparationStates
{
    /// <summary>Le périmètre dont un périmètre lit l'état : le sien s'il tient sa préparation, sinon celui de l'organisation.</summary>
    public static int Holder(int perimeterId, ContinuitySettings settings) =>
        perimeterId == Perimeter.DefaultId || settings.OwnPreparationPerimeters.Contains(perimeterId) ? perimeterId : Perimeter.DefaultId;

    /// <summary>KB-17 : un article prouve tant qu'il est Publié et que sa revue n'est pas échue.</summary>
    public static bool Usable(string status, DateTime? reviewDate, DateTime today) => status == "Publié" && !(reviewDate < today);

    /// <summary>
    /// Pourquoi un point Prêt est « À revoir », ou null s'il est à jour : sa revue annuelle est passée, ou tous ses articles
    /// sont archivés ou en revue échue.
    /// </summary>
    public static string? ToReviewWhy(PreparationState s, IReadOnlyCollection<PreparationArticle> articles, DateTime today)
    {
        if (s.Status != PreparationState.Ready) return null;
        if (s.ReviewedOn is not { } reviewed || reviewed.AddMonths(12) < today) return "Revue annuelle passée.";
        return articles.Count > 0 && articles.All(a => !a.Usable) ? "Tous ses articles sont archivés ou en revue échue." : null;
    }

    /// <summary>Taux de préparation : points Prêts et à jour / points actifs hors Sans objet.</summary>
    public static PreparationRate Rate(IEnumerable<PreparationPointState> points)
    {
        var counted = points.Where(p => p.Effective != PreparationState.NotApplicable).ToList();
        var ready = counted.Count(p => p.Effective == PreparationState.Ready);
        return new PreparationRate(ready, counted.Count, counted.Count == 0 ? null : Math.Round(100.0 * ready / counted.Count, 1));
    }

    private const string HiddenArticle = "Enregistrement d'un autre périmètre";

    /// <summary>
    /// L'état des points actifs tenu par <paramref name="holder"/>, dans l'ordre du référentiel. La mention n'est rendue
    /// qu'avec <paramref name="withNotes"/> : à qui gère le périmètre qui tient l'état. Avec <paramref name="reader"/>, un
    /// article qui n'est plus Publié ne se lit que s'il est dans un périmètre du lecteur : Publié, il était partagé de tous
    /// (PER-05) ; archivé ou repassé en revue, il ne l'est plus, et un périmètre qui suit l'état de l'organisation n'en voit
    /// ni la référence ni le titre (PER-08). Masqué, il compte toujours pour « À revoir ».
    /// </summary>
    public static async Task<List<PreparationPointState>> ReadAsync(AppDbContext db, int holder, DateTime today, bool withNotes, PerimeterScope? reader = null)
    {
        var points = await db.PreparationPoints.AsNoTracking().Where(p => p.Active).OrderBy(p => p.Position).ThenBy(p => p.Id).ToListAsync();
        var states = await db.PreparationStates.AsNoTracking().Where(s => s.PerimeterId == holder).ToDictionaryAsync(s => s.PointId);
        var ids = states.Values.SelectMany(s => s.ArticleIds).Distinct().ToList();
        var articles = ids.Count == 0 ? [] : (await db.KnowledgeArticles.AsNoTracking().Where(a => ids.Contains(a.Id))
            .Select(a => new { a.Id, a.Reference, a.Title, a.Status, a.ReviewDate, a.PerimeterId }).ToListAsync())
            .ToDictionary(a => a.Id, a => reader is not null && a.Status != "Publié" && !reader.Sees(a.PerimeterId)
                ? new PreparationArticle(0, "", HiddenArticle, "", null, false, true)
                : new PreparationArticle(a.Id, a.Reference, a.Title, a.Status, a.ReviewDate, Usable(a.Status, a.ReviewDate, today)));
        return points.Select(p =>
        {
            var s = states.GetValueOrDefault(p.Id) ?? new PreparationState { PointId = p.Id };
            var linked = s.ArticleIds.Where(articles.ContainsKey).Select(id => articles[id]).ToList();
            var why = ToReviewWhy(s, linked, today);
            return new PreparationPointState(p.Id, p.Reference, p.Theme, p.Title, p.Description, p.Origin, p.Sensitive,
                s.Status, why is null ? s.Status : PreparationState.ToReview, why, s.Reason, s.OwnerType, s.OwnerId, s.OwnerDisplayName,
                !string.IsNullOrEmpty(s.Note), withNotes ? s.Note : null, linked, s.ReviewedOn, s.Status == PreparationState.Ready ? s.ReviewedOn?.AddMonths(12) : null);
        }).ToList();
    }
}

/// <summary>
/// SCM-41 : l'état de préparation. Il se lit des gestionnaires d'un périmètre : le sien s'il tient sa préparation, sinon
/// celui de l'organisation, qu'il suit. Il se tient par les gestionnaires du périmètre qui le tient.
/// </summary>
[ApiController]
[Route("api/continuity/preparation")]
[Authorize(Policy = "User")]
public class ContinuityPreparationController(AppDbContext db, PerimeterAccess access, OrganisationClock clock) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;
    private IActionResult Refuse(string message) => BadRequest(new { message });

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? perimeter)
    {
        var scope = await access.GetAsync();
        var id = perimeter ?? Perimeter.DefaultId;
        var asked = await db.Perimeters.AsNoTracking().Where(p => p.Id == id && p.DeletedAt == null).Select(p => new { p.Id, p.Name }).FirstOrDefaultAsync();
        if (asked is null) return NotFound();
        if (!scope.ManagerOn(id)) return Forbid();
        var holderId = PreparationStates.Holder(id, await ContinuitySettings.ReadAsync(db));
        var holder = holderId == id ? asked : await db.Perimeters.AsNoTracking().Where(p => p.Id == holderId).Select(p => new { p.Id, p.Name }).FirstAsync();
        var canEdit = scope.ManagerOn(holderId);
        var points = await PreparationStates.ReadAsync(db, holderId, clock.Today, canEdit, scope);
        return Ok(new
        {
            Perimeter = asked, Holder = holder, Follows = holderId != id, CanEdit = canEdit, Rate = PreparationStates.Rate(points),
            PreparationPoints.Source, Points = points,
        });
    }

    /// <summary>
    /// Tient l'état d'un point actif, dans un périmètre qui tient sa préparation : état, motif d'un Sans objet, responsable,
    /// preuve d'un point Prêt (articles Publiés ou mention ; la mention seule pour un point sensible), revue. Un champ absent
    /// ne change pas.
    /// </summary>
    [HttpPut("{pointId:int}")]
    public async Task<IActionResult> Put(int pointId, [FromQuery] int? perimeter, PreparationStateDto dto)
    {
        var scope = await access.GetAsync();
        var id = perimeter ?? Perimeter.DefaultId;
        if (!await db.Perimeters.AnyAsync(p => p.Id == id && p.DeletedAt == null)) return NotFound();
        if (!scope.ManagerOn(id)) return Forbid();
        if (PreparationStates.Holder(id, await ContinuitySettings.ReadAsync(db)) != id)
            return Refuse("Ce périmètre suit l'état de préparation de l'organisation : il se tient sur le périmètre « Organisation ».");
        var point = await db.PreparationPoints.AsNoTracking().FirstOrDefaultAsync(p => p.Id == pointId);
        if (point is null) return NotFound();
        if (!point.Active) return Refuse("Ce point est désactivé : son état ne se tient plus.");
        if (Allowed.Check("État", dto.Status, PreparationState.Statuses, optional: true) is { } bad) return Refuse(bad);

        var s = await db.PreparationStates.FirstOrDefaultAsync(x => x.PerimeterId == id && x.PointId == pointId);
        if (s is null) db.PreparationStates.Add(s = new PreparationState { PerimeterId = id, PointId = pointId });
        var before = s.Status;
        s.Status = dto.Status ?? s.Status;
        if (dto.Reason is not null) s.Reason = Blank(dto.Reason);
        if (dto.Note is not null) s.Note = Blank(dto.Note);
        if (dto.OwnerId is not null)
            (s.OwnerType, s.OwnerId, s.OwnerDisplayName) = Blank(dto.OwnerId) is { } who
                ? (dto.OwnerType == "Group" ? "Group" : "User", who, Blank(dto.OwnerDisplayName) ?? who) : (null, null, null);
        if (dto.ArticleIds is not null) s.ArticleIds = dto.ArticleIds.Distinct().ToArray();

        if (s.Status == PreparationState.NotApplicable && s.Reason is null) return Refuse("Donner le motif pour lequel ce point est sans objet.");
        if (s.Status != PreparationState.NotApplicable) s.Reason = null;
        if (point.Sensitive && s.ArticleIds.Length > 0)
            return Refuse("Ce point est sensible : sa preuve ne se publie pas. Un article Publié se lit de toute l'organisation ; donner une mention, lue des seuls gestionnaires.");
        if (dto.ArticleIds is { Length: > 0 })
        {
            var found = await db.KnowledgeArticles.AsNoTracking().Where(a => s.ArticleIds.Contains(a.Id)).Select(a => new { a.Id, a.Reference, a.Status }).ToListAsync();
            if (found.Count != s.ArticleIds.Length) return Refuse("Un des articles n'existe pas.");
            if (found.FirstOrDefault(a => a.Status != "Publié") is { } draft) return Refuse($"L'article {draft.Reference} n'est pas Publié : seul un article Publié prouve un point.");
        }
        if (s.Status == PreparationState.Ready && s.ArticleIds.Length == 0 && s.Note is null)
            return Refuse(point.Sensitive ? "Un point Prêt se prouve : donner la mention qui dit où se trouve l'élément et comment s'en servir."
                : "Un point Prêt se prouve : relier un article de connaissance Publié, ou donner une mention.");
        if (Lengths.Check(s) is { } tooLong) return Refuse(tooLong);
        // Dit Prêt, ou revu : la revue annuelle repart d'aujourd'hui.
        if (s.Status == PreparationState.Ready && (before != PreparationState.Ready || dto.Reviewed == true || s.ReviewedOn is null)) s.ReviewedOn = clock.Today;
        if (s.Status != PreparationState.Ready) s.ReviewedOn = null;
        (s.UpdatedAt, s.UpdatedBy) = (DateTime.UtcNow, MyDisplay);
        await db.SaveChangesAsync();
        return Ok((await PreparationStates.ReadAsync(db, id, clock.Today, true, scope)).First(p => p.PointId == pointId));
    }

    private static string? Blank(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}

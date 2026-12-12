using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Comments;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Organisation;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.IncidentManagement;
using SAloha.Api.Modules.KnowledgeManagement;
using SAloha.Api.Modules.ProblemManagement;

namespace SAloha.Api.Core.Features;

/// <summary>RED-01 : les tâches de la rédaction assistée, leur libellé, l'enregistrement visé et le champ proposé.</summary>
public static class AssistedDraftingTasks
{
    public const string Article = "article", Review = "review";

    public static readonly Dictionary<string, string> Labels = new() { [Article] = "Article", [Review] = "Major incident review" };

    /// <summary>Article : un incident, champ <c>article</c> ; revue : un problème, sa description.</summary>
    public static readonly Dictionary<string, (string TargetType, string Field)> Targets = new()
    {
        [Article] = ("incident", "article"), [Review] = ("problem", "description"),
    };
}

/// <summary>
/// RED-04 : une demande de brouillon, née d'un clic (RED-02). Demandée, puis En cours, Terminée (brouillon déposé) ou En
/// échec (motif) ; une seule ouverte par tâche et par fiche (index unique filtré). Elle garde les droits du demandeur au
/// moment de la demande (RED-03) : le conteneur lit les sources avec eux, et le brouillon n'est visible que de lui.
/// </summary>
public class AssistedDraftingRequest : IHasPerimeter
{
    public const string Requested = "Requested", Running = "In progress", Done = "Done", Failed = "Failed";
    public static readonly string[] Statuses = [Requested, Running, Done, Failed];
    public static readonly string[] ActiveStatuses = [Requested, Running];

    public int Id { get; set; }
    [MaxLength(20)] public string Task { get; set; } = "";
    [MaxLength(20)] public string TargetType { get; set; } = "";
    public int TargetId { get; set; }
    /// <summary>Périmètre de la fiche visée (fil d'événements, OPT-12).</summary>
    public int PerimeterId { get; set; }
    [MaxLength(20)] public string Status { get; set; } = Requested;
    [MaxLength(500)] public string? Reason { get; set; }
    /// <summary>Brouillon déposé (proposition), une fois Terminée.</summary>
    public int? ProposalId { get; set; }
    /// <summary>RED-06, RED-07, RED-11 : brouillons écartés par la validation (schéma, fait absent des sources).</summary>
    public int DiscardedSchema { get; set; }
    public int DiscardedFacts { get; set; }
    /// <summary>Compte du demandeur, en minuscules (M2).</summary>
    [MaxLength(100)] public string RequestedBy { get; set; } = "";
    [MaxLength(200)] public string RequestedByDisplayName { get; set; } = "";
    /// <summary>RED-03 : portée du demandeur à la demande — globale (Admin), sinon son rôle par périmètre, en JSON.</summary>
    public bool RequesterGlobal { get; set; }
    public string RequesterRolesJson { get; set; } = "{}";
    /// <summary>Ses groupes AD, en minuscules, en JSON : notes de travail (SOC-24).</summary>
    public string RequesterGroupsJson { get; set; } = "[]";
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    /// <summary>Dernier compte rendu du conteneur ; sans nouvelles dans le délai réglé, la demande passe En échec.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public PerimeterScope RequesterScope() => new(RequesterGlobal,
        JsonSerializer.Deserialize<Dictionary<int, string>>(RequesterRolesJson) ?? []);

    public List<string> RequesterGroups() => JsonSerializer.Deserialize<List<string>>(RequesterGroupsJson) ?? [];
}

public record AssistedDraftingRequestView(int Id, string Task, string TargetType, int TargetId, string Status, string? Reason,
    int? ProposalId, DateTime RequestedAt, DateTime? StartedAt, DateTime? FinishedAt)
{
    public static AssistedDraftingRequestView From(AssistedDraftingRequest r) => new(r.Id, r.Task, r.TargetType, r.TargetId, r.Status,
        r.Reason, r.ProposalId, r.RequestedAt, r.StartedAt, r.FinishedAt);
}

/// <summary>
/// RED-13 : réglages de la rédaction assistée, par l'Admin (OPT-02) : tâches proposées, bornes des sources, demandes par
/// utilisateur et par heure, délai d'une demande. Une tâche retirée ne se demande plus.
/// </summary>
public record AssistedDraftingSettings : IFeatureSettings
{
    public const int MinComments = 1, MaxComments = 50, MinCommentChars = 200, MinCommentsChars = 1000, MaxCommentsChars = 32000,
        MinPerHour = 1, MaxPerHour = 200, MinTimeout = 2, MaxTimeout = 60;

    public static readonly string[] DefaultTasks = [AssistedDraftingTasks.Article, AssistedDraftingTasks.Review];

    public string[] Tasks { get; init; } = [.. DefaultTasks];
    /// <summary>RED-05 : les derniers commentaires envoyés (20), leurs caractères chacun (1 000) et en tout (8 000).</summary>
    public int Comments { get; init; } = 20;
    public int CommentChars { get; init; } = 1000;
    public int CommentsChars { get; init; } = 8000;
    public int RequestsPerHour { get; init; } = 20;
    public int TimeoutMinutes { get; init; } = 10;

    public string? Error()
    {
        static string? Range(string label, int v, int min, int max) => v < min || v > max ? $"{label}: from {min} to {max}." : null;
        if (Tasks is null) return "Proposed tasks: a list is expected.";
        if (Tasks.FirstOrDefault(t => !AssistedDraftingTasks.Labels.ContainsKey(t ?? "")) is { } unknown)
            return $"Unknown task: “{unknown}”. Values: {string.Join(", ", AssistedDraftingTasks.Labels.Keys)}.";
        return Range("Comments at most", Comments, MinComments, MaxComments)
            ?? Range("Characters per comment", CommentChars, MinCommentChars, Comment.MaxBody)
            ?? Range("Characters of comments in all", CommentsChars, MinCommentsChars, MaxCommentsChars)
            ?? (CommentsChars < CommentChars ? "Characters of comments in all: no fewer than per comment." : null)
            ?? Range("Requests per user per hour", RequestsPerHour, MinPerHour, MaxPerHour)
            ?? Range("Request time limit (min)", TimeoutMinutes, MinTimeout, MaxTimeout);
    }

    /// <summary>Les tâches sans doublon, dans l'ordre de RED-01.</summary>
    public AssistedDraftingSettings Normalized() => this with { Tasks = [.. AssistedDraftingTasks.Labels.Keys.Where(Tasks.Contains)] };

    public IEnumerable<(string Label, string Value)> Traced()
    {
        static string N(int v) => v.ToString(CultureInfo.InvariantCulture);
        var tasks = Normalized().Tasks;
        yield return ("Proposed tasks", tasks.Length == 0 ? "none" : string.Join(", ", tasks.Select(t => AssistedDraftingTasks.Labels[t])));
        yield return ("Comments at most", N(Comments));
        yield return ("Characters per comment", N(CommentChars));
        yield return ("Characters of comments in all", N(CommentsChars));
        yield return ("Requests per user per hour", N(RequestsPerHour));
        yield return ("Request time limit (min)", N(TimeoutMinutes));
    }

    public static AssistedDraftingSettings Of(OptionalFeature? row) => FeatureSettings.Read(row, () => new AssistedDraftingSettings());

    public static async Task<AssistedDraftingSettings> ReadAsync(AppDbContext db, CancellationToken ct = default) =>
        Of(await FeatureSettings.RowAsync(db, FeatureCatalog.AssistedDrafting, ct));
}

/// <summary>
/// RED-06 : un brouillon d'article, valeur de la proposition (JSON) et saisie de son acceptation : type (KB-01), titre
/// (200), résumé (500), contenu Markdown (8 000), mots-clés (10 au plus).
/// </summary>
public record ArticleDraft(string? Type, string? Title, string? Summary, string? Content, string[]? Keywords)
{
    public const int MaxTitle = 200, MaxSummary = 500, MaxContent = 8000, MaxKeywords = 10, MaxKeywordsText = 300;
    /// <summary>Le JSON du brouillon : son texte (contenu, titre, résumé, mots-clés) et l'écriture JSON.</summary>
    public const int MaxValue = 12000;

    public static ArticleDraft? Parse(string? json)
    {
        try { return string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<ArticleDraft>(json, JsonSerializerOptions.Web); }
        catch (JsonException) { return null; }
    }

    /// <summary>Textes rognés, mots-clés sans vide ni doublon.</summary>
    public ArticleDraft Normalized() => new(Type?.Trim(), Title?.Trim(), Summary?.Trim() ?? "", Content?.Trim(),
        (Keywords ?? []).Select(k => k?.Trim() ?? "").Where(k => k.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray());

    public string KeywordsText => string.Join(", ", Keywords ?? []);

    public string? Error()
    {
        if (!KnowledgeArticle.Types.Contains(Type))
            return $"Unknown article type: “{Type}”. Values: {string.Join(", ", KnowledgeArticle.Types)}.";
        if (string.IsNullOrWhiteSpace(Title)) return "Empty article title.";
        if (Title.Length > MaxTitle) return $"Article title: {MaxTitle} characters at most.";
        if ((Summary?.Length ?? 0) > MaxSummary) return $"Article summary: {MaxSummary} characters at most.";
        if (string.IsNullOrWhiteSpace(Content)) return "Empty article content.";
        if (Content.Length > MaxContent) return $"Article content: {MaxContent} characters at most.";
        if ((Keywords?.Length ?? 0) > MaxKeywords) return $"Keywords: {MaxKeywords} at most.";
        if (KeywordsText.Length > MaxKeywordsText) return $"Keywords: {MaxKeywordsText} characters at most in all.";
        return null;
    }

    public string Json() => JsonSerializer.Serialize(this, JsonSerializerOptions.Web);

    /// <summary>OPT-14 : contrôle de la valeur déposée par le conteneur.</summary>
    public static Task<string?> ValidateAsync(AppDbContext _, object __, string value) =>
        Task.FromResult(Parse(value)?.Normalized().Error() ?? (Parse(value) is null ? "Unreadable article draft: JSON expected." : null));
}

/// <summary>RED-01, RED-09 : la revue d'un incident majeur remplit la description du problème, ou s'y ajoute.</summary>
public static class ReviewDraft
{
    public const int MaxLength = 8000;
    public const string Heading = "## Major incident review";

    /// <summary>La description qu'« Remplir la description » propose : la revue seule, ou la description puis la revue sous son intertitre.</summary>
    public static string Combine(string? current, string review) =>
        string.IsNullOrWhiteSpace(current) ? review : $"{current.TrimEnd()}\n\n{Heading}\n\n{review}";
}

public static class AssistedDrafting
{
    /// <summary>RED-04 : sans compte rendu du conteneur dans le délai réglé, une demande ouverte passe En échec.</summary>
    public static async Task ExpireStaleAsync(AppDbContext db, AssistedDraftingSettings settings, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var limit = now.AddMinutes(-settings.TimeoutMinutes);
        await db.AssistedDraftingRequests.Where(r => AssistedDraftingRequest.ActiveStatuses.Contains(r.Status) && r.UpdatedAt < limit)
            .ExecuteUpdateAsync(u => u.SetProperty(r => r.Status, AssistedDraftingRequest.Failed)
                .SetProperty(r => r.Reason, $"No report from the container for {settings.TimeoutMinutes} minutes.")
                .SetProperty(r => r.FinishedAt, now).SetProperty(r => r.UpdatedAt, now), ct);
    }

    /// <summary>Identifiants des incidents reliés à un problème, dans un sens ou dans l'autre.</summary>
    public static async Task<List<int>> IncidentsOfProblemAsync(AppDbContext db, int problem) =>
        await db.ItemLinks.AsNoTracking()
            .Where(l => (l.FromType == "problem" && l.FromId == problem && l.ToType == "incident")
                     || (l.ToType == "problem" && l.ToId == problem && l.FromType == "incident"))
            .Select(l => l.FromType == "incident" ? l.FromId : l.ToId).Distinct().ToListAsync();

    /// <summary>RED-03 : le compte et les droits que la demande garde, lus sur l'utilisateur connecté.</summary>
    public static void Stamp(AssistedDraftingRequest r, System.Security.Claims.ClaimsPrincipal user, PerimeterScope scope)
    {
        r.RequestedBy = user.MeKey();
        r.RequestedByDisplayName = user.FindFirst("displayName")?.Value ?? user.Identity?.Name ?? "";
        r.RequesterGlobal = scope.Global;
        r.RequesterRolesJson = JsonSerializer.Serialize(scope.Roles);
        r.RequesterGroupsJson = JsonSerializer.Serialize(user.GroupKeys());
    }
}

/// <summary>Demande d'un brouillon (RED-02) : tâche, et la fiche visée (type et identifiant).</summary>
public record DraftingRequestInput(string? Task, string? TargetType, int TargetId);

/// <summary>
/// RED-02 à RED-04 : demander un brouillon et suivre sa demande, pour le seul demandeur. La rédaction assistée coupée, les
/// routes n'existent pas (OPT-04).
/// </summary>
[ApiController]
[Route("api/assisted-drafting")]
[Authorize(Policy = "User")]
[RequiresFeature(FeatureCatalog.AssistedDrafting)]
public class AssistedDraftingController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    private string MeKey => User.MeKey();

    /// <summary>
    /// RED-13 : ce que l'interface doit savoir des réglages : les tâches proposées ; RED-11 : la durée habituelle d'une demande
    /// de chaque tâche (médiane des demandes terminées sur 30 jours, en secondes), affichée pendant la préparation.
    /// </summary>
    [HttpGet("settings")]
    public async Task<IActionResult> Settings()
    {
        var ct = HttpContext.RequestAborted;
        var since = DateTime.UtcNow.AddDays(-30);
        var done = await db.AssistedDraftingRequests.AsNoTracking()
            .Where(r => r.Status == AssistedDraftingRequest.Done && r.FinishedAt != null && r.RequestedAt >= since)
            .Select(r => new { r.Task, r.RequestedAt, r.FinishedAt }).ToListAsync(ct);
        return Ok(new
        {
            (await AssistedDraftingSettings.ReadAsync(db, ct)).Normalized().Tasks,
            UsualSeconds = AssistedDraftingTasks.Labels.Keys.ToDictionary(t => t, t =>
                AssistedDraftingMeasure.UsualSeconds(done.Where(r => r.Task == t).Select(r => (r.FinishedAt!.Value - r.RequestedAt).TotalSeconds))),
        });
    }

    [HttpPost("requests")]
    public async Task<IActionResult> Create(DraftingRequestInput input)
    {
        var task = input.Task?.Trim() ?? "";
        if (!AssistedDraftingTasks.Targets.TryGetValue(task, out var target))
            return BadRequest(new { message = $"Unknown task: “{task}”. Values: {string.Join(", ", AssistedDraftingTasks.Labels.Keys)}." });
        var settings = await AssistedDraftingSettings.ReadAsync(db);
        if (!settings.Tasks.Contains(task))
            return BadRequest(new { message = $"Task not proposed by the administrator: “{AssistedDraftingTasks.Labels[task]}”." });
        if ((input.TargetType ?? target.TargetType) != target.TargetType)
            return BadRequest(new { message = $"The task “{AssistedDraftingTasks.Labels[task]}” targets a record of type “{target.TargetType}”." });

        // RED-03 : article, quiconque voit l'incident ; revue, qui peut modifier le problème (gestionnaire, PER-06).
        var scope = await access.GetAsync();
        int perimeter;
        if (task == AssistedDraftingTasks.Article)
        {
            var incident = await db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == input.TargetId);
            if (incident is null || !scope.Sees(incident.PerimeterId)) return NotFound();
            // RED-01 : un incident Résolu ou Clos dont la résolution est renseignée.
            if (!Incident.Done.Contains(incident.Status))
                return BadRequest(new { message = "An article draft is prepared from a resolved or closed incident." });
            if (string.IsNullOrWhiteSpace(incident.Resolution))
                return BadRequest(new { message = "The incident's resolution is not filled in." });
            perimeter = incident.PerimeterId;
        }
        else
        {
            var problem = await db.Problems.AsNoTracking().FirstOrDefaultAsync(p => p.Id == input.TargetId);
            if (problem is null || !scope.Sees(problem.PerimeterId)) return NotFound();
            if (!scope.ManagerOn(problem.PerimeterId)) return Forbid();
            // RED-01 : un problème relié à au moins un incident majeur que le demandeur voit (les autres n'entrent pas, RED-03).
            var linked = await AssistedDrafting.IncidentsOfProblemAsync(db, problem.Id);
            var majors = await db.Incidents.AsNoTracking().Where(i => linked.Contains(i.Id) && i.IsMajor).Select(i => i.PerimeterId).ToListAsync();
            if (!majors.Any(scope.Sees))
                return BadRequest(new { message = "This problem is linked to no major incident." });
            perimeter = problem.PerimeterId;
        }

        await AssistedDrafting.ExpireStaleAsync(db, settings);
        if (await db.AssistedDraftingRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Task == task && r.TargetType == target.TargetType
                && r.TargetId == input.TargetId && AssistedDraftingRequest.ActiveStatuses.Contains(r.Status)) is { } open)
            return Conflict(new { message = $"A draft is already being prepared for this record (request no. {open.Id})." });
        var hourAgo = DateTime.UtcNow.AddHours(-1);
        if (await db.AssistedDraftingRequests.CountAsync(r => r.RequestedBy == MeKey && r.RequestedAt > hourAgo) >= settings.RequestsPerHour)
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new { message = $"{settings.RequestsPerHour} draft requests per hour at most: try again later." });

        var request = new AssistedDraftingRequest { Task = task, TargetType = target.TargetType, TargetId = input.TargetId, PerimeterId = perimeter };
        AssistedDrafting.Stamp(request, User, scope);
        db.AssistedDraftingRequests.Add(request);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Deux demandes simultanées : l'index unique des demandes ouvertes n'en garde qu'une.
            return Conflict(new { message = "A draft has just been requested for this record." });
        }
        return Accepted(AssistedDraftingRequestView.From(request));
    }

    /// <summary>RED-04 : état d'une demande, pour son seul demandeur ; une autre n'existe pas.</summary>
    [HttpGet("requests/{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        await AssistedDrafting.ExpireStaleAsync(db, await AssistedDraftingSettings.ReadAsync(db));
        var r = await db.AssistedDraftingRequests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.RequestedBy == MeKey);
        return r is null ? NotFound() : Ok(AssistedDraftingRequestView.From(r));
    }

    /// <summary>
    /// Les demandes de l'utilisateur sur une fiche, les plus récentes d'abord (10) : l'état « En préparation… » se retrouve
    /// en revenant sur la fiche.
    /// </summary>
    [HttpGet("requests")]
    public async Task<IActionResult> List([FromQuery] string targetType, [FromQuery] int targetId)
    {
        await AssistedDrafting.ExpireStaleAsync(db, await AssistedDraftingSettings.ReadAsync(db));
        var items = await db.AssistedDraftingRequests.AsNoTracking()
            .Where(r => r.RequestedBy == MeKey && r.TargetType == targetType && r.TargetId == targetId)
            .OrderByDescending(r => r.Id).Take(10).ToListAsync();
        return Ok(items.Select(AssistedDraftingRequestView.From));
    }
}

/// <summary>Compte rendu du conteneur : nouvel état, motif d'un échec, brouillons écartés par la validation.</summary>
public record DraftingReport(string? Status, string? Reason, int? DiscardedSchema, int? DiscardedFacts);

/// <summary>RED-08 : noms de forme <c>prenom.nom</c> relevés dans les sources, à vérifier dans l'annuaire.</summary>
public record DraftingAccountsInput(List<string?>? Names);

/// <summary>Un enregistrement lié, tel que le demandeur le voit.</summary>
public record DraftingLinkView(string Type, int Id, string Reference, string Title, string Status);

/// <summary>
/// RED-03, RED-04, RED-05, OPT-13 : le conteneur lit la demande annoncée par le fil (<c>drafting.requested</c>), en rend
/// compte, et lit ses sources — la fiche, ses liens, ses commentaires et sa chronologie — avec les droits du demandeur,
/// dans les vues de l'API publique. Une demande finie ne se lit plus, ni ses sources (409).
/// </summary>
[ApiController]
[Route("internal/assisted-drafting/requests")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
[InternalFeature(FeatureCatalog.AssistedDrafting)]
public partial class InternalAssistedDraftingController(AppDbContext db, OrganisationClock clock) : ControllerBase
{
    private static readonly string[] SourceTypes = ["incident", "problem"];
    /// <summary>Noms soumis à l'annuaire par demande, au plus (RED-08).</summary>
    public const int MaxAccountNames = 50;

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9-]{0,40}\.[A-Za-z][A-Za-z0-9-]{0,40}$")] private static partial Regex AccountName();

    /// <summary>La demande ouverte, après expiration des demandes muettes ; sinon la réponse à rendre.</summary>
    private async Task<(AssistedDraftingRequest? Request, IActionResult? Refusal)> ActiveAsync(int id, bool tracked = false)
    {
        await AssistedDrafting.ExpireStaleAsync(db, await AssistedDraftingSettings.ReadAsync(db));
        var query = tracked ? db.AssistedDraftingRequests : db.AssistedDraftingRequests.AsNoTracking();
        var r = await query.FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return (null, NotFound());
        return AssistedDraftingRequest.ActiveStatuses.Contains(r.Status)
            ? (r, null) : (r, Conflict(new { message = $"Request {r.Status.ToLowerInvariant()}: nothing more to do." }));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var (r, refusal) = await ActiveAsync(id);
        if (refusal is not null) return refusal;
        var settings = await AssistedDraftingSettings.ReadAsync(db);
        // RED-08 : le périmètre de la fiche, nommé dans les avertissements d'un brouillon d'article.
        var perimeterName = await db.Perimeters.AsNoTracking().Where(p => p.Id == r!.PerimeterId).Select(p => p.Name).FirstOrDefaultAsync();
        return Ok(new
        {
            r!.Id, r.Task, r.TargetType, r.TargetId, r.PerimeterId, PerimeterName = perimeterName, r.Status, r.RequestedAt,
            // RED-05, ORG-12 : les dates des sources s'écrivent dans le fuseau de l'organisation, nommé.
            TimeZone = clock.ZoneId,
            Limits = new { settings.Comments, settings.CommentChars, settings.CommentsChars },
        });
    }

    /// <summary>
    /// RED-04 : Demandée → En cours ou En échec ; En cours → En cours (la garde vivante), En échec, ou Terminée si son
    /// brouillon est déposé. Le dépôt du brouillon la termine déjà ; une demande finie ne change plus (409).
    /// </summary>
    [HttpPost("{id:int}")]
    public async Task<IActionResult> Report(int id, DraftingReport report)
    {
        var (r, refusal) = await ActiveAsync(id, tracked: true);
        if (r is null) return refusal!;
        var next = report.Status ?? r.Status;
        if (!AssistedDraftingRequest.Statuses.Contains(next))
            return BadRequest(new { message = $"Unknown status: “{next}”. Values: {string.Join(", ", AssistedDraftingRequest.Statuses)}." });
        if ((report.Reason?.Length ?? 0) > 500 || report.DiscardedSchema < 0 || report.DiscardedFacts < 0)
            return BadRequest(new { message = "Reason of 500 characters at most; positive counts." });
        // Le brouillon déposé a terminé la demande : le compte rendu qui suit n'apporte plus que ses comptes.
        var finishedByDraft = r.Status == AssistedDraftingRequest.Done && next == AssistedDraftingRequest.Done;
        if (refusal is not null && !finishedByDraft) return refusal;
        var allowed = r.Status switch
        {
            AssistedDraftingRequest.Requested => next is AssistedDraftingRequest.Running or AssistedDraftingRequest.Failed,
            AssistedDraftingRequest.Running => next is AssistedDraftingRequest.Running or AssistedDraftingRequest.Failed
                || (next == AssistedDraftingRequest.Done && r.ProposalId is not null),
            _ => finishedByDraft,
        };
        if (!allowed) return Conflict(new { message = $"Request {r.Status.ToLowerInvariant()}: move to “{next}” refused." });
        if (next == AssistedDraftingRequest.Failed && string.IsNullOrWhiteSpace(report.Reason))
            return BadRequest(new { message = "A failed request carries its reason (RED-04)." });

        var now = DateTime.UtcNow;
        if (r.Status == AssistedDraftingRequest.Requested) r.StartedAt ??= now;
        if (next is AssistedDraftingRequest.Failed or AssistedDraftingRequest.Done) r.FinishedAt ??= now;
        (r.Status, r.UpdatedAt) = (next, now);
        if (report.Reason is not null) r.Reason = report.Reason.Trim();
        if (report.DiscardedSchema is { } schema) r.DiscardedSchema = schema;
        if (report.DiscardedFacts is { } facts) r.DiscardedFacts = facts;
        await db.SaveChangesAsync();
        return Ok(new { r.Id, r.Status });
    }

    /// <summary>Une fiche source, si le demandeur la voit ; sinon 404, comme pour lui.</summary>
    private async Task<(AssistedDraftingRequest? Request, LinkTarget? Target, IActionResult? Refusal)> SourceAsync(int id, string type, int recordId)
    {
        var (r, refusal) = await ActiveAsync(id);
        if (refusal is not null) return (null, null, refusal);
        if (!SourceTypes.Contains(type)) return (null, null, NotFound());
        var target = await ItemLinks.ByType(type)!.Query(db).FirstOrDefaultAsync(t => t.Id == recordId);
        return target is null || !r!.RequesterScope().Sees(target) ? (null, null, NotFound()) : (r, target, null);
    }

    /// <summary>
    /// RED-05 : un incident (vue publique, ses incidents enfants visibles) ou un problème (vue publique), et leurs liens
    /// visibles du demandeur (PER-08).
    /// </summary>
    [HttpGet("{id:int}/records/{type}/{recordId:int}")]
    public async Task<IActionResult> Record(int id, string type, int recordId)
    {
        var (r, _, refusal) = await SourceAsync(id, type, recordId);
        if (refusal is not null) return refusal;
        var scope = r!.RequesterScope();
        var links = new List<DraftingLinkView>();
        var ends = await db.ItemLinks.AsNoTracking()
            .Where(l => (l.FromType == type && l.FromId == recordId) || (l.ToType == type && l.ToId == recordId))
            .Select(l => l.FromType == type && l.FromId == recordId ? new { Type = l.ToType, Id = l.ToId } : new { Type = l.FromType, Id = l.FromId })
            .ToListAsync();
        foreach (var group in ends.GroupBy(e => e.Type))
        {
            if (ItemLinks.ByType(group.Key) is not { } kind) continue;
            var ids = group.Select(e => e.Id).Distinct().ToList();
            links.AddRange((await kind.Query(db).Where(t => ids.Contains(t.Id)).ToListAsync()).Where(scope.Sees)
                .Select(t => new DraftingLinkView(group.Key, t.Id, t.Reference, t.Title, t.Status)));
        }
        if (type == "incident")
        {
            var incident = await db.Incidents.AsNoTracking().FirstAsync(i => i.Id == recordId);
            var children = (await db.Incidents.AsNoTracking().Where(i => i.ParentId == recordId).Select(i => new { i.Id, i.PerimeterId }).ToListAsync())
                .Where(c => scope.Sees(c.PerimeterId)).Select(c => c.Id).Order().ToList();
            return Ok(new { Incident = IncidentView.From(incident), ChildIds = children, Links = links });
        }
        var problem = await db.Problems.AsNoTracking().Include(x => x.Analyses).Include(x => x.Actions).ThenInclude(a => a.Raci)
            .FirstAsync(p => p.Id == recordId);
        return Ok(new { Problem = ProblemView.From(problem), Links = links });
    }

    /// <summary>RED-05, SOC-24 : les commentaires que le demandeur lit — publics, et notes de travail s'il y a droit.</summary>
    [HttpGet("{id:int}/records/{type}/{recordId:int}/comments")]
    public async Task<IActionResult> Comments(int id, string type, int recordId)
    {
        var (r, _, refusal) = await SourceAsync(id, type, recordId);
        if (refusal is not null) return refusal;
        var record = await ItemLinks.Records(db, type)!.AsNoTracking().FirstAsync(x => x.Id == recordId);
        var notes = CommentsController.NotesAllowed(r!.RequesterScope(), r.RequestedBy, r.RequesterGroups(), record);
        var comments = await db.Comments.AsNoTracking()
            .Where(c => c.TargetType == type && c.TargetId == recordId && (notes || c.Visibility == Comment.Public))
            .OrderBy(c => c.CreatedAt).Select(c => CommentView.From(c)).ToListAsync();
        return Ok(new { Comments = comments });
    }

    /// <summary>RED-05 : la chronologie, tirée du journal d'audit de la fiche, dans la vue de l'historique.</summary>
    [HttpGet("{id:int}/records/{type}/{recordId:int}/history")]
    public async Task<IActionResult> History(int id, string type, int recordId)
    {
        var (_, _, refusal) = await SourceAsync(id, type, recordId);
        if (refusal is not null) return refusal;
        return Ok(await db.AuditEntries.AsNoTracking().Where(a => a.EntityType == type && a.EntityId == recordId)
            .OrderBy(a => a.At).ThenBy(a => a.Id).Select(a => AuditEntryView.From(a)).ToListAsync());
    }

    /// <summary>
    /// RED-08, OPT-24 : parmi les noms de forme <c>prenom.nom</c> relevés dans les sources, ceux qui sont des comptes de
    /// l'annuaire ; le conteneur les déclare comme comptes, jamais rétablis dans un article, au lieu de les prendre pour des
    /// noms d'hôte. 50 noms au plus ; un nom d'une autre forme est ignoré ; annuaire injoignable : 503.
    /// </summary>
    [HttpPost("{id:int}/accounts")]
    public async Task<IActionResult> Accounts(int id, DraftingAccountsInput input, [FromServices] IAccountDirectory directory,
        [FromServices] ILogger<InternalAssistedDraftingController> logger)
    {
        var (_, refusal) = await ActiveAsync(id);
        if (refusal is not null) return refusal;
        var names = (input.Names ?? []).Select(n => n?.Trim() ?? "").Where(n => AccountName().IsMatch(n))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (names.Count > MaxAccountNames) return BadRequest(new { message = $"{MaxAccountNames} names at most per request." });
        if (names.Count == 0) return Ok(new { Accounts = Array.Empty<string>() });
        try
        {
            return Ok(new { Accounts = await directory.ExistingAsync(names) });
        }
        catch (DirectoryUnavailableException ex)
        {
            logger.LogWarning("Draft request {Id}: accounts not checked, {Error}", id, ex.Message);
            return StatusCode(503, new { message = "Directory unreachable: the accounts in the sources cannot be checked." });
        }
    }
}

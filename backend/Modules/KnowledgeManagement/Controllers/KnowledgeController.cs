using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Records;
using SAloha.Api.Core.Notifications;

namespace SAloha.Api.Modules.KnowledgeManagement;

[Route("api/knowledge")]
public class KnowledgeController(AppDbContext db) : RecordController<KnowledgeArticle, KnowledgeArticleDto, KnowledgeArticleView>(db)
{
    protected override KnowledgeArticleView View(KnowledgeArticle e) => KnowledgeArticleView.From(e);
    protected override string Code => "KB";
    protected override string LinkType => "article";
    protected override string[] Statuses => KnowledgeArticle.Statuses;
    protected override IReadOnlyDictionary<string, string[]> Transitions => KnowledgeArticle.Transitions;
    // ADR-0014 D2: a published article is readable across the whole organisation.
    protected override System.Linq.Expressions.Expression<Func<KnowledgeArticle, bool>> SharedWithAll => a => a.Status == "Published";

    protected override string? Apply(KnowledgeArticle e, KnowledgeArticleDto dto, bool creating)
    {
        var error = Allowed.Check("Article type", dto.ArticleType, KnowledgeArticle.Types);
        if (error is not null) return error;
        e.ArticleType = dto.ArticleType!;
        e.Content = dto.Content ?? "";
        e.Keywords = dto.Keywords ?? "";
        e.ReviewDate = Dates.Utc(dto.ReviewDate);
        return null;
    }

    // Publishing commits the organisation; so do archiving an article or reactivating it (KB-18).
    protected override bool RequiresManager(string from, string to) =>
        to is "Published" or "Archived" || from == "Archived";

    protected override string? CheckStatus(KnowledgeArticle e, string status) =>
        status == "Published" && string.IsNullOrWhiteSpace(e.Content) ? "A published article must have content." : null;

    private static readonly string[] ContentFields = ["title", "description", "content", "articleType"];

    /// <summary>KB-15, KB-16: authors of an article — its creator and anyone who changed its content (audit log).</summary>
    private async Task<List<string>> WritersAsync(KnowledgeArticle e)
    {
        var writers = new List<string> { (e.Id == 0 ? Me : e.CreatedBy).ToLowerInvariant() };
        if (e.Id != 0)
            writers.AddRange(await Db.AuditEntries.AsNoTracking()
                .Where(a => a.EntityType == LinkType && a.EntityId == e.Id && a.Action == Core.Audit.AuditEntry.Modification && ContentFields.Contains(a.Field!))
                .Select(a => a.Author.ToLower()).ToListAsync());
        return writers.Where(w => w != "").Distinct().ToList();
    }

    private List<string>? _authors;

    /// <summary>KB-16: four eyes — a manager does not publish an article of which they are the only author, except an Admin.</summary>
    protected override async Task<string?> CheckStatusAsync(KnowledgeArticle e, string status)
    {
        var error = CheckStatus(e, status);
        if (error is not null || status != "Published" || e.Status == "Published") return error;
        _authors = await WritersAsync(e);
        if (!User.IsInRole("Admin") && _authors.All(w => w == Me.ToLowerInvariant()))
            return "Four eyes: you are the only author of this article; another manager publishes it (or an Admin).";
        return null;
    }

    private bool _published;

    /// <summary>
    /// KB-15: the published version is kept (an article is born a draft: only an update publishes
    /// it); KB-13: the votes were about the previous version, they are reset.
    /// </summary>
    protected override async Task BeforeSaveAsync(KnowledgeArticle e, bool creating)
    {
        if (creating) return;
        // A manager who edits a published article republishes it: new version.
        var entry = Db.Entry(e);
        if (!_published && e.Status == "Published" && entry.Property(x => x.Status).OriginalValue == "Published"
            && (entry.Property(x => x.Title).IsModified || entry.Property(x => x.Description).IsModified
                || entry.Property(x => x.Content).IsModified || entry.Property(x => x.ArticleType).IsModified))
        {
            e.Version++; e.PublishedAt = DateTime.UtcNow; e.PublishedBy = MyDisplay; _published = true;
        }
        if (!_published) return;
        Db.KnowledgeArticleVersions.Add(new KnowledgeArticleVersion
        {
            ArticleId = e.Id, Version = e.Version, Title = e.Title, Description = e.Description, ArticleType = e.ArticleType,
            Content = e.Content, Authors = string.Join(", ", _authors ?? await WritersAsync(e)), PublishedBy = e.PublishedBy ?? MyDisplay,
            PublishedAt = e.PublishedAt ?? DateTime.UtcNow,
        });
        Db.KnowledgeFeedbacks.RemoveRange(await Db.KnowledgeFeedbacks.Where(f => f.ArticleId == e.Id).ToListAsync());
        (e.HelpfulCount, e.NotHelpfulCount) = (0, 0);
    }

    // A published article edited by a non-manager goes back to draft:
    // the new version waits for a new publication.
    protected override string? StatusAfterEdit(KnowledgeArticle e, KnowledgeArticleDto dto) =>
        e.Status == "Published" && (dto.Title.Trim() != e.Title || (dto.Description ?? "") != e.Description
                                 || (dto.Content ?? "") != e.Content || dto.ArticleType != e.ArticleType)
            ? "Draft" : null;

    /// <summary>
    /// KB-03, KB-16 (tacit decision of 2026-11-09, #215): a manager's edit counts as publication,
    /// unless they would be the only author of the new version (Admin excepted): the article goes
    /// back to draft, and another manager republishes it.
    /// </summary>
    protected override async Task<string?> StatusAfterManagerEditAsync(KnowledgeArticle e, KnowledgeArticleDto dto)
    {
        if (StatusAfterEdit(e, dto) is null || User.IsInRole("Admin")) return null;
        return (await WritersAsync(e)).All(w => w == Me.ToLowerInvariant()) ? "Draft" : null;
    }

    // KB-20: publication → author (the submission is notified by Submit).
    protected override void OnNotify(KnowledgeArticle e, string? from, Notifier n)
    {
        if (from is not null && e.Status == "Published") n.ToCreator(e, LinkType, "Article published");
    }

    protected override void OnStatusChanged(KnowledgeArticle e, string from)
    {
        if (e.Status == "Published")
        {
            e.PublishedAt = DateTime.UtcNow; e.PublishedBy = MyDisplay;
            e.Version++; _published = true;   // KB-15
            // KB-11: without a review date, the article is reviewed one year after its publication.
            e.ReviewDate ??= Clock.Today.AddMonths(12);
        }
        else if (e.Status == "Draft") { e.PublishedAt = null; e.PublishedBy = null; }
        // A decision is taken: the submission (KB-21) and the archive request (KB-17) are settled.
        if (e.Status != "Draft") { e.SubmittedAt = null; e.SubmittedBy = null; }
        if (e.Status != "Published") { e.ArchiveRequestedAt = null; e.ArchiveRequestedBy = null; e.ArchiveRequestReason = null; }
    }

    /// <summary>
    /// RED-09, RED-10: accepting an article draft from assisted drafting, as the requester reviewed it — only they
    /// see it. The article is born with the Draft status, in the incident's perimeter, through the rules of any creation
    /// (its creator is the one who accepts: KB-16 applies without exception), linked to the incident; the log carries the
    /// origin "Assisted drafting" (OPT-08). Text kept as it is: accepted; changed: corrected. A draft is never stale (the
    /// record may have changed since). With assisted drafting switched off, the route does not exist (OPT-04).
    /// </summary>
    [HttpPost("~/api/assisted-drafting/proposals/{proposalId:int}/article")]
    [RequiresFeature(FeatureCatalog.AssistedDrafting)]
    public async Task<IActionResult> AcceptDraft(int proposalId, ArticleDraft input)
    {
        var p = await Db.Proposals.FirstOrDefaultAsync(x => x.Id == proposalId && x.Feature == FeatureCatalog.AssistedDrafting
            && x.TargetType == "incident" && x.Field == "article" && x.Status == Proposal.Open);
        var incident = p is null ? null : await Db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == p.TargetId);
        if (p is null || incident is null || !ProposalDecisions.SeenBy(p, Me) || !(await ScopeAsync()).Sees(incident.PerimeterId))
            return NotFound(new { message = "Proposal not found or already decided." });
        var accepted = input.Normalized();
        if (accepted.Error() is { } error) return BadRequest(new { message = error });

        var dto = new KnowledgeArticleDto(accepted.Title!, accepted.Summary, null, null, null, null, accepted.Type, accepted.Content,
            accepted.KeywordsText, null, incident.PerimeterId);
        KnowledgeArticleView article;
        using (AuditOrigin.Use(AuditEntry.AssistedDrafting))
        {
            var created = await Create(dto);
            if (created.Result is not CreatedAtActionResult { Value: KnowledgeArticleView view }) return created.Result!;
            article = view;
            // SOC-12, RAG-09: the article is linked to the incident it comes from.
            Db.ItemLinks.Add(new ItemLink { FromType = "incident", FromId = incident.Id, ToType = LinkType, ToId = article.Id, CreatedBy = Me });
            await Db.SaveChangesAsync();
        }
        var same = ArticleDraft.Parse(p.After)?.Normalized().Json() == accepted.Json();
        // RED-11: the value kept holds the created article, to measure its publication within 30 days.
        var final = System.Text.Json.JsonSerializer.SerializeToNode(accepted, System.Text.Json.JsonSerializerOptions.Web)!.AsObject();
        final["articleId"] = article.Id;
        await ProposalDecisions.DecideAsync(Db, p, same ? Proposal.Accepted : Proposal.Corrected,
            final.ToJsonString(System.Text.Json.JsonSerializerOptions.Web), MyDisplay);
        return CreatedAtAction(nameof(Get), new { id = article.Id }, article);
    }

    /// <summary>Owner of the article (in person or through an AD group) or manager.</summary>
    private bool OwnsOrManages(KnowledgeArticle e) => IsManager || User.Designates(e.OwnerType, e.OwnerId);

    /// <summary>KB-21: a draft is declared ready; it comes up in the managers' "Decisions".</summary>
    [HttpPost("{id:int}/submit")]
    public async Task<IActionResult> Submit(int id)
    {
        var e = await Db.KnowledgeArticles.FindAsync(id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        // Acting on the article requires being in its perimeter (PER-05, PER-06).
        if (!(await ScopeAsync()).Sees(e.PerimeterId)) return Forbid();
        ActOn(e.PerimeterId);
        if (e.Status != "Draft") return BadRequest(new { message = "Only a draft is submitted for publication." });
        if (string.IsNullOrWhiteSpace(e.Content)) return BadRequest(new { message = "Write the content before submitting the article." });
        e.SubmittedAt = DateTime.UtcNow; e.SubmittedBy = MyDisplay;
        await Db.SaveChangesAsync();
        // KB-20: draft submitted → managers.
        Notify.ToManagers(e, LinkType, "Article submitted for publication");
        await Notify.SaveAsync();
        return Ok(View(e));
    }

    /// <summary>KB-17: the owner confirms the article at its review; it stays published.</summary>
    [HttpPost("{id:int}/review")]
    public async Task<IActionResult> Review(int id, ReviewDto dto)
    {
        var e = await Db.KnowledgeArticles.FindAsync(id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        // Acting on the article requires being in its perimeter (PER-05, PER-06).
        if (!(await ScopeAsync()).Sees(e.PerimeterId)) return Forbid();
        ActOn(e.PerimeterId);
        if (e.Status != "Published") return BadRequest(new { message = "Only a published article is reviewed." });
        if (!OwnsOrManages(e)) return Forbid();
        var next = Dates.Utc(dto.NextReviewDate) ?? Clock.Today.AddMonths(12);
        if (next <= Clock.Today) return BadRequest(new { message = "The next review must be in the future." });
        e.ReviewDate = next;
        e.LastReviewedAt = DateTime.UtcNow; e.LastReviewedBy = MyDisplay;
        e.ArchiveRequestedAt = null; e.ArchiveRequestedBy = null; e.ArchiveRequestReason = null;
        await Db.SaveChangesAsync();
        return Ok(View(e));
    }

    /// <summary>KB-17: at the review, the owner asks for archiving; a manager decides.</summary>
    [HttpPost("{id:int}/archive-request")]
    public async Task<IActionResult> RequestArchive(int id, ArchiveRequestDto dto)
    {
        var e = await Db.KnowledgeArticles.FindAsync(id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        // Acting on the article requires being in its perimeter (PER-05, PER-06).
        if (!(await ScopeAsync()).Sees(e.PerimeterId)) return Forbid();
        ActOn(e.PerimeterId);
        if (e.Status != "Published") return BadRequest(new { message = "Only a published article is proposed for archiving." });
        if (!OwnsOrManages(e)) return Forbid();
        if (string.IsNullOrWhiteSpace(dto.Reason)) return BadRequest(new { message = "Give a reason for the archiving request." });
        e.ArchiveRequestedAt = DateTime.UtcNow; e.ArchiveRequestedBy = MyDisplay;
        e.ArchiveRequestReason = dto.Reason.Trim();
        var error = Lengths.Check(e);
        if (error is not null) return BadRequest(new { message = error });
        await Db.SaveChangesAsync();
        return Ok(View(e));
    }

    /// <summary>KB-15: published versions, from the newest to the oldest.</summary>
    [HttpGet("{id:int}/versions")]
    public async Task<IActionResult> Versions(int id)
    {
        if (!await VisibleAsync(id)) return NotFound();
        return Ok((await Db.KnowledgeArticleVersions.AsNoTracking().Where(v => v.ArticleId == id).OrderByDescending(v => v.Version).ToListAsync())
            .Select(KnowledgeArticleVersionView.From));
    }

    /// <summary>
    /// KB-13: "helpful" or "not helpful" on a published article, one vote per reader (changeable).
    /// Three more "not helpful" than "helpful" flag the article to its owner (notified once).
    /// </summary>
    [HttpPost("{id:int}/feedback")]
    public async Task<IActionResult> Feedback(int id, FeedbackDto dto)
    {
        var e = await Db.KnowledgeArticles.FindAsync(id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        if (e.Status != "Published") return BadRequest(new { message = "Only a published article receives feedback." });
        var me = Me.ToLowerInvariant();
        var wasFlagged = e.FlaggedUnhelpful;
        var vote = await Db.KnowledgeFeedbacks.FirstOrDefaultAsync(f => f.ArticleId == id && f.Username == me);
        if (vote is null) Db.KnowledgeFeedbacks.Add(vote = new KnowledgeFeedback { ArticleId = id, Username = me });
        else if (vote.Helpful) e.HelpfulCount--; else e.NotHelpfulCount--;
        (vote.Helpful, vote.At) = (dto.Helpful, DateTime.UtcNow);
        if (dto.Helpful) e.HelpfulCount++; else e.NotHelpfulCount++;
        await Db.SaveChangesAsync();
        if (e.FlaggedUnhelpful && !wasFlagged)
        {
            Notify.ToOwner(e, LinkType, "Article rated not very useful by its readers");
            await Notify.SaveAsync();
        }
        return Ok(new { View = View(e), MyVote = dto.Helpful });
    }

    /// <summary>KB-13: my vote on the article, or null.</summary>
    [HttpGet("{id:int}/feedback")]
    public async Task<IActionResult> MyFeedback(int id)
    {
        if (!await VisibleAsync(id)) return NotFound();
        var me = Me.ToLowerInvariant();
        return Ok(new { MyVote = await Db.KnowledgeFeedbacks.AsNoTracking().Where(f => f.ArticleId == id && f.Username == me).Select(f => (bool?)f.Helpful).FirstOrDefaultAsync() });
    }

    /// <summary>KB-14: incidents and requests linked to the article (resolved or handled thanks to it).</summary>
    [HttpGet("{id:int}/usage")]
    public async Task<IActionResult> Usage(int id)
    {
        if (!await VisibleAsync(id)) return NotFound();
        var others = await Db.ItemLinks.AsNoTracking()
            .Where(l => (l.FromType == LinkType && l.FromId == id) || (l.ToType == LinkType && l.ToId == id))
            .Select(l => l.FromType == LinkType && l.FromId == id ? l.ToType : l.FromType).ToListAsync();
        return Ok(new { Incidents = others.Count(t => t == "incident"), Requests = others.Count(t => t == "request") });
    }

    // The register does not show the content, possibly long: it stays in the record.
    protected override async Task<IEnumerable<object>> ListItems(IQueryable<KnowledgeArticle> q) =>
        await q.Select(a => new
        {
            a.Id, a.Reference, a.Title, a.Status, a.ArticleType, a.Keywords, a.ReviewDate,
            a.OwnerId, a.OwnerDisplayName, a.CreatedAt, a.SubmittedAt, a.ArchiveRequestedAt
        }).ToListAsync();

    // The search also covers the keywords and the content.
    protected override IQueryable<KnowledgeArticle> Search(IQueryable<KnowledgeArticle> q, string key) =>
        q.Where(a => a.Title.ToLower().Contains(key) || a.Reference.ToLower().Contains(key)
                     || a.Keywords.ToLower().Contains(key) || a.Content.ToLower().Contains(key));

    protected override IQueryable<KnowledgeArticle> Filter(IQueryable<KnowledgeArticle> q)
    {
        var type = Request.Query["type"].ToString();
        return string.IsNullOrEmpty(type) ? q : q.Where(a => a.ArticleType == type);
    }
}

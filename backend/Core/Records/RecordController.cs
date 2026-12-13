using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Notifications;
using SAloha.Api.Core.Perimeters;
using System.Linq.Expressions;

namespace SAloha.Api.Core.Records;

/// <summary>
/// Common CRUD API of the practices: filtered list, detail, creation with a reference, update with a status check,
/// deletion (Admin). Each module only describes what is its own (fields, statuses, statuses reserved to managers,
/// effects of a change of status).
/// </summary>
[ApiController]
[Authorize(Policy = "User")]
public abstract class RecordController<T, TDto, TView>(AppDbContext db) : ControllerBase
    where T : Record, new()
    where TDto : IRecordDto
{
    /// <summary>A2 (ADR-0016): the API response for this record — never the EF entity itself.</summary>
    protected abstract TView View(T e);

    protected AppDbContext Db => db;
    /// <summary>ORG-12: the organisation's time ("today", bounds of a day).</summary>
    protected SAloha.Api.Core.Organisation.OrganisationClock Clock => HttpContext.RequestServices.GetRequiredService<SAloha.Api.Core.Organisation.OrganisationClock>();
    protected string Me => User.Identity?.Name ?? "";
    protected string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;
    /// <summary>
    /// Manager on the perimeter of the record handled (PER-06): Manager of that perimeter, or Admin. Outside an action
    /// on a record, the AD role.
    /// </summary>
    protected bool IsManager => _scope is not null && _perimeter is not null
        ? _scope.ManagerOn(_perimeter.Value)
        : User.IsInRole("Manager") || User.IsInRole("Admin");

    private PerimeterScope? _scope;
    private int? _perimeter;
    /// <summary>Scope of the user (PER-03), loaded once per request.</summary>
    protected async Task<PerimeterScope> ScopeAsync() => _scope ??= await Access.GetAsync();
    protected PerimeterAccess Access => HttpContext.RequestServices.GetRequiredService<PerimeterAccess>();
    private IFeatureGate Gate => HttpContext.RequestServices.GetRequiredService<IFeatureGate>();
    /// <summary>
    /// Shared reference data (ADR-0014 D2): records visible to everyone, whatever their perimeter (service catalogue,
    /// published articles); null: none.
    /// </summary>
    protected virtual Expression<Func<T, bool>>? SharedWithAll => null;
    /// <summary>Visible to the user: within their perimeters, or shared (PER-05).</summary>
    protected async Task<bool> VisibleAsync(T e) =>
        (await ScopeAsync()).Sees(e.PerimeterId) || (SharedWithAll?.Compile()(e) ?? false);
    /// <summary>For a module's own routes (impact, questionnaire…): is the record visible?</summary>
    protected async Task<bool> VisibleAsync(int id)
    {
        var e = await db.Set<T>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return e is not null && await VisibleAsync(e);
    }
    /// <summary>Records visible to the user (PER-05).</summary>
    protected async Task<IQueryable<T>> InScopeAsync(IQueryable<T> q)
    {
        var scope = await ScopeAsync();
        if (scope.Global) return q;
        var ids = scope.Ids.ToList();
        // A single instance: each read of SharedWithAll builds a new expression.
        var shared = SharedWithAll;
        if (shared is null) return q.Where(x => ids.Contains(x.PerimeterId));
        var p = shared.Parameters[0];
        var inScope = Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [typeof(int)],
            Expression.Constant(ids), Expression.Property(p, nameof(Record.PerimeterId)));
        return q.Where(Expression.Lambda<Func<T, bool>>(Expression.OrElse(inScope, shared.Body), p));
    }
    /// <summary>The manager rules now apply on this perimeter (PER-06).</summary>
    protected void ActOn(int perimeterId) => _perimeter = perimeterId;

    /// <summary>Reference prefix (INC, CHG…).</summary>
    protected abstract string Code { get; }
    /// <summary>Type of the record in the links across practices.</summary>
    protected abstract string LinkType { get; }
    /// <summary>Allowed statuses; the first one is the default creation status.</summary>
    protected abstract string[] Statuses { get; }
    /// <summary>Reference data: creation and update reserved to managers.</summary>
    protected virtual bool ManagerOnly => false;
    /// <summary>Right to create: by default, every role, or the managers if <see cref="ManagerOnly"/>.</summary>
    protected virtual bool CanCreate() => !ManagerOnly || IsManager;
    /// <summary>
    /// Right to change this record, evaluated on the saved values (before the DTO is copied): a project is changed by
    /// its project manager, who is not necessarily a manager.
    /// </summary>
    protected virtual bool CanEdit(T e) => !ManagerOnly || IsManager;

    /// <summary>Copies the fields specific to the practice: error message (400) or null.</summary>
    protected abstract string? Apply(T e, TDto dto, bool creating);
    /// <summary>Checks that need the database (existence of a parent…).</summary>
    protected virtual Task<string?> ValidateAsync(T e) => Task.FromResult<string?>(null);
    /// <summary>Creation status: the first status, unless a rule specific to the practice says otherwise.</summary>
    protected virtual string InitialStatus(T e) => Statuses[0];
    /// <summary>
    /// Forbidden duplicate (e.g. two CIs with the same name in an environment): error message, returned as 409, or
    /// null. Checked at creation and at each update.
    /// </summary>
    protected virtual Task<string?> ConflictAsync(T e) => Task.FromResult<string?>(null);
    /// <summary>Inventories (CIs, services): the creation status is chosen at input.</summary>
    protected virtual bool StatusChosenAtCreation => false;
    /// <summary>
    /// Allowed transitions (SOC-05), table § 4 of each practice: for each status, the reachable statuses. Null: free
    /// transitions (SOC-04). The returns decided by the API (StatusAfterEdit) do not go through this graph.
    /// </summary>
    protected virtual IReadOnlyDictionary<string, string[]>? Transitions => null;

    private static readonly string[] ClosedNames = ["Closed", "Closed", "Rejected", "Rejected", "Cancelled", "Completed", "Abandoned", "Retired"];

    /// <summary>
    /// SOC-15: final statuses of the practice — without an outgoing transition, or closing ones (Closed, Rejected,
    /// Cancelled…). A finished record is only changed by a manager; a User reopens it through an allowed transition.
    /// </summary>
    protected virtual IReadOnlyCollection<string> FinalStatuses => Transitions is null ? []
        : Statuses.Where(s => ClosedNames.Contains(s) || Transitions.TryGetValue(s, out var next) && next.Length == 0).ToList();
    /// <summary>Statuses only a manager can set (authorise, approve, publish…).</summary>
    protected virtual bool RequiresManager(string status) => false;
    /// <summary>
    /// Variant according to the status of origin (reactivating an archived article is a manager's decision, putting it
    /// back to draft after an edit is not).
    /// </summary>
    protected virtual bool RequiresManager(string from, string to) => RequiresManager(to);
    /// <summary>
    /// Conditions of the status <paramref name="status"/> (resolution filled in, authorisation obtained…): error message
    /// (400) or null. Checked on entering the status AND at each later update: emptying the resolution of a resolved
    /// incident is refused as its resolution without a description would be. <c>e.Status</c> is still the current status.
    /// </summary>
    protected virtual string? CheckStatus(T e, string status) => null;
    /// <summary>
    /// Variant of <see cref="CheckStatus"/> for the conditions that query the database (every requirement of an
    /// assessment answered…).
    /// </summary>
    protected virtual Task<string?> CheckStatusAsync(T e, string status) => Task.FromResult(CheckStatus(e, status));
    /// <summary>
    /// Status to which a change made by a non-manager brings the record back, or null: an edited published article goes
    /// back to draft, a changed authorised change asks for authorisation again. Called before the DTO is copied:
    /// <c>e</c> still carries the saved values. A manager's change counts as validation, except what
    /// <see cref="StatusAfterManagerEditAsync"/> decides.
    /// </summary>
    protected virtual string? StatusAfterEdit(T e, TDto dto) => null;
    /// <summary>
    /// Variant for a manager: the cases where their change does not count as validation (change sent back to the CAB,
    /// requester who rewrites their own change…). Called, like <see cref="StatusAfterEdit"/>, before the DTO is copied.
    /// </summary>
    protected virtual Task<string?> StatusAfterManagerEditAsync(T e, TDto dto) => Task.FromResult<string?>(null);
    /// <summary>
    /// Status to which the change brings the record back, decided after the DTO is copied and after
    /// <see cref="ValidateAsync"/>, on the normalised values (service resolved, values taken from a model), for every
    /// role; null: nothing. Only applies if the two previous ones have decided nothing.
    /// </summary>
    protected virtual string? StatusAfterValidation(T e) => null;
    /// <summary>Effects of a change of status (timestamps); <c>from</c> empty at creation.</summary>
    protected virtual void OnStatusChanged(T e, string from) { }
    /// <summary>
    /// Just before saving (creation and update): computed values that query the database (SLA due date of an incident,
    /// INC-21).
    /// </summary>
    protected virtual Task BeforeSaveAsync(T e, bool creating) => Task.CompletedTask;
    /// <summary>
    /// PER-07: condition specific to the practice for changing perimeter (rights already checked), before any change; a
    /// message refuses the move (400).
    /// </summary>
    protected virtual Task<string?> CheckMoveAsync(T e, int to) => Task.FromResult<string?>(null);
    /// <summary>Alerts of the record (SOC-21), sent after the save.</summary>
    protected Notifier Notify => HttpContext.RequestServices.GetRequiredService<Notifier>();
    /// <summary>
    /// Events specific to the practice (§ 6 of its document): <paramref name="from"/> is the status left (null if it
    /// has not changed, empty at creation). The assignment to the owner is notified by the base.
    /// </summary>
    protected virtual void OnNotify(T e, string? from, Notifier n) { }

    /// <summary>SOC-21: assignment to the new owner, then events of the practice.</summary>
    private async Task NotifyAsync(T e, string? from, (string? Type, string? Id) ownerBefore)
    {
        var n = Notify;
        if (!string.IsNullOrWhiteSpace(e.OwnerId)
            && (!string.Equals(e.OwnerId, ownerBefore.Id, StringComparison.OrdinalIgnoreCase) || e.OwnerType != ownerBefore.Type))
            n.ToOwner(e, LinkType, e.OwnerType == "Group" ? "Assigned to your group" : "Assigned to you");
        OnNotify(e, from, n);
        await n.SaveAsync();
    }

    /// <summary>After creation (reference given, saved): dependent elements to create.</summary>
    protected virtual Task OnCreatedAsync(T e) => Task.CompletedTask;
    protected virtual IQueryable<T> Filter(IQueryable<T> q) => q;
    /// <summary>
    /// Filter the database cannot compute (SLA state of an incident): applied in memory, before pagination; null if
    /// there is none for this request.
    /// </summary>
    protected virtual Func<T, bool>? MemoryFilter() => null;
    protected virtual IQueryable<T> Search(IQueryable<T> q, string key) =>
        q.Where(x => x.Title.ToLower().Contains(key) || x.Reference.ToLower().Contains(key));
    protected virtual IQueryable<T> WithDetails(IQueryable<T> q) => q;
    /// <summary>
    /// Sort specific to the practice (priority, due date) for the key <paramref name="key"/> of the <c>sort</c>
    /// parameter; null: key unknown to the practice. A missing date goes after the others, in both directions.
    /// </summary>
    protected virtual IOrderedQueryable<T>? SortBy(IQueryable<T> q, string key, bool descending) => null;

    /// <summary>
    /// Order of the register: <c>reference</c>, <c>status</c> (in the order of the life cycle, not alphabetical) or a
    /// key of the practice, then from newest to oldest; without a known key, from newest to oldest.
    /// </summary>
    private IOrderedQueryable<T> Order(IQueryable<T> q, string? sort)
    {
        var descending = sort?.StartsWith('-') == true;
        var key = sort?.TrimStart('-');
        var by = key switch
        {
            null or "" => null,
            "reference" => descending ? q.OrderByDescending(x => x.Reference) : q.OrderBy(x => x.Reference),
            "status" => descending ? q.OrderByDescending(StatusRank()) : q.OrderBy(StatusRank()),
            _ => SortBy(q, key, descending),
        };
        return by is null ? q.OrderByDescending(x => x.CreatedAt) : by.ThenByDescending(x => x.CreatedAt);
    }

    /// <summary>Rank of a status in <see cref="Statuses"/>, computed by the database (<c>CASE</c>).</summary>
    private Expression<Func<T, int>> StatusRank()
    {
        var x = Expression.Parameter(typeof(T), "x");
        var status = Expression.Property(x, nameof(Record.Status));
        Expression rank = Expression.Constant(Statuses.Length);
        for (var i = Statuses.Length - 1; i >= 0; i--)
            rank = Expression.Condition(Expression.Equal(status, Expression.Constant(Statuses[i])), Expression.Constant(i), rank);
        return Expression.Lambda<Func<T, int>>(rank, x);
    }

    /// <summary>Rows of the register: a module lightens its bulky fields here (content, plans).</summary>
    protected virtual async Task<IEnumerable<object>> ListItems(IQueryable<T> q) => (await q.ToListAsync()).Select(e => (object)View(e)!);

    /// <summary>
    /// Register of the practice. F15, finding 12: with <c>page</c> (and <c>size</c>, 25 by default, 200 at most), one
    /// page only and the total in the <c>X-Total-Count</c> header; the body stays an array. Without <c>page</c>, the
    /// whole register, as before (MCP server, mobile application). <c>sort</c> chooses the order (<c>reference</c>,
    /// <c>status</c>, keys of the practice; prefix <c>-</c>: descending); absent or unknown, from newest to oldest.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? status, [FromQuery] string? q, [FromQuery] string? owner,
        [FromQuery] int? perimeter, [FromQuery] int? page, [FromQuery] int? size, [FromQuery] string? sort = null)
    {
        var query = Filter(await InScopeAsync(db.Set<T>().AsNoTracking()));
        if (perimeter is not null) query = query.Where(x => x.PerimeterId == perimeter);
        if (!string.IsNullOrEmpty(status)) query = query.Where(x => x.Status == status);
        // Case-insensitive, like the directory (M2, M5).
        if (!string.IsNullOrWhiteSpace(q)) query = Search(query, q.Trim().ToLower());
        if (!string.IsNullOrEmpty(owner))
        {
            if (owner == "me")
            {
                // SOC-10: "mine" includes what is assigned to one of my AD groups.
                var me = User.MeKey();
                var groups = User.GroupKeys();
                query = query.Where(x => x.OwnerId != null && (x.OwnerType == "Group"
                    ? groups.Contains(x.OwnerId.ToLower()) : x.OwnerId.ToLower() == me));
            }
            else
            {
                var key = owner.ToLower();
                query = query.Where(x => x.OwnerId != null && x.OwnerId.ToLower() == key);
            }
        }
        var ordered = Order(query, sort);
        var take = Math.Clamp(size ?? 25, 1, 200);
        var skip = (Math.Max(page ?? 1, 1) - 1) * take;
        if (MemoryFilter() is { } keep)
        {
            var rows = (await ordered.ToListAsync()).Where(keep).ToList();
            if (page is null) return Ok(rows.Select(e => (object)View(e)!));
            Response.Headers["X-Total-Count"] = rows.Count.ToString();
            return Ok(rows.Skip(skip).Take(take).Select(e => (object)View(e)!));
        }
        if (page is null) return Ok(await ListItems(ordered));
        Response.Headers["X-Total-Count"] = (await ordered.CountAsync()).ToString();
        return Ok(await ListItems(ordered.Skip(skip).Take(take)));
    }

    /// <summary>Graph of the allowed transitions, to offer only the reachable statuses.</summary>
    [HttpGet("transitions")]
    public IActionResult GetTransitions() => Ok(Transitions ?? StatusGraph.Free(Statuses));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TView>> Get(int id)
    {
        var e = await WithDetails(db.Set<T>().AsNoTracking()).FirstOrDefaultAsync(x => x.Id == id);
        // Outside their perimeters, the record does not exist for the user (PER-05).
        return e is null || !await VisibleAsync(e) ? NotFound() : Ok(View(e));
    }

    [HttpPost]
    public async Task<ActionResult<TView>> Create(TDto dto)
    {
        // PER-04: perimeter required, proposed when the user only has one; records are only created in a perimeter
        // one is assigned to.
        await ScopeAsync();
        var (perimeterId, refused, forbidden) = await Access.ChooseAsync(dto.PerimeterId);
        if (forbidden) return Forbid();
        if (refused is not null) return BadRequest(new { message = refused });
        ActOn(perimeterId!.Value);
        if (!CanCreate()) return Forbid();
        var probe = new T { PerimeterId = perimeterId.Value };
        var error = Fill(probe, dto, true) ?? await ValidateAsync(probe)
            ?? (StatusChosenAtCreation ? Allowed.Check("Status", dto.Status, Statuses, optional: true) : null);
        if (error is not null) return BadRequest(new { message = error });
        // The conditions of the creation status apply too (In service CI: owner, CFG-11).
        var chosen = StatusChosenAtCreation && !string.IsNullOrEmpty(dto.Status);
        var initial = chosen ? dto.Status! : InitialStatus(probe);
        // The status chosen at creation does not open what the transition reserves to the manager (CI created as
        // Retired straight away, CFG-12). The default initial status is not concerned: some practices reserve every
        // transition (regulatory notifications).
        if (chosen && RequiresManager("", initial) && !IsManager) return Forbid();
        error = await CheckStatusAsync(probe, initial);
        if (error is not null) return BadRequest(new { message = error });
        error = await ConflictAsync(probe);
        if (error is not null) return Conflict(new { message = error });

        var e = await References.CreateAsync(db, Code, () =>
        {
            var x = new T { PerimeterId = perimeterId.Value };
            Fill(x, dto, true);
            x.Status = initial;
            x.CreatedBy = Me; x.CreatedByDisplayName = MyDisplay;
            OnStatusChanged(x, "");
            return x;
        });
        await BeforeSaveAsync(e, true);
        await db.SaveChangesAsync();
        // TRI-09: suggestions of an optional feature applied while typing, for the origin and the measurement.
        await ProposalDecisions.RecordAppliedAsync(db, Gate, LinkType, e, Request.Headers[ProposalDecisions.SuggestionsHeader], Me, MyDisplay);
        await OnCreatedAsync(e);
        await NotifyAsync(e, "", (null, null));
        return CreatedAtAction(nameof(Get), new { id = e.Id }, View(e));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TView>> Update(int id, TDto dto)
    {
        var e = await db.Set<T>().FindAsync(id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        var scope = await ScopeAsync();
        // Shared but outside their perimeters (published article of another entity): read-only.
        if (!scope.Sees(e.PerimeterId)) return Forbid();
        ActOn(e.PerimeterId);
        if (!CanEdit(e)) return Forbid();
        // OPT-15: this change applies a proposal of an optional feature; it goes through all the rules of the
        // practice, and the audit log keeps its origin.
        Proposal? proposal = null;
        ProposalFields.Field? proposed = null;
        if (Request.Headers.TryGetValue(ProposalDecisions.Header, out var proposalHeader))
        {
            if (!int.TryParse(proposalHeader, out var proposalId)) return BadRequest(new { message = "Invalid proposal." });
            proposal = await db.Proposals.FirstOrDefaultAsync(p => p.Id == proposalId && p.TargetType == LinkType && p.TargetId == id && p.Status == Proposal.Open);
            // RED-09: a draft only exists for its requester.
            if (proposal is null || !await Gate.IsEnabledAsync(proposal.Feature) || !ProposalDecisions.SeenBy(proposal, Me))
                return NotFound(new { message = "Proposal not found or already decided." });
            proposed = ProposalFields.Of(proposal.TargetType, proposal.Field);
            // A proposal on two records (merge, CMA-05) is decided through its own route.
            if (proposed is { Pair: true })
                return BadRequest(new { message = "This proposal concerns two records: it is decided through its own route." });
            // RED-09: an article draft is accepted by creating the article.
            if (proposed is { OwnRoute: true })
                return BadRequest(new { message = "This draft is accepted through its own route: POST /api/assisted-drafting/proposals/{id}/article." });
            // RED-09: a draft is never stale; the review only says that the record has changed.
            if (proposed is not { Draft: true } && e.UpdatedAt > proposal.CreatedAt)
                return Conflict(new { message = $"Outdated proposal: {e.Reference} has been changed since; it will be recomputed." });
        }
        // Value of the proposed field before the input: a review draft completes the existing description (RED-09).
        var current = proposed?.Read(e);
        // SOC-15: a finished record is changed by a manager; a User reopens it.
        if (!IsManager && FinalStatuses.Contains(e.Status) && (dto.Status is null || dto.Status == e.Status))
            return StatusCode(403, new { message = $"{e.Reference} is {e.Status.ToLowerInvariant()}: only a manager changes it; reopen it to take it up again, if the practice allows." });
        // PER-07: changing perimeter requires being a manager of both (or Admin).
        var moveTo = dto.PerimeterId is { } wanted && wanted != e.PerimeterId ? wanted : (int?)null;
        if (moveTo is not null)
        {
            var (moveError, moveForbidden) = await Access.CheckMoveAsync(e.PerimeterId, moveTo.Value);
            if (moveForbidden) return Forbid();
            if (moveError is not null) return BadRequest(new { message = moveError });
            moveError = await CheckMoveAsync(e, moveTo.Value);
            if (moveError is not null) return BadRequest(new { message = moveError });
        }
        var demoted = IsManager ? await StatusAfterManagerEditAsync(e, dto) : StatusAfterEdit(e, dto);
        var ownerBefore = (e.OwnerType, e.OwnerId);
        string? left = null;
        var error = Fill(e, dto, false) ?? await ValidateAsync(e);
        if (error is not null) return BadRequest(new { message = error });
        demoted ??= StatusAfterValidation(e);
        error = await ConflictAsync(e);
        if (error is not null) return Conflict(new { message = error });

        var target = demoted ?? dto.Status ?? e.Status;
        var changing = target != e.Status;
        if (changing && demoted is null)
        {
            error = Allowed.Check("Status", target, Statuses);
            if (error is not null) return BadRequest(new { message = error });
            var (refused, forbidden) = ForcedTransition.Apply(HttpContext,
                Transitions is null ? null : StatusGraph.Check(Transitions, e.Status, target));
            if (forbidden) return Forbid();
            if (refused is not null) return BadRequest(new { message = refused });
            if (RequiresManager(e.Status, target) && !IsManager) return Forbid();
        }
        error = await CheckStatusAsync(e, target);
        if (error is not null) return BadRequest(new { message = error });
        if (changing)
        {
            var from = e.Status;
            e.Status = target;
            OnStatusChanged(e, from);
            left = from;
        }
        if (moveTo is not null) e.PerimeterId = moveTo.Value;
        e.UpdatedAt = DateTime.UtcNow;
        await BeforeSaveAsync(e, false);
        using (proposal is null ? null : AuditOrigin.Use(ProposalFields.OriginOf(proposal.Feature)))
            await db.SaveChangesAsync();
        if (proposal is not null)
        {
            // Value kept: the proposed one (accepted), or another one entered by the user (corrected).
            var final = proposed?.Read(e);
            var expected = proposed?.Expected?.Invoke(current, proposal.After) ?? proposal.After;
            await ProposalDecisions.DecideAsync(db, proposal, final == expected ? Proposal.Accepted : Proposal.Corrected, final, MyDisplay);
        }
        // SOC-23: reading filters on the perimeter copied into the alert; it follows the move.
        if (moveTo is not null)
            await db.Notifications.Where(n => n.TargetType == LinkType && n.TargetId == id)
                .ExecuteUpdateAsync(u => u.SetProperty(n => n.PerimeterId, moveTo.Value));
        await NotifyAsync(e, left, ownerBefore);
        return Ok(View(e));
    }

    /// <summary>
    /// OPT-15: open proposals of the enabled features on this visible record; a reason only cites what the user sees.
    /// A stale proposal (record changed since) is flagged: it can no longer be accepted.
    /// </summary>
    [HttpGet("{id:int}/proposals")]
    public async Task<IActionResult> ListProposals(int id)
    {
        var e = await db.Set<T>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        var enabled = (await Gate.EnabledAsync()).ToList();
        // RED-09: a draft of assisted drafting is only shown to its requester.
        var me = Me.ToLowerInvariant();
        var proposals = await db.Proposals.AsNoTracking()
            .Where(p => p.TargetType == LinkType && p.TargetId == id && p.Status == Proposal.Open && enabled.Contains(p.Feature)
                && (p.RequestedBy == null || p.RequestedBy == me))
            .OrderBy(p => p.Id).ToListAsync();
        // RED-09: a draft is never stale; it says whether the record has changed since its request.
        var requestIds = proposals.Select(p => p.RequestId).OfType<int>().ToList();
        var askedAt = await db.AssistedDraftingRequests.AsNoTracking().Where(r => requestIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, r => r.RequestedAt);
        var scope = await ScopeAsync();
        var cited = new Dictionary<(string, int), CitedView?>();
        foreach (var group in proposals.SelectMany(ProposalDecisions.Cited).Distinct().GroupBy(c => c.Type))
        {
            var kind = ItemLinks.ByType(group.Key);
            var ids = group.Select(c => c.Id).ToList();
            var found = kind is null ? [] : await kind.Query(db).Where(t => ids.Contains(t.Id)).ToListAsync();
            foreach (var c in group)
                cited[(c.Type, c.Id)] = found.FirstOrDefault(t => t.Id == c.Id) is { } t && scope.Sees(t)
                    ? new CitedView(c.Type, c.Id, t.Reference, t.Title) : null;
        }
        return Ok(proposals.Select(p => new ProposalView(p.Id, p.Feature, p.Field, p.Before, p.After, p.Reasons,
            ProposalDecisions.Cited(p).Select(c => cited.GetValueOrDefault((c.Type, c.Id))).OfType<CitedView>().ToList(),
            p.Confidence, p.CreatedAt, Stale: p.RequestedBy is null && e.UpdatedAt > p.CreatedAt,
            Changed: p.RequestedBy is not null && e.UpdatedAt > (p.RequestId is { } r ? askedAt.GetValueOrDefault(r, p.CreatedAt) : p.CreatedAt))));
    }

    /// <summary>OPT-15: rejecting a proposal, with the right to change the record.</summary>
    [HttpPost("{id:int}/proposals/{proposalId:int}/reject")]
    public async Task<IActionResult> RejectProposal(int id, int proposalId)
    {
        var e = await db.Set<T>().FindAsync(id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        var scope = await ScopeAsync();
        if (!scope.Sees(e.PerimeterId)) return Forbid();
        ActOn(e.PerimeterId);
        if (!CanEdit(e)) return Forbid();
        var proposal = await db.Proposals.FirstOrDefaultAsync(p => p.Id == proposalId && p.TargetType == LinkType && p.TargetId == id && p.Status == Proposal.Open);
        // RED-09: only the requester sets their draft aside.
        if (proposal is null || !await Gate.IsEnabledAsync(proposal.Feature) || !ProposalDecisions.SeenBy(proposal, Me))
            return NotFound(new { message = "Proposal not found or already decided." });
        await ProposalDecisions.DecideAsync(db, proposal, Proposal.Rejected, null, MyDisplay);
        return NoContent();
    }

    /// <summary>
    /// SOC-14: what the deletion would take with it — links, comments, alerts and dependants deleted in cascade
    /// (analyses, relationships, agreements…) — for the confirmation.
    /// </summary>
    [HttpGet("{id:int}/deletion")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> DeletionPreview(int id)
    {
        var e = await db.Set<T>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (e is null) return NotFound();
        var links = await db.ItemLinks.CountAsync(l => (l.FromType == LinkType && l.FromId == id) || (l.ToType == LinkType && l.ToId == id));
        var comments = await db.Comments.CountAsync(c => c.TargetType == LinkType && c.TargetId == id);
        var attachments = await db.Attachments.CountAsync(a => a.TargetType == LinkType && a.TargetId == id);
        var notifications = await db.Notifications.CountAsync(n => n.TargetType == LinkType && n.TargetId == id);
        var impacts = (await Deletion.CascadeAsync<T>(db, id))
            .Prepend(new Deletion.Impact("notifications", notifications))
            .Prepend(new Deletion.Impact("attachments", attachments))
            .Prepend(new Deletion.Impact("comments", comments))
            .Prepend(new Deletion.Impact("links to other records", links))
            .Where(i => i.Count > 0).ToList();
        return Ok(new { e.Id, e.Reference, e.Title, Impacts = impacts });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await db.Set<T>().FindAsync(id);
        if (e is null) return NotFound();
        db.Set<T>().Remove(e);
        ItemLinks.RemoveFor(db, LinkType, id);
        // OPT-17: its proposals too, and its draft requests (RED-14).
        db.Proposals.RemoveRange(db.Proposals.Where(p => p.TargetType == LinkType && p.TargetId == id));
        db.AssistedDraftingRequests.RemoveRange(db.AssistedDraftingRequests.Where(r => r.TargetType == LinkType && r.TargetId == id));
        // SOC-24: its comments go with it.
        db.Comments.RemoveRange(db.Comments.Where(c => c.TargetType == LinkType && c.TargetId == id));
        // SOC-25: its attachments too, database then storage.
        var attachments = await db.Attachments.Where(a => a.TargetType == LinkType && a.TargetId == id).ToListAsync();
        db.Attachments.RemoveRange(attachments);
        // SOC-21: its alerts too (they would lead to a record that has gone).
        var notifications = db.Notifications.Where(n => n.TargetType == LinkType && n.TargetId == id);
        db.NotificationReads.RemoveRange(db.NotificationReads.Where(r => notifications.Any(n => n.Id == r.NotificationId)));
        db.Notifications.RemoveRange(notifications);
        await db.SaveChangesAsync();
        if (attachments.Count > 0)
            await Attachments.AttachmentsController.RemoveObjectsAsync(HttpContext.RequestServices.GetRequiredService<Platform.ObjectStorage>(),
                attachments.Select(a => a.StorageKey), HttpContext.RequestServices.GetRequiredService<ILogger<T>>());
        return NoContent();
    }

    /// <summary>
    /// Reassignment of a record under way (decision of 2026-11-09): only its owner before the submission (or a member of
    /// the owner group) or a manager changes its owner. Without this, a third party named themselves in a first
    /// submission, then made in the second the transition reserved to the owner. Without an owner, the first naming falls
    /// to the manager (decision of 2026-11-17): otherwise the same detour stayed open. To be called after <c>Fill</c>,
    /// from the practice's status check.
    /// </summary>
    protected bool ReassignedByThirdParty(T e)
    {
        if (e.Id == 0 || IsManager) return false;
        var entry = db.Entry(e);
        var (type, id) = (entry.Property(x => x.OwnerType).OriginalValue, entry.Property(x => x.OwnerId).OriginalValue);
        if (string.IsNullOrWhiteSpace(id)) return !string.IsNullOrWhiteSpace(e.OwnerId);
        if (User.Designates(type, id)) return false;
        return !string.Equals(id, e.OwnerId, StringComparison.OrdinalIgnoreCase) || (type ?? "User") != (e.OwnerType ?? "User");
    }

    protected string? Fill(T e, TDto dto, bool creating)
    {
        if (string.IsNullOrWhiteSpace(dto.Title)) return "The title is required.";
        var error = Allowed.Check("Owner type", dto.OwnerType, ["User", "Group"], optional: true);
        if (error is not null) return error;
        e.Title = dto.Title.Trim();
        e.Description = dto.Description ?? "";
        var hasOwner = !string.IsNullOrWhiteSpace(dto.OwnerId);
        e.OwnerType = hasOwner ? dto.OwnerType ?? "User" : null;
        e.OwnerId = hasOwner ? dto.OwnerId : null;
        e.OwnerDisplayName = hasOwner ? dto.OwnerDisplayName ?? dto.OwnerId : null;
        return Apply(e, dto, creating) ?? Lengths.Check(e);
    }
}

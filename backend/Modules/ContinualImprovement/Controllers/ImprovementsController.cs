using Microsoft.AspNetCore.Mvc;
using SAloha.Api.Core.Auth;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Records;
using SAloha.Api.Core.Notifications;

namespace SAloha.Api.Modules.ContinualImprovement;

[Route("api/improvements")]
public class ImprovementsController(AppDbContext db) : RecordController<Improvement, ImprovementDto, ImprovementView>(db)
{
    protected override ImprovementView View(Improvement e) => ImprovementView.From(e);
    protected override string Code => "AMI";
    protected override string LinkType => "improvement";
    protected override string[] Statuses => Improvement.Statuses;
    /// <summary>Register sorted by due date (<c>sort=dueDate</c>); an improvement without a due date comes after the others.</summary>
    protected override IOrderedQueryable<Improvement>? SortBy(IQueryable<Improvement> q, string key, bool descending)
    {
        if (key != "dueDate") return null;
        var dated = q.OrderBy(r => r.DueDate == null);
        return descending ? dated.ThenByDescending(r => r.DueDate) : dated.ThenBy(r => r.DueDate);
    }
    protected override IReadOnlyDictionary<string, string[]> Transitions => Improvement.Transitions;

    protected override string? Apply(Improvement e, ImprovementDto dto, bool creating)
    {
        var error = Allowed.Check("Priority", dto.Priority, Improvement.Priorities)
                    ?? Allowed.Check("Source", dto.Source, Improvement.Sources, optional: true);
        if (error is not null) return error;
        if (dto.Step is < 1 or > 7) return "The step of the improvement model goes from 1 to 7.";
        if (dto.Value is < 1 or > 3 || dto.Effort is < 1 or > 3) return "Value and effort are scored from 1 to 3.";
        e.Step = dto.Step; e.Priority = dto.Priority!;
        // CSI-10: the source is chosen when proposing ("Suggestion" by default).
        if (creating || dto.Source is not null) e.Source = dto.Source ?? "Suggestion";
        // CSI-12: value and effort scored, the priority follows from them.
        e.Value = dto.Value; e.Effort = dto.Effort;
        if (e.Value is { } v && e.Effort is { } eff) e.Priority = Improvement.PriorityOf(v, eff);
        _origin = creating && !string.IsNullOrWhiteSpace(dto.OriginReference) ? dto.OriginReference.Trim().ToUpper() : null;
        e.Benefit = dto.Benefit ?? ""; e.Baseline = dto.Baseline ?? ""; e.Target = dto.Target ?? "";
        e.Outcome = dto.Outcome;
        e.DueDate = Dates.Utc(dto.DueDate);
        // CSI-15: the check date is set freely; once the check is concluded, it no longer changes.
        if (e.FollowUpDoneAt is null) e.FollowUpDate = Dates.Utc(dto.FollowUpDate);
        e.AbandonReason = string.IsNullOrWhiteSpace(dto.AbandonReason) ? null : dto.AbandonReason.Trim();
        return null;
    }

    private string? _origin;
    private (string Type, int Id)? _originTarget;

    /// <summary>CSI-10: the source record exists and the user sees it.</summary>
    protected override async Task<string?> ValidateAsync(Improvement e)
    {
        if (_origin is null) return null;
        var kind = ItemLinks.ByReference(_origin);
        var t = kind is null ? null : await kind.Query(Db).FirstOrDefaultAsync(x => x.Reference == _origin);
        if (kind is null || t is null || !(await ScopeAsync()).Sees(t))
            return $"No record with reference “{_origin}”.";
        _originTarget = (kind.Type, t.Id);
        return null;
    }

    /// <summary>CSI-10: the improvement is linked to its source record.</summary>
    protected override async Task OnCreatedAsync(Improvement e)
    {
        if (_originTarget is not { } o) return;
        Db.ItemLinks.Add(new ItemLink { FromType = LinkType, FromId = e.Id, ToType = o.Type, ToId = o.Id, CreatedBy = Me });
        await Db.SaveChangesAsync();
    }

    // Committing resources or giving them up is a manager's decision.
    protected override bool RequiresManager(string status) => status is "Validated" or "Abandoned";

    protected override string? CheckStatus(Improvement e, string status)
    {
        if (status is "In progress" or "Completed" && e.ValidatedAt is null)
            return "The improvement must first be validated by a manager.";
        // CSI-11, § 4: starting the improvement and declaring it completed belong to its owner
        // (member of the owner group) or to a manager. Owner before the update: naming oneself
        // and moving on in the same submission is not enough (like REQ-25, #249).
        var entering = e.Status != status;
        if (entering && status is ("In progress" or "Completed") && e.Id != 0 && !IsManager)
        {
            var owner = Db.Entry(e);
            if (!User.Designates(owner.Property(x => x.OwnerType).OriginalValue, owner.Property(x => x.OwnerId).OriginalValue))
                return "Only the improvement owner or a manager starts it and declares it completed.";
        }
        // CSI-11: a validated or in-progress improvement only changes owner through its owner or
        // a manager (without an owner, through a manager); otherwise the rule above could be
        // bypassed in two submissions.
        if (e.Status is "Validated" or "In progress" && ReassignedByThirdParty(e))
            return "Only the improvement owner or a manager changes its owner once the improvement is validated; without an owner, a manager appoints one.";
        // CSI-11, § 4: an improvement is started with an owner.
        if (entering && status == "In progress" && string.IsNullOrWhiteSpace(e.OwnerId))
            return "Appoint the improvement owner before starting it.";
        // CSI-12 (#336): the manager's score holds — on a validated or in-progress improvement,
        // value, effort and priority only change through a manager.
        if (e.Status is "Validated" or "In progress" && !IsManager && Reprioritized(e))
            return "Prioritisation is a manager's decision: only a manager changes the value, effort and priority of a validated improvement.";
        // CSI-12: validating means arbitrating — value and effort scored. Checked on entering
        // Validated only: an improvement validated before the rule stays editable.
        if (status == "Validated" && e.Status != "Validated" && (e.Value is null || e.Effort is null))
            return "Score the value and the effort (1 to 3) to validate: the priority follows from them.";
        // CSI-14: an improvement is measured — measure, starting point and target before starting it.
        if (status is "Validated" or "In progress" or "Completed"
            && (string.IsNullOrWhiteSpace(e.Benefit) || string.IsNullOrWhiteSpace(e.Baseline) || string.IsNullOrWhiteSpace(e.Target)))
            return "Fill in the expected value, the baseline measure and the target measure: an improvement is measured.";
        // CSI-16: completed at step 6 at least, once the result has been compared with the target.
        if (status == "Completed" && e.Step < 6)
            return "An improvement is declared completed at step 6 (“Did we get there?”) at the earliest.";
        // CSI-13: abandoning needs a reason.
        if (status == "Abandoned" && e.AbandonReason is null)
            return "Give a reason for abandoning it: the reason stays visible on the record.";
        if (status == "Completed" && string.IsNullOrWhiteSpace(e.Outcome))
            return "Describe the observed outcome before declaring the improvement completed.";
        return null;
    }

    /// <summary>Value, effort or priority changed by this submission, compared with the database.</summary>
    private bool Reprioritized(Improvement e)
    {
        var entry = Db.Entry(e);
        return entry.Property(x => x.Value).OriginalValue != e.Value
               || entry.Property(x => x.Effort).OriginalValue != e.Effort
               || entry.Property(x => x.Priority).OriginalValue != e.Priority;
    }

    // CSI-23: proposal → managers; validation or abandonment → proposer and owner.
    protected override void OnNotify(Improvement e, string? from, Notifier n)
    {
        if (from is null) return;
        if (e.Status == "Proposed") n.ToManagers(e, LinkType, "Improvement proposed");
        var ev = e.Status switch { "Validated" => "Improvement validated", "Abandoned" => "Improvement abandoned", _ => null };
        if (ev is null) return;
        n.ToCreator(e, LinkType, ev);
        n.ToOwner(e, LinkType, ev);
    }

    protected override void OnStatusChanged(Improvement e, string from)
    {
        if (e.Status == "Validated") { e.ValidatedAt = DateTime.UtcNow; e.ValidatedBy = MyDisplay; }
        // Abandoning removes the validation: relaunching the improvement requires a
        // new manager's decision.
        else if (e.Status is "Proposed" or "Abandoned") { e.ValidatedAt = null; e.ValidatedBy = null; }
        e.CompletedAt = e.Status == "Completed" ? DateTime.UtcNow : null;
    }

    /// <summary>
    /// CSI-15: on the check date, the owner (or a manager) confirms that the result holds, or
    /// notes that it does not: a new Proposed improvement, linked, takes up the subject with the
    /// finding.
    /// </summary>
    [HttpPost("{id:int}/follow-up")]
    public async Task<IActionResult> FollowUp(int id, FollowUpDto dto)
    {
        var e = await Db.Improvements.FindAsync(id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        await ScopeAsync();
        ActOn(e.PerimeterId);
        if (!IsManager && !User.Designates(e.OwnerType, e.OwnerId)) return Forbid();
        if (e.Status != "Completed" || e.FollowUpDate is null) return BadRequest(new { message = "Only a Completed improvement with a check date can be checked." });
        if (e.FollowUpDoneAt is not null) return BadRequest(new { message = "The sustainability check is already concluded." });
        if (e.FollowUpDate.Value.Date > Clock.Today) return BadRequest(new { message = $"Check planned on {e.FollowUpDate:dd/MM/yyyy}." });
        var note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
        if (!dto.Holds && note is null) return BadRequest(new { message = "Describe what does not hold: the finding opens the new improvement." });
        (e.FollowUpDoneAt, e.FollowUpDoneBy, e.FollowUpHolds, e.FollowUpNote) = (DateTime.UtcNow, MyDisplay, dto.Holds, note);
        e.UpdatedAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        Improvement? next = null;
        if (!dto.Holds)
        {
            var title = $"Rework: {e.Title}";
            next = await References.CreateAsync(Db, Code, () => new Improvement
            {
                Title = title.Length > 200 ? title[..200] : title,
                Description = $"The outcome of {e.Reference} does not hold at the check of {DateTime.UtcNow:dd/MM/yyyy}: {note}",
                Status = "Proposed", Step = 2, Priority = e.Priority, Source = e.Source, PerimeterId = e.PerimeterId,
                Baseline = e.Outcome ?? "", Target = e.Target,
                OwnerType = e.OwnerType, OwnerId = e.OwnerId, OwnerDisplayName = e.OwnerDisplayName,
                CreatedBy = Me, CreatedByDisplayName = MyDisplay
            });
            Db.ItemLinks.Add(new ItemLink { FromType = LinkType, FromId = next.Id, ToType = LinkType, ToId = e.Id, CreatedBy = Me });
            await Db.SaveChangesAsync();
            Notify.ToManagers(next, LinkType, "Improvement proposed");
            await Notify.SaveAsync();
        }
        return Ok(new { Improvement = View(e), Created = next?.Reference });
    }
}

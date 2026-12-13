using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ServiceLevelManagement;

/// <summary>Service catalogue: reference data kept by the managers.</summary>
[Route("api/services")]
public class ServicesController(AppDbContext db) : RecordController<ItService, ItServiceDto, ItServiceView>(db)
{
    protected override ItServiceView View(ItService e) => ItServiceView.From(e);
    protected override string Code => "SVC";
    protected override string LinkType => "service";
    protected override string[] Statuses => ItService.Statuses;
    protected override IReadOnlyDictionary<string, string[]> Transitions => ItService.Transitions;
    protected override bool ManagerOnly => true;
    // ADR-0014 D2: the service catalogue is readable across the whole organisation.
    protected override System.Linq.Expressions.Expression<Func<ItService, bool>> SharedWithAll => _ => true;
    protected override bool StatusChosenAtCreation => true;

    // SLM-11: an In service service has an owner (service owner).
    // SLM-16: a service is not retired while it carries an Active SLA, an open incident or an open
    // request; checked on retiring only, a service already retired stays editable.
    protected override async Task<string?> CheckStatusAsync(ItService e, string status)
    {
        if (status == "In service" && string.IsNullOrWhiteSpace(e.OwnerId))
            return "Appoint the service owner: it is required for a service in service.";
        if (status != "Retired" || e.Status == "Retired") return null;

        var agreements = await Db.Agreements.AsNoTracking()
            .Where(a => a.ServiceId == e.Id && a.Status == "Active").Select(a => a.Reference).ToListAsync();
        if (agreements.Count > 0)
            return $"This service holds an Active SLA ({string.Join(", ", agreements)}): make it expire before retiring the service.";
        var incidents = await Db.Incidents.AsNoTracking()
            .Where(i => i.ServiceId == e.Id && !IncidentManagement.Incident.Done.Contains(i.Status)).Select(i => i.Reference).ToListAsync();
        var requests = await Db.ServiceRequests.AsNoTracking()
            .Where(r => r.ServiceId == e.Id && !ServiceRequestManagement.ServiceRequest.Done.Contains(r.Status)).Select(r => r.Reference).ToListAsync();
        var open = incidents.Concat(requests).ToList();
        return open.Count > 0
            ? $"This service holds records that are still open: {string.Join(", ", open)}. Handle them before retiring the service."
            : null;
    }

    protected override string? Apply(ItService e, ItServiceDto dto, bool creating)
    {
        var error = Allowed.Check("Criticality", dto.Criticality, ItService.Criticalities);
        if (error is not null) return error;
        // CAR-04: target RTO and RPO of the service, optional, in positive hours.
        if (dto.RtoHours < 0 || dto.RpoHours < 0) return "The target RTO and RPO are positive durations, in hours.";
        e.Criticality = dto.Criticality!;
        e.RtoHours = dto.RtoHours; e.RpoHours = dto.RpoHours;
        e.ServiceHours = dto.ServiceHours ?? "";
        // SLM-14: structured service hours, checked before they are saved.
        var (_, invalid) = SAloha.Api.Core.Itil.ServiceCalendar.Parse(dto.WorkingDays, dto.OpeningTime, dto.ClosingTime, dto.Holidays, dto.TimeZone);
        if (invalid is not null) return invalid;
        static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        e.WorkingDays = (dto.WorkingDays ?? "").Replace(" ", ""); e.OpeningTime = Blank(dto.OpeningTime);
        e.ClosingTime = Blank(dto.ClosingTime); e.Holidays = (dto.Holidays ?? "").Trim(); e.TimeZone = Blank(dto.TimeZone);
        return null;
    }

    protected override IQueryable<ItService> WithDetails(IQueryable<ItService> q) => q.Include(s => s.Agreements);

    /// <summary>
    /// CFG-18, CAR-09: an In service service is "degraded" as soon as a CI of its map (CAR-05) is Out of service, and no
    /// longer only a directly linked CI; each CI involved comes with the path that links it to the service, from the CI
    /// that supports the service. A CI of another perimeter counts, without being described (PER-08, CAR-08).
    /// </summary>
    [HttpGet("{id:int}/degradation")]
    public async Task<IActionResult> Degradation(int id)
    {
        var service = await Db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service is null || !await VisibleAsync(service)) return NotFound();
        if (service.Status != "In service") return Ok(new { Degraded = false, Cis = new List<DegradedCi>() });
        var nodes = await ServiceConfigurationManagement.CmdbMap.UpstreamOfServiceAsync(Db, id);
        var byId = nodes.ToDictionary(n => n.Id);
        var cis = await Db.ConfigurationItems.AsNoTracking().Where(c => byId.Keys.Contains(c.Id))
            .Select(c => new { c.Id, c.Reference, c.Title, c.Status, c.PerimeterId }).ToDictionaryAsync(c => c.Id);
        var scope = await ScopeAsync();
        DegradationStep Describe(int ciId) => scope.Sees(cis[ciId].PerimeterId)
            ? new(ciId, cis[ciId].Reference, cis[ciId].Title, false)
            : new(0, "", ServiceConfigurationManagement.CmdbMap.Hidden, true);
        // Path: from the CI that supports the service to the CI involved, through the Via nodes.
        List<DegradationStep> PathTo(int ciId)
        {
            var chain = new List<int>();
            for (var current = ciId; current != 0; current = byId[current].Via) chain.Add(current);
            chain.Reverse();
            return chain.Select(Describe).ToList();
        }
        var outOfService = nodes.Where(n => cis.TryGetValue(n.Id, out var c) && c.Status == "Out of service")
            .OrderBy(n => n.Depth).ThenBy(n => cis[n.Id].Reference).ToList();
        return Ok(new
        {
            Degraded = outOfService.Count > 0,
            Cis = outOfService.Select(n =>
            {
                var d = Describe(n.Id);
                return new DegradedCi(d.Id, d.Reference, d.Title, d.Hidden, n.Depth, PathTo(n.Id));
            }).ToList(),
        });
    }

    /// <summary>Step of a degradation path: a CI, or a CI of another perimeter, not described.</summary>
    public record DegradationStep(int Id, string Reference, string Title, bool Hidden);
    /// <summary>Out of service CI of the service's map, at its distance from the service, with its path.</summary>
    public record DegradedCi(int Id, string Reference, string Title, bool Hidden, int Distance, List<DegradationStep> Path);

    /// <summary>CAR-05: map of a service — its CIs and, step by step, everything they depend on.</summary>
    [HttpGet("{id:int}/map")]
    public async Task<IActionResult> Map(int id)
    {
        var service = await Db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service is null || !await VisibleAsync(service)) return NotFound();
        var scope = await ScopeAsync();
        var map = await ServiceConfigurationManagement.CmdbMap.OfServiceAsync(Db, scope, id);
        // CAR-13: the continuity gaps of the service, flagged on its map.
        return Ok(map with { Coherence = await ServiceConfigurationManagement.Resilience.CoherenceAsync(Db, scope, id, Clock.Today) });
    }

    /// <summary>
    /// CAR-16, CAR-18: rebuild order of the service in waves, duration estimated through the critical path, CIs without a
    /// duration, possible cycle; <c>?format=csv</c>: the plan to print or to attach to the recovery plan (wave, CI,
    /// duration, procedure, recovery site), opened as it is by Excel.
    /// </summary>
    [HttpGet("{id:int}/reconstruction")]
    public async Task<IActionResult> Reconstruction(int id, [FromQuery] string? format)
    {
        var service = await Db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service is null || !await VisibleAsync(service)) return NotFound();
        var plan = await ServiceConfigurationManagement.Resilience.PlanAsync(Db, await ScopeAsync(), id, Clock.Today);
        if (format != "csv") return Ok(plan);
        // OWASP "CSV Injection": a text that starts with = + - @ stays text (like the log export, ADM-31).
        static string Cell(string? v)
        {
            if (v is null) return "";
            if (v.Length > 0 && "=+-@\t\r".Contains(v[0]) && !Regex.IsMatch(v, @"^[+-]?\d+([.,]\d+)?$")) v = "'" + v;
            return v.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
        }
        // Each value in its own field: quoted in the middle of a text, it would no longer be a cell.
        var csv = new StringBuilder("Rebuild plan;").Append(Cell(service.Reference)).Append(';').Append(Cell(service.Title)).Append("\r\n");
        if (plan.Cycle.Count > 0) csv.Append("Dependency cycle, no order;").Append(Cell(string.Join(", ", plan.Cycle))).Append("\r\n");
        csv.Append("Estimated duration (hours);").Append(plan.EstimatedHours?.ToString("0.#", CultureInfo.GetCultureInfo("en-GB")) ?? "incomplete")
            .Append(";Target RTO (hours);").Append(plan.RtoHours?.ToString(CultureInfo.InvariantCulture) ?? "").Append("\r\n\r\n");
        csv.Append("Wave;Reference;CI;Type;Duration (hours);Earliest end (hours);Critical path;Procedure;Recovery site\r\n");
        foreach (var w in plan.Waves)
            foreach (var c in w.Items)
                csv.Append(string.Join(';', new[]
                {
                    w.Number.ToString(CultureInfo.InvariantCulture), Cell(c.Reference), Cell(c.Title), Cell(c.CiType),
                    c.RebuildHours?.ToString("0.#", CultureInfo.GetCultureInfo("en-GB")) ?? "",
                    c.EarliestFinish?.ToString("0.#", CultureInfo.GetCultureInfo("en-GB")) ?? "", c.Critical ? "yes" : "",
                    Cell(c.Procedure is null ? "" : c.Procedure.Hidden ? c.Procedure.Title : $"{c.Procedure.Reference} {c.Procedure.Title}"),
                    Cell(c.RecoverySite),
                })).Append("\r\n");
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),
            "text/csv; charset=utf-8", $"s-aloha-reconstruction-{service.Reference}.csv");
    }

    /// <summary>
    /// CAR-13, CAR-18: the continuity of In service services — estimated rebuild duration, target RTO and RPO, gaps;
    /// those with a gap first (Configuration › Resilience).
    /// </summary>
    [HttpGet("continuity")]
    public async Task<IActionResult> Continuity()
    {
        var scope = await ScopeAsync();
        var services = await Db.Services.AsNoTracking().Where(s => s.Status == "In service").OrderBy(s => s.Title).ToListAsync();
        // A single read of the CMDB for all the services (#565), plan and gaps then computed in memory.
        var continuity = await ServiceConfigurationManagement.Resilience.ContinuityAsync(Db, scope, services);
        var withIssues = services.Zip(continuity, (s, c) => (Issues: c.Issues.Count, s.Title, Row: (object)new
        {
            s.Id, s.Reference, s.Title, s.Criticality, s.RtoHours, s.RpoHours, c.Plan.EstimatedHours, Components = c.Plan.Count,
            MissingDurations = c.Plan.MissingDurations.Count, Cycle = c.Plan.Cycle.Count > 0, c.Plan.ExceedsRto, c.Issues,
        })).ToList();
        return Ok(withIssues.OrderByDescending(x => x.Issues > 0).ThenBy(x => x.Title).Select(x => x.Row));
    }
}

/// <summary>Service level agreements (SLA), attached to a service of the catalogue.</summary>
[Route("api/agreements")]
public class AgreementsController(AppDbContext db) : RecordController<ServiceLevelAgreement, ServiceLevelAgreementDto, ServiceLevelAgreementView>(db)
{
    protected override ServiceLevelAgreementView View(ServiceLevelAgreement e) => ServiceLevelAgreementView.From(e);
    protected override string Code => "SLA";
    protected override string LinkType => "agreement";
    protected override string[] Statuses => ServiceLevelAgreement.Statuses;
    protected override IReadOnlyDictionary<string, string[]> Transitions => ServiceLevelAgreement.Transitions;
    protected override bool ManagerOnly => true;

    protected override string? Apply(ServiceLevelAgreement e, ServiceLevelAgreementDto dto, bool creating)
    {
        if (dto.AvailabilityTarget is < 0 or > 100) return "The target availability is a percentage (0 to 100).";
        if (dto.ComplianceTarget is <= 0 or > 100) return "The compliance target is a percentage (above 0, up to 100).";
        int?[] hours = [dto.ResolutionHoursP1, dto.ResolutionHoursP2, dto.ResolutionHoursP3, dto.ResolutionHoursP4];
        if (hours.Any(h => h is <= 0)) return "Resolution times are positive numbers of hours.";
        int?[] response = [dto.ResponseHoursP1, dto.ResponseHoursP2, dto.ResponseHoursP3, dto.ResponseHoursP4];
        if (response.Any(h => h is <= 0)) return "Response times are positive numbers of hours.";
        if (dto.ValidFrom is not null && dto.ValidTo is not null && dto.ValidTo < dto.ValidFrom)
            return "The end of validity comes before its start.";
        e.ServiceId = dto.ServiceId;
        e.Customer = dto.Customer ?? "";
        e.AvailabilityTarget = dto.AvailabilityTarget;
        e.ComplianceTarget = dto.ComplianceTarget;
        e.ResolutionHoursP1 = dto.ResolutionHoursP1; e.ResolutionHoursP2 = dto.ResolutionHoursP2;
        e.ResolutionHoursP3 = dto.ResolutionHoursP3; e.ResolutionHoursP4 = dto.ResolutionHoursP4;
        e.ResponseHoursP1 = dto.ResponseHoursP1; e.ResponseHoursP2 = dto.ResponseHoursP2;
        e.ResponseHoursP3 = dto.ResponseHoursP3; e.ResponseHoursP4 = dto.ResponseHoursP4;
        e.ValidFrom = Dates.Utc(dto.ValidFrom); e.ValidTo = Dates.Utc(dto.ValidTo);
        e.ReviewDate = Dates.Utc(dto.ReviewDate);
        return null;
    }

    protected override async Task<string?> ValidateAsync(ServiceLevelAgreement e)
    {
        var status = await Db.Services.Where(s => s.Id == e.ServiceId).Select(s => s.Status).FirstOrDefaultAsync();
        if (status is null) return "Choose a service from the catalogue.";
        // SLM-15: a retired service no longer receives a new agreement.
        var changed = e.Id == 0 || !Equals(Db.Entry(e).Property(x => x.ServiceId).OriginalValue, e.ServiceId);
        return changed && status == "Retired" ? "The service is retired: it no longer receives new agreements." : null;
    }

    /// <summary>
    /// SLM-03: an active agreement has complete and increasing targets
    /// (P1 ≤ P2 ≤ P3 ≤ P4), a start date, an In service service, and it is
    /// the only active one for this service and this customer.
    /// </summary>
    protected override async Task<string?> CheckStatusAsync(ServiceLevelAgreement e, string status)
    {
        if (status != "Active") return null;
        int?[] hours = [e.ResolutionHoursP1, e.ResolutionHoursP2, e.ResolutionHoursP3, e.ResolutionHoursP4];
        if (hours.Any(h => h is null))
            return "Fill in the P1 to P4 resolution times to put the agreement in force.";
        for (var i = 1; i < hours.Length; i++)
            if (hours[i] < hours[i - 1])
                return $"Resolution times must increase from P1 to P4 (P{i}: {hours[i - 1]} h, P{i + 1}: {hours[i]} h).";
        // SLM-13: response times optional; when given, they are complete, increasing
        // and do not exceed the resolution time of the same priority.
        int?[] response = [e.ResponseHoursP1, e.ResponseHoursP2, e.ResponseHoursP3, e.ResponseHoursP4];
        if (response.Any(h => h is not null))
        {
            if (response.Any(h => h is null))
                return "Fill in the P1 to P4 response times, or none.";
            for (var i = 0; i < response.Length; i++)
            {
                if (i > 0 && response[i] < response[i - 1])
                    return $"Response times must increase from P1 to P4 (P{i}: {response[i - 1]} h, P{i + 1}: {response[i]} h).";
                if (response[i] > hours[i])
                    return $"The P{i + 1} response time ({response[i]} h) exceeds its resolution time ({hours[i]} h).";
            }
        }
        if (e.ValidFrom is null) return "Fill in the start date of validity.";
        if (!await Db.Services.AnyAsync(s => s.Id == e.ServiceId && s.Status == "In service"))
            return "The agreement's service must be in service.";
        var customer = e.Customer.ToLower();
        var other = await Db.Agreements.AsNoTracking()
            .Where(a => a.Id != e.Id && a.Status == "Active" && a.ServiceId == e.ServiceId && a.Customer.ToLower() == customer)
            .Select(a => a.Reference).FirstOrDefaultAsync();
        return other is null ? null : $"An agreement is already in force for this service and this customer ({other}).";
    }

    protected override IQueryable<ServiceLevelAgreement> Filter(IQueryable<ServiceLevelAgreement> q) =>
        q.Include(a => a.Service);

    protected override IQueryable<ServiceLevelAgreement> WithDetails(IQueryable<ServiceLevelAgreement> q) =>
        q.Include(a => a.Service).Include(a => a.Reviews.OrderByDescending(r => r.ReviewedAt));

    /// <summary>
    /// SLM-20: measured compliance, month by month (YYYY-MM format, last six months by default,
    /// twenty-four at most), with the detail per priority and the target.
    /// </summary>
    [HttpGet("{id:int}/compliance")]
    public async Task<IActionResult> Compliance(int id, [FromQuery] string? from, [FromQuery] string? to)
    {
        var e = await Db.Agreements.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        static DateTime? Month(string? s) => DateTime.TryParseExact(s, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var d)
            ? DateTime.SpecifyKind(d, DateTimeKind.Utc) : null;
        var now = DateTime.UtcNow;
        var last = Month(to) ?? new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var first = Month(from) ?? last.AddMonths(-5);
        if ((from is not null && Month(from) is null) || (to is not null && Month(to) is null))
            return BadRequest(new { message = "Month in YYYY-MM format." });
        if (first > last || first < last.AddMonths(-23)) return BadRequest(new { message = "Period from 1 to 24 months." });
        var months = new List<SAloha.Api.Core.Itil.SlaCompliance.Month>();
        for (var m = first; m <= last; m = m.AddMonths(1)) months.Add(await SAloha.Api.Core.Itil.SlaCompliance.MonthAsync(Db, e, m, now));
        return Ok(new { e.ComplianceTarget, e.AvailabilityTarget, Months = months });
    }

    /// <summary>
    /// SLM-22: the manager records the SLA review (findings, decisions); the next review is
    /// postponed by 12 months, unless a date is given.
    /// </summary>
    [HttpPost("{id:int}/reviews")]
    public async Task<IActionResult> Review(int id, AgreementReviewDto dto)
    {
        var e = await Db.Agreements.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        ActOn(e.PerimeterId);
        if (!IsManager) return Forbid();
        if (e.Status == "Expired") return BadRequest(new { message = "An expired SLA is no longer reviewed: create a new agreement." });
        if (string.IsNullOrWhiteSpace(dto.Findings) && string.IsNullOrWhiteSpace(dto.Decisions))
            return BadRequest(new { message = "Fill in the findings or the decisions of the review." });
        var next = Dates.Utc(dto.NextReviewDate) ?? Clock.Today.AddMonths(12);
        if (next <= Clock.Today) return BadRequest(new { message = "The next review must be in the future." });
        var review = new AgreementReview
        {
            AgreementId = id, ReviewedBy = MyDisplay, NextReviewDate = next,
            Findings = dto.Findings?.Trim() ?? "", Decisions = dto.Decisions?.Trim() ?? ""
        };
        var error = Lengths.Check(review);
        if (error is not null) return BadRequest(new { message = error });
        Db.AgreementReviews.Add(review);
        e.ReviewDate = next; e.UpdatedAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        return Ok(AgreementReviewView.From(review));
    }
}

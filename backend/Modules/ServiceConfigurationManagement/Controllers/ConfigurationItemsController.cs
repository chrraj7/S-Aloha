using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Records;
using SAloha.Api.Core.Notifications;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

[Route("api/configuration-items")]
public class ConfigurationItemsController(AppDbContext db) : RecordController<ConfigurationItem, ConfigurationItemDto, ConfigurationItemView>(db)
{
    protected override ConfigurationItemView View(ConfigurationItem e) => ConfigurationItemView.From(e);
    protected override string Code => "CI";
    protected override string LinkType => "ci";
    protected override string[] Statuses => ConfigurationItem.Statuses;
    protected override IReadOnlyDictionary<string, string[]> Transitions => ConfigurationItem.Transitions;
    protected override bool StatusChosenAtCreation => true;
    protected override string InitialStatus(ConfigurationItem e) => "In service";

    // Fields specific to the CI, application portfolio and hardware assets: common rules (CiRules).
    protected override string? Apply(ConfigurationItem e, ConfigurationItemDto dto, bool creating) =>
        CiRules.Apply(e, dto, string.IsNullOrEmpty(dto.Status) ? (creating ? "In service" : e.Status) : dto.Status);

    // CFG-22: CI moved to Out of service → owner, and owners of the services affected (CFG-21).
    protected override void OnNotify(ConfigurationItem e, string? from, Notifier n)
    {
        if (from is null || from == "" || e.Status != "Out of service") return;
        n.ToOwner(e, LinkType, "CI moved out of service");
        foreach (var s in _servicesTouched) n.ToPrincipal(e, LinkType, s.OwnerType, s.OwnerId, $"CI moved out of service: service {s.Reference} affected");
    }

    private List<ServiceLevelManagement.ItService> _servicesTouched = [];

    // The services affected are computed before sending (OnNotify is synchronous).
    protected override async Task BeforeSaveAsync(ConfigurationItem e, bool creating)
    {
        if (creating || e.Status != "Out of service" || Db.Entry(e).Property(x => x.Status).OriginalValue == "Out of service") return;
        var graph = await ImpactGraph.LoadAsync(Db);
        _servicesTouched = await ServicesOfAsync(ImpactGraph.Traverse(e.Id, graph.Down).Select(x => x.Id).Append(e.Id));
    }

    /// <summary>CFG-16: attributes defined for each CI type.</summary>
    [HttpGet("attribute-types")]
    public IActionResult AttributeTypes() => Ok(CiAttributes.ByType);

    public const int MaxImportLines = 5000;
    private static readonly string[] ImportColumns = ["name", "type", "environment", "location", "owner", "status"];

    private static string Key(string header) =>
        new string(header.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());

    /// <summary>
    /// CFG-30: bulk import (CSV, separator ";" or ",", header required: name, type, environment,
    /// location, owner, status; the last four optional). Each line goes through the rules of a
    /// creation (types, status, owner, uniqueness, including between lines of the file). A single
    /// refused line and nothing is created: the report lists the refusals.
    /// <c>dryRun</c>: check only.
    /// </summary>
    [HttpPost("import")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Import(CiImportDto dto, [FromQuery] bool dryRun = false)
    {
        await ScopeAsync();
        var (perimeterId, refused, forbidden) = await Access.ChooseAsync(dto.PerimeterId);
        if (forbidden) return Forbid();
        if (refused is not null) return BadRequest(new { message = refused });
        ActOn(perimeterId!.Value);

        var rows = ComplianceAssessment.Csv.Parse(dto.Csv ?? "");
        if (rows.Count < 2) return BadRequest(new { message = "Empty file: one header line, then one line per CI." });
        if (rows.Count - 1 > MaxImportLines) return BadRequest(new { message = $"{MaxImportLines} lines at most per import." });
        var header = rows[0].Select(Key).ToList();
        var unknown = header.Where(h => h != "" && !ImportColumns.Select(Key).Contains(h)).ToList();
        if (!header.Contains("name") || !header.Contains("type") || unknown.Count > 0)
            return BadRequest(new
            {
                message = $"Expected header: {string.Join(";", ImportColumns)} (name and type required)"
                + (unknown.Count > 0 ? $"; unknown columns: {string.Join(", ", unknown)}." : ".")
            });
        string Cell(List<string> row, string column) { var i = header.IndexOf(Key(column)); return i >= 0 && i < row.Count ? row[i].Trim() : ""; }

        var errors = new List<object>();
        var accepted = new List<ConfigurationItemDto>();
        var seen = new HashSet<string>();
        for (var n = 1; n < rows.Count; n++)
        {
            var row = rows[n];
            var owner = Cell(row, "owner");
            var status = Cell(row, "status");
            var line = new ConfigurationItemDto(Cell(row, "name"), null, status == "" ? "Scheduled" : status,
                owner == "" ? null : "User", owner == "" ? null : owner, owner == "" ? null : owner,
                Cell(row, "type"), Cell(row, "environment") is var env && env != "" ? env : "Production", Cell(row, "location"), perimeterId);
            var probe = new ConfigurationItem { PerimeterId = perimeterId.Value };
            var error = Fill(probe, line, true) ?? await ValidateAsync(probe)
                ?? Allowed.Check("Status", line.Status, Statuses)
                ?? await CheckStatusAsync(probe, line.Status!) ?? await ConflictAsync(probe);
            // CFG-17: one name per environment, also between the lines of the file.
            if (error is null && !seen.Add($"{probe.Title.ToLowerInvariant()}|{probe.Environment}"))
                error = $"“{probe.Title}” appears twice for the {probe.Environment} environment in the file.";
            if (error is not null) errors.Add(new { Line = n + 1, Name = line.Title, Message = error });
            else accepted.Add(line);
        }
        if (errors.Count > 0)
            return BadRequest(new { message = $"{errors.Count} line(s) refused: nothing was imported.", Created = 0, Errors = errors });
        if (dryRun) return Ok(new { message = $"{accepted.Count} CIs ready to import.", Created = 0, Ready = accepted.Count, Errors = errors });

        await using var tx = await Db.Database.BeginTransactionAsync();
        var created = new List<string>();
        foreach (var line in accepted)
        {
            var e = await References.CreateAsync(Db, Code, () =>
            {
                var x = new ConfigurationItem { PerimeterId = perimeterId.Value };
                Fill(x, line, true);
                x.Status = line.Status!;
                x.CreatedBy = Me; x.CreatedByDisplayName = MyDisplay;
                return x;
            });
            created.Add(e.Reference);
        }
        await tx.CommitAsync();
        return Ok(new { message = $"{created.Count} CIs imported.", Created = created.Count, References = created, Errors = errors });
    }

    /// <summary>CFG-15: the owner (or a manager) attests that the record is accurate.</summary>
    [HttpPost("{id:int}/verify")]
    public async Task<IActionResult> Verify(int id)
    {
        var e = await Db.ConfigurationItems.FindAsync(id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        ActOn(e.PerimeterId);
        if (!IsManager && !User.Designates(e.OwnerType, e.OwnerId)) return Forbid();
        e.LastVerifiedAt = DateTime.UtcNow; e.LastVerifiedBy = MyDisplay;
        await Db.SaveChangesAsync();
        return Ok(View(e));
    }

    // CFG-12: retiring a CI is reserved to managers.
    protected override bool RequiresManager(string status) => status == "Retired";

    // CFG-11, CFG-43, CFG-44, CFG-48: common conditions (CiRules).
    // CFG-13: a CI linked to an open incident or change cannot be retired.
    protected override async Task<string?> CheckStatusAsync(ConfigurationItem e, string status)
    {
        if (CiRules.CheckStatus(e, status) is { } error) return error;

        if (status == "Retired")
        {
            var openIncidents = await (
                from link in Db.ItemLinks
                where (link.FromType == "ci" && link.FromId == e.Id && link.ToType == "incident")
                   || (link.ToType == "ci" && link.ToId == e.Id && link.FromType == "incident")
                let incId = link.FromType == "incident" ? link.FromId : link.ToId
                join inc in Db.Incidents on incId equals inc.Id
                where !IncidentManagement.Incident.Done.Contains(inc.Status)
                select inc.Reference
            ).ToListAsync();

            var openChanges = await (
                from link in Db.ItemLinks
                where (link.FromType == "ci" && link.FromId == e.Id && link.ToType == "change")
                   || (link.ToType == "ci" && link.ToId == e.Id && link.FromType == "change")
                let chgId = link.FromType == "change" ? link.FromId : link.ToId
                join chg in Db.Changes on chgId equals chg.Id
                where !ChangeEnablement.Change.Done.Contains(chg.Status)
                select chg.Reference
            ).ToListAsync();

            var openRefs = openIncidents.Concat(openChanges).ToList();
            if (openRefs.Count > 0)
                return $"This CI is linked to records that are still open: {string.Join(", ", openRefs)}.";
        }

        return null;
    }

    // CFG-17, CFG-43, CFG-44: name per environment, application code and serial number unique.
    protected override Task<string?> ConflictAsync(ConfigurationItem e) => CiRules.ConflictAsync(Db, e);

    // Search widened to identifiers: application code, serial number, IP address.
    protected override IQueryable<ConfigurationItem> Search(IQueryable<ConfigurationItem> q, string key) =>
        q.Where(x => x.Title.ToLower().Contains(key) || x.Reference.ToLower().Contains(key)
                     || (x.AppCode != null && x.AppCode.ToLower().Contains(key))
                     || (x.SerialNumber != null && x.SerialNumber.ToLower().Contains(key))
                     || (x.IpAddress != null && x.IpAddress.Contains(key)));

    protected override IQueryable<ConfigurationItem> Filter(IQueryable<ConfigurationItem> q)
    {
        var type = Request.Query["type"].ToString();
        return string.IsNullOrEmpty(type) ? q : q.Where(c => c.CiType == type);
    }

    /// <summary>
    /// CFG-39: inventory report — application portfolio (governance, criticality, life cycle) and
    /// hardware assets (identification, warranty, end of support CFG-47), on my perimeters.
    /// </summary>
    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory([FromQuery] bool retired = false)
    {
        var q = await InScopeAsync(Db.ConfigurationItems.AsNoTracking());
        if (!retired) q = q.Where(c => c.Status != "Retired");
        var today = Clock.Today;
        var rules = await Db.Set<EndOfLifeRule>().AsNoTracking().ToListAsync();
        var apps = await q.Where(c => c.CiType == "Application").OrderBy(c => c.AppCode ?? c.Title).ToListAsync();
        var hardwareTypes = ConfigurationItem.HardwareTypes;
        var hardware = await q.Where(c => hardwareTypes.Contains(c.CiType)).OrderBy(c => c.CiType).ThenBy(c => c.Title).ToListAsync();
        bool Governed(ConfigurationItem a) => a.AppCode != null && a.BusinessUnit != null && a.BusinessOwnerId != null
                                              && a.TechnicalOwnerId != null && a.Criticality != null;
        var assets = hardware.Select(c => new { Ci = c, Support = Obsolescence.Of(c, rules, today), Warranty = Obsolescence.Warranty(c, today) }).ToList();
        return Ok(new
        {
            Summary = new
            {
                Applications = apps.Count,
                Governed = apps.Count(Governed),
                Hardware = hardware.Count,
                SupportPassed = assets.Count(a => a.Support.State == Obsolescence.Passed),
                SupportNear = assets.Count(a => a.Support.State == Obsolescence.Near),
                WarrantyExpired = assets.Count(a => a.Warranty == Obsolescence.WarrantyExpired),
                MissingSerial = hardware.Count(c => ConfigurationItem.PhysicalTypes.Contains(c.CiType) && c.SerialNumber == null),
            },
            Applications = apps.Select(a => new
            {
                a.Id, a.Reference, a.Title, a.Status, a.Environment, a.AppCode, a.BusinessUnit, a.BusinessOwnerDisplayName,
                a.TechnicalOwnerDisplayName, a.OwnerDisplayName, a.Criticality, a.AppLifecycle, a.RtoHours, a.RpoHours,
                a.GdprSensitive, a.Nis2Scope, Governed = Governed(a)
            }),
            Hardware = assets.Select(x => new
            {
                x.Ci.Id, x.Ci.Reference, x.Ci.Title, x.Ci.CiType, x.Ci.Status, x.Ci.Environment, x.Ci.Vendor, x.Ci.Model,
                x.Ci.SerialNumber, x.Ci.Location, x.Ci.IpAddress, x.Ci.OperatingSystem, x.Ci.PurchaseDate, x.Ci.WarrantyExpiry,
                x.Warranty, SupportState = x.Support.State, SupportDate = x.Support.Date, SupportSource = x.Support.Source,
                x.Ci.OwnerDisplayName
            })
        });
    }

    protected override IQueryable<ConfigurationItem> WithDetails(IQueryable<ConfigurationItem> q) =>
        q.Include(c => c.Outgoing).ThenInclude(r => r.Target)
         .Include(c => c.Incoming).ThenInclude(r => r.Source);

    /// <summary>
    /// Transitive impact view: downstream, what is affected if this CI goes down; upstream, what it
    /// depends on. Breadth-first walk over the whole graph of relationships: each CI appears only once,
    /// at its shortest distance, which also stops the walk in case of a cycle. Added to it are the open
    /// incidents and changes linked to this CI that the user sees (MCP-05, <c>ci_impact</c>).
    /// </summary>
    [HttpGet("{id:int}/impact")]
    public async Task<IActionResult> Impact(int id)
    {
        if (!await VisibleAsync(id)) return NotFound();
        var graph = await ImpactGraph.LoadAsync(Db);
        var downstream = ImpactGraph.Traverse(id, graph.Down);
        var upstream = ImpactGraph.Traverse(id, graph.Up);
        var describe = await DescriberAsync(downstream.Concat(upstream).SelectMany(n => new[] { n.Id, n.Via }));
        // CFG-21: the services affected if this CI goes down (its own and those of the downstream CIs).
        var services = await ServicesTouchedAsync(downstream.Select(n => n.Id).Append(id));
        var (incidents, changes) = await OpenLinkedAsync(id);
        return Ok(new
        {
            Downstream = downstream.Select(describe), Upstream = upstream.Select(describe), Services = services,
            OpenIncidents = incidents, OpenChanges = changes
        });
    }

    /// <summary>MCP-05: open incidents and changes linked to this CI, in the user's perimeters (PER-08), oldest first.</summary>
    private async Task<(List<object> Incidents, List<object> Changes)> OpenLinkedAsync(int id)
    {
        var links = await Db.ItemLinks.AsNoTracking()
            .Where(l => (l.FromType == "ci" && l.FromId == id && (l.ToType == "incident" || l.ToType == "change"))
                     || (l.ToType == "ci" && l.ToId == id && (l.FromType == "incident" || l.FromType == "change")))
            .ToListAsync();
        var others = links.Select(l => l.FromType == "ci" && l.FromId == id ? (Type: l.ToType, Id: l.ToId) : (Type: l.FromType, Id: l.FromId)).ToList();
        var incidentIds = others.Where(o => o.Type == "incident").Select(o => o.Id).Distinct().ToList();
        var changeIds = others.Where(o => o.Type == "change").Select(o => o.Id).Distinct().ToList();
        var scope = await ScopeAsync();
        var incidents = await Db.Incidents.AsNoTracking()
            .Where(i => incidentIds.Contains(i.Id) && !IncidentManagement.Incident.Done.Contains(i.Status))
            .OrderBy(i => i.CreatedAt).ThenBy(i => i.Id)
            .Select(i => new { i.Id, i.Reference, i.Title, i.Status, i.Priority, i.PerimeterId, i.CreatedAt }).ToListAsync();
        var changes = await Db.Changes.AsNoTracking()
            .Where(c => changeIds.Contains(c.Id) && !ChangeEnablement.Change.Done.Contains(c.Status))
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .Select(c => new { c.Id, c.Reference, c.Title, c.Status, c.PerimeterId, c.CreatedAt }).ToListAsync();
        return (incidents.Where(i => scope.Sees(i.PerimeterId)).Select(i => (object)new { i.Id, i.Reference, i.Title, i.Status, i.Priority, i.CreatedAt }).ToList(),
            changes.Where(c => scope.Sees(c.PerimeterId)).Select(c => (object)new { c.Id, c.Reference, c.Title, c.Status, c.CreatedAt }).ToList());
    }

    /// <summary>
    /// CFG-20: impact of a record linked to CIs (a change) — its visible CIs, everything that depends on
    /// them downstream (at the shortest distance), and the services affected.
    /// </summary>
    [HttpGet("impact-of")]
    public async Task<IActionResult> ImpactOf([FromQuery] string type, [FromQuery] int id)
    {
        var kind = ItemLinks.ByType(type);
        var target = kind is null ? null : await kind.Query(Db).FirstOrDefaultAsync(t => t.Id == id);
        var scope = await ScopeAsync();
        if (target is null || !scope.Sees(target)) return NotFound();
        var linked = await Db.ItemLinks.AsNoTracking()
            .Where(l => (l.FromType == type && l.FromId == id && l.ToType == "ci") || (l.ToType == type && l.ToId == id && l.FromType == "ci"))
            .Select(l => l.FromType == "ci" ? l.FromId : l.ToId).Distinct().ToListAsync();
        var cis = await Db.ConfigurationItems.AsNoTracking().Where(c => linked.Contains(c.Id)).ToListAsync();
        cis = cis.Where(c => scope.Sees(c.PerimeterId)).ToList();
        var graph = await ImpactGraph.LoadAsync(Db);
        var downstream = cis.SelectMany(c => ImpactGraph.Traverse(c.Id, graph.Down))
            .Where(n => !cis.Any(c => c.Id == n.Id))
            .GroupBy(n => n.Id).Select(g => g.OrderBy(n => n.Depth).First()).OrderBy(n => n.Depth).ToList();
        var describe = await DescriberAsync(downstream.SelectMany(n => new[] { n.Id, n.Via }));
        var services = await ServicesTouchedAsync(cis.Select(c => c.Id).Concat(downstream.Select(n => n.Id)));
        return Ok(new
        {
            Cis = cis.Select(c => new { c.Id, c.Reference, c.Title, c.CiType, c.Status }),
            Downstream = downstream.Select(describe), Services = services
        });
    }

    /// <summary>Description of an impact node; a CI of another perimeter is not described (PER-08).</summary>
    private async Task<Func<ImpactGraph.Node, object>> DescriberAsync(IEnumerable<int> idList)
    {
        var ids = idList.Distinct().ToList();
        var cis = await Db.ConfigurationItems.AsNoTracking().Where(c => ids.Contains(c.Id))
            .Select(c => new { c.Id, c.Reference, c.Title, c.CiType, c.Status, c.PerimeterId }).ToDictionaryAsync(c => c.Id);
        var scope = await ScopeAsync();
        string Name(int ciId, string text) => scope.Sees(cis[ciId].PerimeterId) ? text : "CI in another perimeter";
        return n => new
        {
            Id = scope.Sees(cis[n.Id].PerimeterId) ? n.Id : 0,
            Reference = Name(n.Id, cis[n.Id].Reference), Title = Name(n.Id, cis[n.Id].Title), cis[n.Id].CiType, cis[n.Id].Status,
            n.Depth, n.Relation,
            Via = new { Id = scope.Sees(cis[n.Via].PerimeterId) ? n.Via : 0, Reference = Name(n.Via, cis[n.Via].Reference), Title = Name(n.Via, cis[n.Via].Title) }
        };
    }

    /// <summary>CFG-21: services supported by these CIs (CI ↔ service links), from the catalogue.</summary>
    private async Task<List<ServiceLevelManagement.ItService>> ServicesOfAsync(IEnumerable<int> ciIdList)
    {
        var ciIds = ciIdList.Distinct().ToList();
        var serviceIds = await Db.ItemLinks.AsNoTracking()
            .Where(l => (l.FromType == "ci" && ciIds.Contains(l.FromId) && l.ToType == "service")
                        || (l.ToType == "ci" && ciIds.Contains(l.ToId) && l.FromType == "service"))
            .Select(l => l.FromType == "service" ? l.FromId : l.ToId).Distinct().ToListAsync();
        return await Db.Services.AsNoTracking().Where(s => serviceIds.Contains(s.Id)).OrderBy(s => s.Title).ToListAsync();
    }

    private async Task<List<object>> ServicesTouchedAsync(IEnumerable<int> ciIds) =>
        (await ServicesOfAsync(ciIds)).Select(s => (object)new { s.Id, s.Reference, s.Title, s.Status, s.OwnerDisplayName }).ToList();

    /// <summary>CAR-06: map of a CI, its upstream and downstream down to the chosen depth (1 to 5, 2 by default).</summary>
    [HttpGet("{id:int}/map")]
    public async Task<IActionResult> Map(int id, [FromQuery] int? depth)
    {
        if (!await VisibleAsync(id)) return NotFound();
        var d = depth ?? 2;
        if (d is < 1 or > 5) return BadRequest(new { message = "The depth goes from 1 to 5." });
        return Ok(await CmdbMap.OfCiAsync(Db, await ScopeAsync(), id, d));
    }

    /// <summary>CAR-07: CMDB map of the user's perimeters, filtered; beyond 500 nodes, the number only.</summary>
    [HttpGet("map")]
    public async Task<IActionResult> CmdbMapOf([FromQuery] int? perimeter, [FromQuery] string? environment, [FromQuery] int? tier,
        [FromQuery] string? type, [FromQuery] string? criticality, [FromQuery] int? service)
    {
        if (tier is < Tiers.Infrastructure or > Tiers.Business) return BadRequest(new { message = "The tier is 0, 1 or 2." });
        var scope = await ScopeAsync();
        if (perimeter is { } p && !scope.Sees(p)) return Forbid();
        return Ok(await CmdbMap.OfCmdbAsync(Db, scope, new CmdbMapFilter(perimeter, environment, tier, type, criticality, service)));
    }

    /// <summary>CAR-14: critical components of the user's perimeters.</summary>
    [HttpGet("critical")]
    public async Task<IActionResult> Critical() => Ok(await Resilience.CriticalAsync(Db, await ScopeAsync(), Clock.Today));

    /// <summary>CAR-17: CIs of a service's map, of my perimeters, without a successful restore test for 12 months.</summary>
    [HttpGet("restoration-due")]
    public async Task<IActionResult> RestorationDue()
    {
        var scope = await ScopeAsync();
        return Ok((await Resilience.DueAsync(Db, Clock.Today)).Where(c => scope.Sees(c.PerimeterId))
            .Select(c => new { c.Id, c.Reference, c.Title, c.LastSuccess }));
    }

    /// <summary>
    /// CAR-15: rebuild record of a CI, with its procedure (a knowledge article), its last restore tests
    /// (CAR-17) and its state: complete when the duration, the procedure and a successful test less than
    /// 12 months old are there.
    /// </summary>
    [HttpGet("{id:int}/reconstruction")]
    public async Task<IActionResult> Reconstruction(int id)
    {
        var e = await Db.ConfigurationItems.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        return Ok(await ReconstructionViewAsync(e));
    }

    /// <summary>CAR-15: changing the rebuild record, for whoever can change the CI.</summary>
    [HttpPut("{id:int}/reconstruction")]
    public async Task<IActionResult> UpdateReconstruction(int id, ReconstructionDto dto)
    {
        var e = await Db.ConfigurationItems.FirstOrDefaultAsync(c => c.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        ActOn(e.PerimeterId);
        if (!CanEdit(e)) return Forbid();
        static string? Blank(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        var error = Allowed.Check("Automation", Blank(dto.Automation), ConfigurationItem.Automations, optional: true)
                    ?? Allowed.Check("Confidence level", Blank(dto.Confidence), ConfigurationItem.Confidences, optional: true);
        if (error is not null) return BadRequest(new { message = error });
        if (dto.RebuildHours is <= 0 or > 99999) return BadRequest(new { message = "The rebuild duration is a positive duration, in hours." });
        if (Blank(dto.RecoverySite)?.Length > 150) return BadRequest(new { message = "Recovery site: 150 characters at most." });
        if (Blank(dto.AutomationTool)?.Length > 100) return BadRequest(new { message = "Automation tool: 100 characters at most." });
        // A procedure already chosen stays, even if the user does not see it (article of another perimeter); a new one must be visible.
        if (dto.ProcedureArticleId is { } articleId && articleId != e.ProcedureArticleId && await VisibleArticleAsync(articleId) is null)
            return BadRequest(new { message = "Procedure: no visible knowledge article has this identifier." });
        e.RebuildHours = dto.RebuildHours is { } h ? Math.Round(h, 1, MidpointRounding.AwayFromZero) : null;
        e.RecoverySite = Blank(dto.RecoverySite);
        e.ProcedureArticleId = dto.ProcedureArticleId;
        e.RebuildAutomation = Blank(dto.Automation);
        e.AutomationTool = e.RebuildAutomation is null or "None" ? null : Blank(dto.AutomationTool);
        e.RebuildConfidence = Blank(dto.Confidence);
        e.UpdatedAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        return Ok(await ReconstructionViewAsync(e));
    }

    /// <summary>CAR-17: recording a restore test, by the CI's owner or a manager (like CFG-15).</summary>
    [HttpPost("{id:int}/restoration-tests")]
    public async Task<IActionResult> RecordRestorationTest(int id, RestorationTestDto dto)
    {
        var e = await Db.ConfigurationItems.FirstOrDefaultAsync(c => c.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        ActOn(e.PerimeterId);
        if (!IsManager && !User.Designates(e.OwnerType, e.OwnerId)) return Forbid();
        var error = Allowed.Check("Outcome", dto.Result, RestorationTest.Results);
        if (error is not null) return BadRequest(new { message = error });
        if (dto.TestedOn is not { } testedOn) return BadRequest(new { message = "Give the date of the test." });
        var day = DateTime.SpecifyKind(testedOn.Date, DateTimeKind.Utc);
        if (day > Clock.Today) return BadRequest(new { message = "The date of the test cannot be in the future." });
        var comment = dto.Comment?.Trim() ?? "";
        if (comment.Length > 1000) return BadRequest(new { message = "Comment: 1,000 characters at most." });
        Db.RestorationTests.Add(new RestorationTest
        {
            ConfigurationItemId = e.Id, TestedOn = day, Result = dto.Result!, Comment = comment,
            RecordedBy = Me, RecordedByDisplayName = MyDisplay,
        });
        await Db.SaveChangesAsync();
        return Ok(await ReconstructionViewAsync(e));
    }

    /// <summary>A visible knowledge article: of my perimeters, or published (PER-05); null otherwise.</summary>
    private async Task<KnowledgeManagement.KnowledgeArticle?> VisibleArticleAsync(int articleId)
    {
        var a = await Db.KnowledgeArticles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == articleId);
        return a is not null && (a.Status == "Published" || (await ScopeAsync()).Sees(a.PerimeterId)) ? a : null;
    }

    private async Task<object> ReconstructionViewAsync(ConfigurationItem e)
    {
        var tests = await Db.RestorationTests.AsNoTracking().Where(t => t.ConfigurationItemId == e.Id)
            .OrderByDescending(t => t.TestedOn).ThenByDescending(t => t.Id).Take(10)
            .Select(t => new { t.Id, t.TestedOn, t.Result, t.Comment, t.RecordedByDisplayName, t.RecordedAt }).ToListAsync();
        var lastSuccess = await Db.RestorationTests.AsNoTracking().Where(t => t.ConfigurationItemId == e.Id && t.Result == "Successful")
            .OrderByDescending(t => t.TestedOn).Select(t => (DateTime?)t.TestedOn).FirstOrDefaultAsync();
        var article = e.ProcedureArticleId is { } articleId ? await Db.KnowledgeArticles.AsNoTracking().FirstOrDefaultAsync(a => a.Id == articleId) : null;
        var scope = await ScopeAsync();
        var articleVisible = article is not null && (article.Status == "Published" || scope.Sees(article.PerimeterId));
        var recentSuccess = lastSuccess is { } s && s > Clock.Today.AddMonths(-12);
        var missing = new List<string>();
        if (e.RebuildHours is null) missing.Add("rebuild duration");
        if (article is null) missing.Add("procedure");
        if (!recentSuccess) missing.Add("restoration test successful within the last 12 months");
        ActOn(e.PerimeterId);
        return new
        {
            e.Id, e.Reference, Tier = Tiers.Of(e.CiType), e.RebuildHours, e.RecoverySite, e.ProcedureArticleId,
            Procedure = article is null ? null : articleVisible
                ? new { article.Id, article.Reference, article.Title, article.Status, Hidden = false }
                : new { Id = 0, Reference = "", Title = "Article in another perimeter", article.Status, Hidden = true },
            Automation = e.RebuildAutomation, e.AutomationTool, Confidence = e.RebuildConfidence,
            LastSuccessfulTest = lastSuccess, Complete = missing.Count == 0, Missing = missing, Tests = tests,
            CanEdit = scope.Sees(e.PerimeterId) && CanEdit(e),
            CanRecordTest = scope.Sees(e.PerimeterId) && (IsManager || User.Designates(e.OwnerType, e.OwnerId)),
        };
    }

    /// <summary>Links this CI to another one, named by its reference.</summary>
    [HttpPost("{id:int}/relations")]
    public async Task<IActionResult> AddRelation(int id, CiRelationshipDto dto)
    {
        var error = Allowed.Check("Relationship type", dto.Type, CiRelationship.Types);
        if (error is not null) return BadRequest(new { message = error });
        var source = await Db.ConfigurationItems.FirstOrDefaultAsync(c => c.Id == id);
        if (source is null || !await VisibleAsync(source)) return NotFound();
        var reference = dto.TargetReference.Trim().ToUpper();
        var target = await Db.ConfigurationItems.FirstOrDefaultAsync(c => c.Reference == reference);
        // PER-08: relating requires seeing both CIs.
        if (target is null || !await VisibleAsync(target)) return BadRequest(new { message = $"No CI with reference “{dto.TargetReference}”." });
        if (target.Id == id) return BadRequest(new { message = "A CI cannot be linked to itself." });
        // CFG-14: a retired CI can no longer be related.
        if (source.Status == "Retired" || target.Status == "Retired")
            return BadRequest(new { message = "A retired CI can no longer be linked." });
        if (await Db.CiRelationships.AnyAsync(r => r.SourceId == id && r.TargetId == target.Id && r.Type == dto.Type))
            return Conflict(new { message = "This relationship already exists." });
        // CAR-03: a data relationship goes from an application to data, which have at most one owner.
        if (await CiRelationship.DataRefusalAsync(Db, source, target, dto.Type) is { } refusal)
            return refusal.Status == 409 ? Conflict(new { message = refusal.Message }) : BadRequest(new { message = refusal.Message });

        var rel = new CiRelationship { SourceId = id, TargetId = target.Id, Type = dto.Type };
        Db.CiRelationships.Add(rel);
        await Db.SaveChangesAsync();
        return Ok(new { rel.Id, rel.Type, Target = new { target.Id, target.Reference, target.Title } });
    }

    [HttpDelete("relations/{relationId:int}")]
    public async Task<IActionResult> RemoveRelation(int relationId)
    {
        var rel = await Db.CiRelationships.FindAsync(relationId);
        if (rel is null || !await VisibleAsync(rel.SourceId)) return NotFound();
        Db.CiRelationships.Remove(rel);
        await Db.SaveChangesAsync();
        return NoContent();
    }
}

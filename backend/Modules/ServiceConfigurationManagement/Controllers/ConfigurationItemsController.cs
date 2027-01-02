using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Links;
using Tafarina.Api.Core.Records;
using Tafarina.Api.Core.Notifications;
using Tafarina.Api.Core.Platform;

namespace Tafarina.Api.Modules.ServiceConfigurationManagement;

[Route("api/configuration-items")]
public class ConfigurationItemsController(AppDbContext db) : RecordController<ConfigurationItem, ConfigurationItemDto, ConfigurationItemView>(db)
{
    // PER-08 : une relation vers un CI d'un autre périmètre se lit sans le décrire, comme sur la carte (CAR-08). La
    // portée est chargée par la vérification de visibilité qui précède toujours la vue ; sans elle, rien n'est décrit.
    protected override ConfigurationItemView View(ConfigurationItem e) => ConfigurationItemView.From(e) with
    {
        Outgoing = e.Outgoing.Select(r => Shown(r.Target) ? CiRelationshipView.From(r)
            : CiRelationshipView.From(r) with { TargetId = 0, Target = CiSummary.Hidden }).ToList(),
        Incoming = e.Incoming.Select(r => Shown(r.Source) ? CiRelationshipView.From(r)
            : CiRelationshipView.From(r) with { SourceId = 0, Source = CiSummary.Hidden }).ToList()
    };

    private bool Shown(ConfigurationItem? other) => other is null || Access.Loaded?.Sees(other.PerimeterId) == true;
    protected override string Code => "CI";
    protected override string LinkType => "ci";
    protected override string[] Statuses => ConfigurationItem.Statuses;
    protected override IReadOnlyDictionary<string, string[]> Transitions => ConfigurationItem.Transitions;
    protected override bool StatusChosenAtCreation => true;
    protected override string InitialStatus(ConfigurationItem e) => "En service";

    // Champs propres au CI, portefeuille applicatif et actifs matériels : règles communes (CiRules).
    protected override string? Apply(ConfigurationItem e, ConfigurationItemDto dto, bool creating) =>
        CiRules.Apply(e, dto, string.IsNullOrEmpty(dto.Status) ? (creating ? "En service" : e.Status) : dto.Status);

    // CFG-22 : CI passé Hors service → propriétaire, et responsables des services touchés (CFG-21).
    protected override void OnNotify(ConfigurationItem e, string? from, Notifier n)
    {
        if (from is null || from == "" || e.Status != "Hors service") return;
        n.ToOwner(e, LinkType, "CI passé hors service");
        foreach (var s in _servicesTouched) n.ToPrincipal(e, LinkType, s.OwnerType, s.OwnerId, $"CI passé hors service : service {s.Reference} touché");
    }

    private List<ServiceLevelManagement.ItService> _servicesTouched = [];

    // Les services touchés se calculent avant l'envoi (OnNotify est synchrone).
    protected override async Task BeforeSaveAsync(ConfigurationItem e, bool creating)
    {
        if (creating || e.Status != "Hors service" || Db.Entry(e).Property(x => x.Status).OriginalValue == "Hors service") return;
        var graph = await ImpactGraph.LoadAsync(Db);
        _servicesTouched = await ServicesOfAsync(ImpactGraph.Traverse(e.Id, graph.Down).Select(x => x.Id).Append(e.Id));
    }

    /// <summary>CFG-16 : attributs définis pour chaque type de CI.</summary>
    [HttpGet("attribute-types")]
    public IActionResult AttributeTypes() => Ok(CiAttributes.ByType);

    public const int MaxImportLines = 5000;
    // Plafond du corps, vérifié avant la désérialisation : 5 000 lignes tiennent en 1 Mo environ,
    // comme l'import du texte du référentiel NIS 2.
    public const int MaxImportBytes = 5_000_000;
    private static readonly string[] ImportColumns = ["nom", "type", "environnement", "emplacement", "propriétaire", "statut"];

    private static string Key(string header) =>
        new string(header.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());

    /// <summary>
    /// CFG-30 : import en masse (CSV, séparateur « ; » ou « , », en-tête obligatoire : nom, type,
    /// environnement, emplacement, propriétaire, statut ; les quatre dernières facultatives). Chaque
    /// ligne passe les règles d'une création (types, statut, propriétaire, unicité, y compris entre
    /// lignes du fichier). Une seule ligne refusée et rien n'est créé : le rapport liste les refus.
    /// <c>dryRun</c> : contrôle seul.
    /// </summary>
    [HttpPost("import")]
    [Authorize(Policy = "Admin")]
    [RequestSizeLimit(MaxImportBytes), DeclaredBodyLimit(MaxImportBytes)]
    public async Task<IActionResult> Import(CiImportDto dto, [FromQuery] bool dryRun = false)
    {
        await ScopeAsync();
        var (perimeterId, refused, forbidden) = await Access.ChooseAsync(dto.PerimeterId);
        if (forbidden) return Forbid();
        if (refused is not null) return BadRequest(new { message = refused });
        ActOn(perimeterId!.Value);

        var rows = ComplianceAssessment.Csv.Parse(dto.Csv ?? "");
        if (rows.Count < 2) return BadRequest(new { message = "Fichier vide : une ligne d'en-tête puis une ligne par CI." });
        if (rows.Count - 1 > MaxImportLines) return BadRequest(new { message = $"{MaxImportLines} lignes au plus par import." });
        var header = rows[0].Select(Key).ToList();
        var unknown = header.Where(h => h != "" && !ImportColumns.Select(Key).Contains(h)).ToList();
        if (!header.Contains("nom") || !header.Contains("type") || unknown.Count > 0)
            return BadRequest(new
            {
                message = $"En-tête attendu : {string.Join(";", ImportColumns)} (nom et type obligatoires)"
                + (unknown.Count > 0 ? $" ; colonnes inconnues : {string.Join(", ", unknown)}." : ".")
            });
        string Cell(List<string> row, string column) { var i = header.IndexOf(Key(column)); return i >= 0 && i < row.Count ? row[i].Trim() : ""; }

        var errors = new List<object>();
        var accepted = new List<ConfigurationItemDto>();
        var seen = new HashSet<string>();
        var checkedLines = new List<(int Line, ConfigurationItemDto Dto, ConfigurationItem Probe, string? Error)>();
        for (var n = 1; n < rows.Count; n++)
        {
            var row = rows[n];
            var owner = Cell(row, "propriétaire");
            var status = Cell(row, "statut");
            var line = new ConfigurationItemDto(Cell(row, "nom"), null, status == "" ? "Planifié" : status,
                owner == "" ? null : "User", owner == "" ? null : owner, owner == "" ? null : owner,
                Cell(row, "type"), Cell(row, "environnement") is var env && env != "" ? env : "Production", Cell(row, "emplacement"), perimeterId);
            var probe = new ConfigurationItem { PerimeterId = perimeterId.Value };
            var error = Fill(probe, line, true) ?? await ValidateAsync(probe)
                ?? Allowed.Check("Statut", line.Status, Statuses)
                ?? await CheckStatusAsync(probe, line.Status!);
            checkedLines.Add((n + 1, line, probe, error));
        }
        // CFG-17 : les CI non retirés, de tous les périmètres, qui portent déjà le nom d'une ligne, lus une fois pour tout le
        // fichier (#1015 : une requête par ligne) ; même comparaison que CiRules.ConflictAsync, sans tenir compte de la casse.
        var names = checkedLines.Where(c => c.Error is null).Select(c => c.Probe.Title.ToLower()).Distinct().ToList();
        var taken = (await Db.ConfigurationItems.AsNoTracking().Where(c => c.Status != "Retiré" && names.Contains(c.Title.ToLower()))
                .Select(c => new { c.Environment, Title = c.Title.ToLower(), c.Reference }).ToListAsync())
            .GroupBy(c => (c.Environment, c.Title)).ToDictionary(g => g.Key, g => g.First().Reference);
        foreach (var (lineNumber, line, probe, checkedError) in checkedLines)
        {
            var error = checkedError;
            if (error is null && probe.Status != "Retiré" && taken.TryGetValue((probe.Environment, probe.Title.ToLower()), out var twin))
                error = $"Un CI « {probe.Title} » existe déjà en {probe.Environment} ({twin}).";
            // Code applicatif et numéro de série : l'import n'en porte pas ; s'il en portait, le contrôle complet s'applique.
            if (error is null && (probe.AppCode is not null || probe.SerialNumber is not null)) error = await ConflictAsync(probe);
            // CFG-17 : un nom par environnement, aussi entre les lignes du fichier.
            if (error is null && !seen.Add($"{probe.Title.ToLowerInvariant()}|{probe.Environment}"))
                error = $"« {probe.Title} » figure deux fois pour l'environnement {probe.Environment} dans le fichier.";
            if (error is not null) errors.Add(new { Line = lineNumber, Name = line.Title, Message = error });
            else accepted.Add(line);
        }
        if (errors.Count > 0)
            return BadRequest(new { message = $"{errors.Count} ligne(s) refusée(s) : rien n'a été importé.", Created = 0, Errors = errors });
        if (dryRun) return Ok(new { message = $"{accepted.Count} CI prêts à importer.", Created = 0, Ready = accepted.Count, Errors = errors });

        // Une plage de références réservée, puis des lots enregistrés et oubliés du suivi d'EF Core : un enregistrement par
        // CI relisait tous les CI déjà suivis (#1015). Une création simultanée qui prend une référence de la plage fait
        // reprendre l'import entier, comme une création seule (References.CreateAsync).
        for (var attempt = 1; ; attempt++)
        {
            await using var tx = await Db.Database.BeginTransactionAsync();
            var created = await References.ReserveAsync<ConfigurationItem>(Db, Code, accepted.Count);
            try
            {
                for (var i = 0; i < accepted.Count; i++)
                {
                    var x = new ConfigurationItem { PerimeterId = perimeterId.Value };
                    Fill(x, accepted[i], true);
                    x.Status = accepted[i].Status!;
                    x.CreatedBy = Me; x.CreatedByDisplayName = MyDisplay;
                    x.Reference = created[i];
                    Db.ConfigurationItems.Add(x);
                    if ((i + 1) % ImportBatch != 0 && i < accepted.Count - 1) continue;
                    await Db.SaveChangesAsync();
                    Db.ChangeTracker.Clear();
                }
                await tx.CommitAsync();
                return Ok(new { message = $"{created.Count} CI importés.", Created = created.Count, References = created, Errors = errors });
            }
            catch (DbUpdateException) when (attempt < ImportAttempts)
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                // Toute autre erreur d'enregistrement que la collision de référence remonte telle quelle.
                if (!await Db.ConfigurationItems.AnyAsync(c => created.Contains(c.Reference))) throw;
                await Task.Delay(Random.Shared.Next(5, 25 * attempt));
            }
        }
    }

    private const int ImportBatch = 500;
    private const int ImportAttempts = 10;

    /// <summary>CFG-15 : le propriétaire (ou un gestionnaire) atteste que la fiche est exacte.</summary>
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

    // CFG-12 : retirer un CI est réservé aux gestionnaires.
    protected override bool RequiresManager(string status) => status == "Retiré";

    // CFG-11, CFG-43, CFG-44, CFG-48 : conditions communes (CiRules).
    // CFG-13 : un CI relié à un incident ou changement ouvert ne peut pas être retiré.
    protected override async Task<string?> CheckStatusAsync(ConfigurationItem e, string status)
    {
        if (CiRules.CheckStatus(e, status) is { } error) return error;
        if (OwnerChangedByThirdParty(e))
            return "Seul le propriétaire du CI (ou un membre du groupe propriétaire) ou un gestionnaire en change le propriétaire.";

        if (status == "Retiré")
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
                return $"Ce CI est relié à des enregistrements encore ouverts : {string.Join(", ", openRefs)}.";
        }

        return null;
    }

    /// <summary>
    /// CFG-11 (décision du mainteneur du 2026-12-16, #722) : la vérification (CFG-15) et le test de
    /// restauration (CAR-17) sont réservés au propriétaire ; s'il pouvait se désigner librement, un
    /// tiers les faisait en deux envois. Le propriétaire d'avant l'envoi (ou un membre du groupe
    /// propriétaire) ou un gestionnaire le change ; un CI sans propriétaire se voit désigner le sien
    /// librement, à la différence des enregistrements engagés (<c>ReassignedByThirdParty</c>).
    /// </summary>
    private bool OwnerChangedByThirdParty(ConfigurationItem e)
    {
        if (e.Id == 0 || IsManager) return false;
        var entry = Db.Entry(e);
        var (type, id) = (entry.Property(x => x.OwnerType).OriginalValue, entry.Property(x => x.OwnerId).OriginalValue);
        if (string.IsNullOrWhiteSpace(id) || User.Designates(type, id)) return false;
        return !string.Equals(id, e.OwnerId, StringComparison.OrdinalIgnoreCase) || (type ?? "User") != (e.OwnerType ?? "User");
    }

    // CFG-17, CFG-43, CFG-44 : nom par environnement, code applicatif et numéro de série uniques.
    protected override Task<string?> ConflictAsync(ConfigurationItem e) => CiRules.ConflictAsync(Db, e);

    // Recherche élargie aux identifiants : code applicatif, numéro de série, adresse IP ; accents du nom
    // ignorés des deux côtés (#937).
    protected override IQueryable<ConfigurationItem> Search(IQueryable<ConfigurationItem> q, string key) =>
        q.Where(x => EF.Functions.Unaccent(x.Title.ToLower()).Contains(EF.Functions.Unaccent(key))
                     || x.Reference.ToLower().Contains(key)
                     || (x.AppCode != null && x.AppCode.ToLower().Contains(key))
                     || (x.SerialNumber != null && x.SerialNumber.ToLower().Contains(key))
                     || (x.IpAddress != null && x.IpAddress.Contains(key)));

    protected override IQueryable<ConfigurationItem> Filter(IQueryable<ConfigurationItem> q)
    {
        var type = Request.Query["type"].ToString();
        return string.IsNullOrEmpty(type) ? q : q.Where(c => c.CiType == type);
    }

    /// <summary>
    /// CFG-39 : rapport d'inventaire — portefeuille applicatif (gouvernance, criticité, cycle) et
    /// actifs matériels (identification, garantie, fin de support CFG-47), sur mes périmètres.
    /// #959 (option A, partie 2) : lu colonne par colonne (projection), et par pages, liste par liste —
    /// <c>list</c> (<c>applications</c> ou <c>hardware</c>) avec <c>page</c> et <c>size</c> (ou <c>pageSize</c>, 25 par
    /// défaut, 200 au plus) rend une page de cette liste, son total dans <c>X-Total-Count</c>, et <c>null</c> pour
    /// l'autre. <c>q</c> (texte) et <c>only</c> (gouvernance ou criticité ; état du support ou de la garantie)
    /// filtrent les listes, comme le faisait la page. Le résumé compte toujours tout le parc visible. Sans
    /// <c>page</c>, les listes filtrées restent entières : l'export et tout appelant d'avant n'en perdent aucune ligne.
    /// </summary>
    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory([FromQuery] bool retired = false, [FromQuery] string? list = null,
        [FromQuery] string? q = null, [FromQuery] string? only = null,
        [FromQuery] int? page = null, [FromQuery] int? size = null, [FromQuery] int? pageSize = null)
    {
        var scoped = await InScopeAsync(Db.ConfigurationItems.AsNoTracking());
        if (!retired) scoped = scoped.Where(c => c.Status != "Retiré");
        var today = Clock.Today;
        var rules = await Db.Set<EndOfLifeRule>().AsNoTracking().ToListAsync();
        // Projection : les seules colonnes du rapport et du calcul de l'obsolescence, pas les attributs ni les textes.
        var apps = await scoped.Where(c => c.CiType == "Application").OrderBy(c => c.AppCode ?? c.Title).ThenBy(c => c.Id)
            .Select(a => new ConfigurationItem
            {
                Id = a.Id, Reference = a.Reference, Title = a.Title, Status = a.Status, Environment = a.Environment, AppCode = a.AppCode,
                BusinessUnit = a.BusinessUnit, BusinessOwnerId = a.BusinessOwnerId, BusinessOwnerDisplayName = a.BusinessOwnerDisplayName,
                TechnicalOwnerId = a.TechnicalOwnerId, TechnicalOwnerDisplayName = a.TechnicalOwnerDisplayName,
                OwnerDisplayName = a.OwnerDisplayName, Criticality = a.Criticality, AppLifecycle = a.AppLifecycle, RtoHours = a.RtoHours,
                RpoHours = a.RpoHours, GdprSensitive = a.GdprSensitive, Nis2Scope = a.Nis2Scope
            }).ToListAsync();
        var hardwareTypes = ConfigurationItem.HardwareTypes;
        var hardware = await scoped.Where(c => hardwareTypes.Contains(c.CiType)).OrderBy(c => c.CiType).ThenBy(c => c.Title).ThenBy(c => c.Id)
            .Select(c => new ConfigurationItem
            {
                Id = c.Id, Reference = c.Reference, Title = c.Title, CiType = c.CiType, Status = c.Status, Environment = c.Environment,
                Vendor = c.Vendor, Model = c.Model, SerialNumber = c.SerialNumber, Location = c.Location, IpAddress = c.IpAddress,
                OperatingSystem = c.OperatingSystem, PurchaseDate = c.PurchaseDate, WarrantyExpiry = c.WarrantyExpiry,
                EndOfSupport = c.EndOfSupport, OwnerDisplayName = c.OwnerDisplayName
            }).ToListAsync();
        bool Governed(ConfigurationItem a) => a.AppCode != null && a.BusinessUnit != null && a.BusinessOwnerId != null
                                              && a.TechnicalOwnerId != null && a.Criticality != null;
        var assets = hardware.Select(c => new { Ci = c, Support = Obsolescence.Of(c, rules, today), Warranty = Obsolescence.Warranty(c, today) }).ToList();
        var summary = new
        {
            Applications = apps.Count,
            Governed = apps.Count(Governed),
            Hardware = hardware.Count,
            SupportPassed = assets.Count(a => a.Support.State == Obsolescence.Passed),
            SupportNear = assets.Count(a => a.Support.State == Obsolescence.Near),
            WarrantyExpired = assets.Count(a => a.Warranty == Obsolescence.WarrantyExpired),
            MissingSerial = hardware.Count(c => ConfigurationItem.PhysicalTypes.Contains(c.CiType) && c.SerialNumber == null),
        };

        // Mêmes filtres que la page avant #959 : texte sans casse sur les colonnes affichées, puis la tuile choisie.
        static bool Match(string? text, params string?[] fields) =>
            string.IsNullOrWhiteSpace(text) || fields.Any(f => f != null && f.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase));
        var appRows = apps.Where(a => Match(q, a.Title, a.Reference, a.AppCode, a.BusinessUnit, a.BusinessOwnerDisplayName, a.TechnicalOwnerDisplayName)
                                      && (string.IsNullOrEmpty(only) || (only == "ungoverned" ? !Governed(a) : a.Criticality == only))).ToList();
        var assetRows = assets.Where(x => Match(q, x.Ci.Title, x.Ci.Reference, x.Ci.Vendor, x.Ci.Model, x.Ci.SerialNumber, x.Ci.Location,
                                              x.Ci.IpAddress, x.Ci.OperatingSystem)
                                          && (string.IsNullOrEmpty(only) || x.Support.State == only || x.Warranty == only)).ToList();
        var paged = page is not null && list is "applications" or "hardware";
        if (paged)
        {
            var take = Math.Clamp(size ?? pageSize ?? 25, 1, 200);
            var skip = (Math.Max(page!.Value, 1) - 1) * take;
            Response.Headers["X-Total-Count"] = (list == "applications" ? appRows.Count : assetRows.Count).ToString();
            appRows = list == "applications" ? appRows.Skip(skip).Take(take).ToList() : null;
            assetRows = list == "hardware" ? assetRows.Skip(skip).Take(take).ToList() : null;
        }
        return Ok(new
        {
            Summary = summary,
            Applications = appRows?.Select(a => new
            {
                a.Id, a.Reference, a.Title, a.Status, a.Environment, a.AppCode, a.BusinessUnit, a.BusinessOwnerDisplayName,
                a.TechnicalOwnerDisplayName, a.OwnerDisplayName, a.Criticality, a.AppLifecycle, a.RtoHours, a.RpoHours,
                a.GdprSensitive, a.Nis2Scope, Governed = Governed(a)
            }),
            Hardware = assetRows?.Select(x => new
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
    /// Vue d'impact transitive : en aval, ce qui est touché si ce CI tombe ;
    /// en amont, ce dont il dépend. Parcours en largeur sur tout le graphe des
    /// relations : chaque CI n'apparaît qu'une fois, à sa plus courte distance,
    /// ce qui arrête aussi le parcours en cas de cycle. S'y ajoutent les incidents et
    /// les changements ouverts reliés à ce CI, que l'utilisateur voit (MCP-05, <c>ci_impact</c>).
    /// </summary>
    [HttpGet("{id:int}/impact")]
    public async Task<IActionResult> Impact(int id)
    {
        if (!await VisibleAsync(id)) return NotFound();
        var graph = await ImpactGraph.LoadAsync(Db);
        var downstream = ImpactGraph.Traverse(id, graph.Down);
        var upstream = ImpactGraph.Traverse(id, graph.Up);
        var describe = await DescriberAsync(downstream.Concat(upstream).SelectMany(n => new[] { n.Id, n.Via }));
        // CFG-21 : les services touchés si ce CI tombe (les siens et ceux des CI en aval).
        var services = await ServicesTouchedAsync(downstream.Select(n => n.Id).Append(id));
        var (incidents, changes) = await OpenLinkedAsync(id);
        return Ok(new
        {
            Downstream = downstream.Select(describe), Upstream = upstream.Select(describe), Services = services,
            OpenIncidents = incidents, OpenChanges = changes
        });
    }

    /// <summary>MCP-05 : incidents et changements ouverts reliés à ce CI, dans les périmètres de l'utilisateur (PER-08), les plus anciens d'abord.</summary>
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
    /// CFG-20 : impact d'un enregistrement relié à des CI (un changement) — ses CI visibles,
    /// tout ce qui en dépend en aval (à la plus courte distance), et les services touchés.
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

    /// <summary>Description d'un nœud d'impact ; un CI d'un autre périmètre n'est pas décrit (PER-08).</summary>
    private async Task<Func<ImpactGraph.Node, object>> DescriberAsync(IEnumerable<int> idList)
    {
        var ids = idList.Distinct().ToList();
        var cis = await Db.ConfigurationItems.AsNoTracking().Where(c => ids.Contains(c.Id))
            .Select(c => new { c.Id, c.Reference, c.Title, c.CiType, c.Status, c.PerimeterId }).ToDictionaryAsync(c => c.Id);
        var scope = await ScopeAsync();
        string Name(int ciId, string text) => scope.Sees(cis[ciId].PerimeterId) ? text : "CI d'un autre périmètre";
        return n => new
        {
            Id = scope.Sees(cis[n.Id].PerimeterId) ? n.Id : 0,
            Reference = Name(n.Id, cis[n.Id].Reference), Title = Name(n.Id, cis[n.Id].Title), cis[n.Id].CiType, cis[n.Id].Status,
            n.Depth, n.Relation,
            Via = new { Id = scope.Sees(cis[n.Via].PerimeterId) ? n.Via : 0, Reference = Name(n.Via, cis[n.Via].Reference), Title = Name(n.Via, cis[n.Via].Title) }
        };
    }

    /// <summary>CFG-21 : services supportés par ces CI (liens CI ↔ service), du catalogue.</summary>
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

    /// <summary>CAR-06 : carte d'un CI, son amont et son aval jusqu'à la profondeur choisie (1 à 5, 2 par défaut).</summary>
    [HttpGet("{id:int}/map")]
    public async Task<IActionResult> Map(int id, [FromQuery] int? depth)
    {
        if (!await VisibleAsync(id)) return NotFound();
        var d = depth ?? 2;
        if (d is < 1 or > 5) return BadRequest(new { message = "La profondeur va de 1 à 5." });
        return Ok(await CmdbMap.OfCiAsync(Db, await ScopeAsync(), id, d));
    }

    /// <summary>CAR-07 : carte de la CMDB des périmètres de l'utilisateur, filtrée ; au-delà de 500 nœuds, le nombre seul.</summary>
    [HttpGet("map")]
    public async Task<IActionResult> CmdbMapOf([FromQuery] int? perimeter, [FromQuery] string? environment, [FromQuery] int? tier,
        [FromQuery] string? type, [FromQuery] string? criticality, [FromQuery] int? service)
    {
        if (tier is < Tiers.Infrastructure or > Tiers.Business) return BadRequest(new { message = "Le tier vaut 0, 1 ou 2." });
        var scope = await ScopeAsync();
        if (perimeter is { } p && !scope.Sees(p)) return Forbid();
        return Ok(await CmdbMap.OfCmdbAsync(Db, scope, new CmdbMapFilter(perimeter, environment, tier, type, criticality, service)));
    }

    /// <summary>CAR-14 : composants critiques des périmètres de l'utilisateur.</summary>
    [HttpGet("critical")]
    public async Task<IActionResult> Critical() => Ok(await Resilience.CriticalAsync(Db, await ScopeAsync(), Clock.Today));

    /// <summary>CAR-17 : CI de la carte d'un service, de mes périmètres, sans test de restauration réussi depuis 12 mois.</summary>
    [HttpGet("restoration-due")]
    public async Task<IActionResult> RestorationDue()
    {
        var scope = await ScopeAsync();
        return Ok((await Resilience.DueAsync(Db, Clock.Today)).Where(c => scope.Sees(c.PerimeterId))
            .Select(c => new { c.Id, c.Reference, c.Title, c.LastSuccess }));
    }

    /// <summary>
    /// CAR-15 : fiche de reconstruction d'un CI, avec sa procédure (un article de connaissance), ses derniers tests de
    /// restauration (CAR-17) et son état : complète quand la durée, la procédure et un test réussi depuis moins de 12 mois
    /// sont là.
    /// </summary>
    [HttpGet("{id:int}/reconstruction")]
    public async Task<IActionResult> Reconstruction(int id)
    {
        var e = await Db.ConfigurationItems.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        return Ok(await ReconstructionViewAsync(e));
    }

    /// <summary>CAR-15 : modifier la fiche de reconstruction, pour qui peut modifier le CI.</summary>
    [HttpPut("{id:int}/reconstruction")]
    public async Task<IActionResult> UpdateReconstruction(int id, ReconstructionDto dto)
    {
        var e = await Db.ConfigurationItems.FirstOrDefaultAsync(c => c.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        ActOn(e.PerimeterId);
        if (!CanEdit(e)) return Forbid();
        static string? Blank(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        var error = Allowed.Check("Automatisation", Blank(dto.Automation), ConfigurationItem.Automations, optional: true)
                    ?? Allowed.Check("Niveau de confiance", Blank(dto.Confidence), ConfigurationItem.Confidences, optional: true);
        if (error is not null) return BadRequest(new { message = error });
        if (dto.RebuildHours is <= 0 or > 99999) return BadRequest(new { message = "La durée de reconstruction est une durée positive, en heures." });
        if (Blank(dto.RecoverySite)?.Length > 150) return BadRequest(new { message = "Site de secours : 150 caractères au plus." });
        if (Blank(dto.AutomationTool)?.Length > 100) return BadRequest(new { message = "Outil d'automatisation : 100 caractères au plus." });
        // Une procédure déjà retenue reste, même si l'utilisateur ne la voit pas (article d'un autre périmètre) ; une nouvelle doit être visible.
        if (dto.ProcedureArticleId is { } articleId && articleId != e.ProcedureArticleId && await VisibleArticleAsync(articleId) is null)
            return BadRequest(new { message = "Procédure : aucun article de connaissance visible ne porte cet identifiant." });
        e.RebuildHours = dto.RebuildHours is { } h ? Math.Round(h, 1, MidpointRounding.AwayFromZero) : null;
        e.RecoverySite = Blank(dto.RecoverySite);
        e.ProcedureArticleId = dto.ProcedureArticleId;
        e.RebuildAutomation = Blank(dto.Automation);
        e.AutomationTool = e.RebuildAutomation is null or "Aucune" ? null : Blank(dto.AutomationTool);
        e.RebuildConfidence = Blank(dto.Confidence);
        e.UpdatedAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        return Ok(await ReconstructionViewAsync(e));
    }

    /// <summary>CAR-17 : enregistrer un test de restauration, par le propriétaire du CI ou un gestionnaire (comme CFG-15).</summary>
    [HttpPost("{id:int}/restoration-tests")]
    public async Task<IActionResult> RecordRestorationTest(int id, RestorationTestDto dto)
    {
        var e = await Db.ConfigurationItems.FirstOrDefaultAsync(c => c.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        ActOn(e.PerimeterId);
        if (!IsManager && !User.Designates(e.OwnerType, e.OwnerId)) return Forbid();
        var error = Allowed.Check("Résultat", dto.Result, RestorationTest.Results);
        if (error is not null) return BadRequest(new { message = error });
        if (dto.TestedOn is not { } testedOn) return BadRequest(new { message = "Donner la date du test." });
        var day = DateTime.SpecifyKind(testedOn.Date, DateTimeKind.Utc);
        if (day > Clock.Today) return BadRequest(new { message = "La date du test ne peut pas être dans le futur." });
        var comment = dto.Comment?.Trim() ?? "";
        if (comment.Length > 1000) return BadRequest(new { message = "Commentaire : 1 000 caractères au plus." });
        Db.RestorationTests.Add(new RestorationTest
        {
            ConfigurationItemId = e.Id, TestedOn = day, Result = dto.Result!, Comment = comment,
            RecordedBy = Me, RecordedByDisplayName = MyDisplay,
        });
        await Db.SaveChangesAsync();
        return Ok(await ReconstructionViewAsync(e));
    }

    /// <summary>Un article de connaissance visible : de mes périmètres, ou publié (PER-05) ; null sinon.</summary>
    private async Task<KnowledgeManagement.KnowledgeArticle?> VisibleArticleAsync(int articleId)
    {
        var a = await Db.KnowledgeArticles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == articleId);
        return a is not null && (a.Status == "Publié" || (await ScopeAsync()).Sees(a.PerimeterId)) ? a : null;
    }

    private async Task<object> ReconstructionViewAsync(ConfigurationItem e)
    {
        var tests = await Db.RestorationTests.AsNoTracking().Where(t => t.ConfigurationItemId == e.Id)
            .OrderByDescending(t => t.TestedOn).ThenByDescending(t => t.Id).Take(10)
            .Select(t => new { t.Id, t.TestedOn, t.Result, t.Comment, t.RecordedByDisplayName, t.RecordedAt }).ToListAsync();
        var lastSuccess = await Db.RestorationTests.AsNoTracking().Where(t => t.ConfigurationItemId == e.Id && t.Result == "Réussi")
            .OrderByDescending(t => t.TestedOn).Select(t => (DateTime?)t.TestedOn).FirstOrDefaultAsync();
        var article = e.ProcedureArticleId is { } articleId ? await Db.KnowledgeArticles.AsNoTracking().FirstOrDefaultAsync(a => a.Id == articleId) : null;
        var scope = await ScopeAsync();
        var articleVisible = article is not null && (article.Status == "Publié" || scope.Sees(article.PerimeterId));
        var recentSuccess = lastSuccess is { } s && s > Clock.Today.AddMonths(-12);
        var missing = new List<string>();
        if (e.RebuildHours is null) missing.Add("durée de reconstruction");
        if (article is null) missing.Add("procédure");
        if (!recentSuccess) missing.Add("test de restauration réussi depuis moins de 12 mois");
        ActOn(e.PerimeterId);
        // SCM-17 : durées mesurées en exercice qui s'écartent de la durée prévue, à retenir ou à écarter.
        var toReview = await Db.ExerciseSteps.AsNoTracking()
            .Where(step => step.ConfigurationItemId == e.Id && step.DurationReview == Modules.ServiceContinuityManagement.ExerciseStep.ToReview)
            .Join(Db.ContinuityExercises.AsNoTracking(), step => step.ExerciseId, exercise => exercise.Id, (step, exercise) => new
            {
                StepId = step.Id, ExerciseId = exercise.Id, ExerciseReference = exercise.Reference, step.MeasuredHours, step.PlannedHours, step.EndedAt,
            })
            .OrderByDescending(d => d.EndedAt).ToListAsync();
        return new
        {
            DurationsToReview = toReview,
            e.Id, e.Reference, Tier = Tiers.Of(e.CiType), e.RebuildHours, e.RecoverySite, e.ProcedureArticleId,
            Procedure = article is null ? null : articleVisible
                ? new { article.Id, article.Reference, article.Title, article.Status, Hidden = false }
                : new { Id = 0, Reference = "", Title = "Article d'un autre périmètre", article.Status, Hidden = true },
            Automation = e.RebuildAutomation, e.AutomationTool, Confidence = e.RebuildConfidence,
            LastSuccessfulTest = lastSuccess, Complete = missing.Count == 0, Missing = missing, Tests = tests,
            CanEdit = scope.Sees(e.PerimeterId) && CanEdit(e),
            CanRecordTest = scope.Sees(e.PerimeterId) && (IsManager || User.Designates(e.OwnerType, e.OwnerId)),
        };
    }

    /// <summary>Relie ce CI à un autre, désigné par sa référence.</summary>
    [HttpPost("{id:int}/relations")]
    public async Task<IActionResult> AddRelation(int id, CiRelationshipDto dto)
    {
        var error = Allowed.Check("Type de relation", dto.Type, CiRelationship.Types);
        if (error is not null) return BadRequest(new { message = error });
        var source = await Db.ConfigurationItems.FirstOrDefaultAsync(c => c.Id == id);
        if (source is null || !await VisibleAsync(source)) return NotFound();
        var reference = dto.TargetReference.Trim().ToUpper();
        var target = await Db.ConfigurationItems.FirstOrDefaultAsync(c => c.Reference == reference);
        // PER-08 : relier suppose de voir les deux CI.
        if (target is null || !await VisibleAsync(target)) return BadRequest(new { message = $"Aucun CI de référence « {dto.TargetReference} »." });
        if (target.Id == id) return BadRequest(new { message = "Un CI ne peut pas être relié à lui-même." });
        // CFG-14 : un CI retiré ne peut plus être relié.
        if (source.Status == "Retiré" || target.Status == "Retiré")
            return BadRequest(new { message = "Un CI retiré ne peut plus être relié." });
        if (await Db.CiRelationships.AnyAsync(r => r.SourceId == id && r.TargetId == target.Id && r.Type == dto.Type))
            return Conflict(new { message = "Cette relation existe déjà." });
        // CAR-03 : une relation de données va d'une application vers des données, qui ont au plus un propriétaire.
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
        // PER-08 : une relation vers un CI d'un autre périmètre est masquée, elle ne se retire pas.
        if (rel is null || !await VisibleAsync(rel.SourceId) || !await VisibleAsync(rel.TargetId)) return NotFound();
        Db.CiRelationships.Remove(rel);
        await Db.SaveChangesAsync();
        return NoContent();
    }
}

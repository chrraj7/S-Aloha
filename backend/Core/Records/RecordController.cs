using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Audit;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Features;
using Tafarina.Api.Core.Links;
using Tafarina.Api.Core.Notifications;
using Tafarina.Api.Core.Perimeters;
using System.Linq.Expressions;

namespace Tafarina.Api.Core.Records;

/// <summary>
/// API CRUD commune des processus : liste filtrée, détail, création avec
/// référence, modification avec contrôle des statuts, suppression (Admin).
/// Chaque module ne décrit que ce qui lui est propre (champs, statuts,
/// statuts réservés aux gestionnaires, effets d'un changement de statut).
/// </summary>
[ApiController]
[Authorize(Policy = "User")]
public abstract class RecordController<T, TDto, TView>(AppDbContext db) : ControllerBase
    where T : Record, new()
    where TDto : IRecordDto
{
    /// <summary>A2 (ADR-0016) : la réponse de l'API pour cet enregistrement — jamais l'entité EF elle-même.</summary>
    protected abstract TView View(T e);

    protected AppDbContext Db => db;
    /// <summary>ORG-12 : l'heure de l'organisation (« aujourd'hui », bornes d'un jour).</summary>
    protected Tafarina.Api.Core.Organisation.OrganisationClock Clock => HttpContext.RequestServices.GetRequiredService<Tafarina.Api.Core.Organisation.OrganisationClock>();
    protected string Me => User.Identity?.Name ?? "";
    protected string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;
    /// <summary>
    /// Gestionnaire sur le périmètre de l'enregistrement traité (PER-06) : Manager
    /// de ce périmètre, ou Admin. Hors d'une action sur un enregistrement, le rôle AD.
    /// </summary>
    protected bool IsManager => _scope is not null && _perimeter is not null
        ? _scope.ManagerOn(_perimeter.Value)
        : User.IsInRole("Manager") || User.IsInRole("Admin");

    private PerimeterScope? _scope;
    private int? _perimeter;
    /// <summary>Portée de l'utilisateur (PER-03), chargée une fois par requête.</summary>
    protected async Task<PerimeterScope> ScopeAsync() => _scope ??= await Access.GetAsync();
    protected PerimeterAccess Access => HttpContext.RequestServices.GetRequiredService<PerimeterAccess>();
    private IFeatureGate Gate => HttpContext.RequestServices.GetRequiredService<IFeatureGate>();
    /// <summary>
    /// Référentiel partagé (ADR-0014 D2) : enregistrements visibles de tous, quel que soit
    /// leur périmètre (catalogue des services, articles publiés) ; null : aucun.
    /// </summary>
    protected virtual Expression<Func<T, bool>>? SharedWithAll => null;
    /// <summary>Visible de l'utilisateur : dans ses périmètres, ou partagé (PER-05).</summary>
    protected async Task<bool> VisibleAsync(T e) =>
        (await ScopeAsync()).Sees(e.PerimeterId) || (SharedWithAll?.Compile()(e) ?? false);
    /// <summary>Pour les routes propres d'un module (impact, questionnaire…) : l'enregistrement est-il visible ?</summary>
    protected async Task<bool> VisibleAsync(int id)
    {
        var e = await db.Set<T>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return e is not null && await VisibleAsync(e);
    }
    /// <summary>Enregistrements visibles de l'utilisateur (PER-05).</summary>
    protected async Task<IQueryable<T>> InScopeAsync(IQueryable<T> q)
    {
        var scope = await ScopeAsync();
        if (scope.Global) return q;
        var ids = scope.Ids.ToList();
        // Une seule instance : chaque lecture de SharedWithAll construit une nouvelle expression.
        var shared = SharedWithAll;
        if (shared is null) return q.Where(x => ids.Contains(x.PerimeterId));
        var p = shared.Parameters[0];
        var inScope = Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [typeof(int)],
            Expression.Constant(ids), Expression.Property(p, nameof(Record.PerimeterId)));
        return q.Where(Expression.Lambda<Func<T, bool>>(Expression.OrElse(inScope, shared.Body), p));
    }
    /// <summary>Les règles de gestionnaire valent désormais sur ce périmètre (PER-06).</summary>
    protected void ActOn(int perimeterId) => _perimeter = perimeterId;

    /// <summary>Préfixe de référence (INC, CHG…).</summary>
    protected abstract string Code { get; }
    /// <summary>Type de l'enregistrement dans les liens inter-processus.</summary>
    protected abstract string LinkType { get; }
    /// <summary>Statuts admis ; le premier est le statut de création par défaut.</summary>
    protected abstract string[] Statuses { get; }
    /// <summary>Référentiel : création et modification réservées aux gestionnaires.</summary>
    protected virtual bool ManagerOnly => false;
    /// <summary>Droit de créer : par défaut, tous les rôles, ou les gestionnaires si <see cref="ManagerOnly"/>.</summary>
    protected virtual bool CanCreate() => !ManagerOnly || IsManager;
    /// <summary>
    /// Droit de modifier cet enregistrement, évalué sur les valeurs enregistrées
    /// (avant la recopie du DTO) : un projet se modifie par son chef de projet,
    /// qui n'est pas forcément gestionnaire.
    /// </summary>
    protected virtual bool CanEdit(T e) => !ManagerOnly || IsManager;

    /// <summary>Recopie les champs propres au processus : message d'erreur (400) ou null.</summary>
    protected abstract string? Apply(T e, TDto dto, bool creating);
    /// <summary>Contrôles nécessitant la base (existence d'un parent…).</summary>
    protected virtual Task<string?> ValidateAsync(T e) => Task.FromResult<string?>(null);
    /// <summary>
    /// Statut de la réponse quand <see cref="ValidateAsync"/> refuse : 400, sauf un contrôle qui n'a pas pu se faire
    /// parce qu'un service dont il dépend ne répond pas (annuaire injoignable : 503, SCM-02).
    /// </summary>
    protected int ValidationStatus { get; set; } = StatusCodes.Status400BadRequest;
    /// <summary>Statut de création : le premier statut, sauf règle propre au processus.</summary>
    protected virtual string InitialStatus(T e) => Statuses[0];
    /// <summary>
    /// Doublon interdit (ex. deux CI de même nom dans un environnement) : message
    /// d'erreur, renvoyé en 409, ou null. Vérifié à la création et à chaque modification.
    /// </summary>
    protected virtual Task<string?> ConflictAsync(T e) => Task.FromResult<string?>(null);
    /// <summary>Inventaires (CI, services) : le statut de création est choisi à la saisie.</summary>
    protected virtual bool StatusChosenAtCreation => false;
    /// <summary>
    /// Transitions permises (SOC-05), tableau § 4 de chaque pratique : pour chaque
    /// statut, les statuts accessibles. Null : transitions libres (SOC-04). Les
    /// retours décidés par l'API (StatusAfterEdit) ne passent pas par ce graphe.
    /// </summary>
    protected virtual IReadOnlyDictionary<string, string[]>? Transitions => null;

    private static readonly string[] ClosedNames = ["Clos", "Close", "Rejeté", "Rejetée", "Annulée", "Réalisée", "Abandonnée", "Retiré"];

    /// <summary>
    /// SOC-15 : statuts finaux de la pratique — sans transition sortante, ou de clôture (Clos,
    /// Rejeté, Annulée…). Un enregistrement terminé ne se modifie que par un gestionnaire ; un
    /// User le rouvre par une transition permise.
    /// </summary>
    protected virtual IReadOnlyCollection<string> FinalStatuses => Transitions is null ? []
        : Statuses.Where(s => ClosedNames.Contains(s) || Transitions.TryGetValue(s, out var next) && next.Length == 0).ToList();
    /// <summary>Statuts que seul un gestionnaire peut poser (autoriser, approuver, publier…).</summary>
    protected virtual bool RequiresManager(string status) => false;
    /// <summary>
    /// Variante selon le statut d'origine (réactiver un article archivé est une décision
    /// de gestionnaire, le remettre en brouillon après une retouche ne l'est pas).
    /// </summary>
    protected virtual bool RequiresManager(string from, string to) => RequiresManager(to);
    /// <summary>
    /// Refus (403) d'une transition que la pratique interdit à cette personne, même gestionnaire :
    /// une séparation des tâches (PRJ-08, le chef de projet ne valide pas son propre projet).
    /// </summary>
    protected virtual string? DecisionRefusal(T e, string from, string to) => null;
    /// <summary>
    /// Conditions du statut <paramref name="status"/> (résolution renseignée,
    /// autorisation obtenue…) : message d'erreur (400) ou null. Vérifiées à
    /// l'entrée dans le statut ET à chaque modification ultérieure : vider la
    /// résolution d'un incident résolu est refusé comme le serait sa résolution
    /// sans description. <c>e.Status</c> est encore le statut actuel.
    /// </summary>
    protected virtual string? CheckStatus(T e, string status) => null;
    /// <summary>
    /// Variante de <see cref="CheckStatus"/> pour les conditions qui
    /// interrogent la base (toutes les exigences d'une évaluation répondues…).
    /// </summary>
    protected virtual Task<string?> CheckStatusAsync(T e, string status) => Task.FromResult(CheckStatus(e, status));
    /// <summary>
    /// Statut auquel une modification faite par un non-gestionnaire ramène
    /// l'enregistrement, ou null : un article publié retouché repasse en
    /// brouillon, un changement autorisé modifié redemande une autorisation.
    /// Appelé avant la recopie du DTO : <c>e</c> porte encore les valeurs
    /// enregistrées. La modification d'un gestionnaire vaut validation, sauf ce que
    /// <see cref="StatusAfterManagerEditAsync"/> décide.
    /// </summary>
    protected virtual string? StatusAfterEdit(T e, TDto dto) => null;
    /// <summary>
    /// Variante pour un gestionnaire : les cas où sa modification ne vaut pas validation
    /// (changement renvoyé au CAB, demandeur qui réécrit son propre changement…). Appelée,
    /// comme <see cref="StatusAfterEdit"/>, avant la recopie du DTO.
    /// </summary>
    protected virtual Task<string?> StatusAfterManagerEditAsync(T e, TDto dto) => Task.FromResult<string?>(null);
    /// <summary>
    /// Statut auquel la modification ramène l'enregistrement, décidé après la recopie du DTO et
    /// <see cref="ValidateAsync"/>, sur les valeurs normalisées (service résolu, valeurs reprises
    /// d'un modèle), pour tout rôle ; null : rien. Ne s'applique que si les deux précédents n'ont
    /// rien décidé.
    /// </summary>
    protected virtual string? StatusAfterValidation(T e) => null;
    /// <summary>Effets d'un changement de statut (horodatages) ; <c>from</c> vide à la création.</summary>
    protected virtual void OnStatusChanged(T e, string from) { }
    /// <summary>
    /// Juste avant l'enregistrement (création et modification) : valeurs calculées
    /// qui interrogent la base (échéance SLA d'un incident, INC-21).
    /// </summary>
    protected virtual Task BeforeSaveAsync(T e, bool creating) => Task.CompletedTask;
    /// <summary>
    /// PER-07 : condition propre à la pratique pour changer de périmètre (droits déjà vérifiés),
    /// avant toute modification ; un message refuse le déplacement (400).
    /// </summary>
    protected virtual Task<string?> CheckMoveAsync(T e, int to) => Task.FromResult<string?>(null);
    /// <summary>Notifications de l'enregistrement (SOC-21), envoyées après l'enregistrement.</summary>
    protected Notifier Notify => HttpContext.RequestServices.GetRequiredService<Notifier>();
    /// <summary>
    /// Événements propres à la pratique (§ 6 de son document) : <paramref name="from"/> est le
    /// statut quitté (null s'il n'a pas changé, vide à la création). L'affectation au
    /// responsable est notifiée par le socle.
    /// </summary>
    protected virtual void OnNotify(T e, string? from, Notifier n) { }

    /// <summary>SOC-21 : affectation au nouveau responsable, puis événements de la pratique.</summary>
    private async Task NotifyAsync(T e, string? from, (string? Type, string? Id) ownerBefore)
    {
        var n = Notify;
        if (!string.IsNullOrWhiteSpace(e.OwnerId)
            && (!string.Equals(e.OwnerId, ownerBefore.Id, StringComparison.OrdinalIgnoreCase) || e.OwnerType != ownerBefore.Type))
            n.ToOwner(e, LinkType, e.OwnerType == "Group" ? "Confié à votre groupe" : "Confié à vous");
        OnNotify(e, from, n);
        await n.SaveAsync();
    }

    /// <summary>Après la création (référence attribuée, enregistré) : éléments dépendants à créer.</summary>
    protected virtual Task OnCreatedAsync(T e) => Task.CompletedTask;
    protected virtual IQueryable<T> Filter(IQueryable<T> q) => q;
    /// <summary>
    /// Filtre que la base ne sait pas calculer (état SLA d'un incident) : appliqué en mémoire, avant la
    /// pagination ; null s'il n'y en a pas pour cette requête.
    /// </summary>
    protected virtual Func<T, bool>? MemoryFilter() => null;
    // #937 : accents ignorés des deux côtés (`unaccent`, extension créée par la migration SearchUnaccent),
    // comme la recherche plein texte : « acces reseau » trouve « accès réseau ».
    protected virtual IQueryable<T> Search(IQueryable<T> q, string key) =>
        q.Where(x => EF.Functions.Unaccent(x.Title.ToLower()).Contains(EF.Functions.Unaccent(key))
                     || x.Reference.ToLower().Contains(key));
    protected virtual IQueryable<T> WithDetails(IQueryable<T> q) => q;
    /// <summary>
    /// Tri propre à la pratique (priorité, échéance) pour la clé <paramref name="key"/> du paramètre
    /// <c>sort</c> ; null : clé inconnue de la pratique. Une date absente se range après les autres,
    /// dans les deux sens.
    /// </summary>
    protected virtual IOrderedQueryable<T>? SortBy(IQueryable<T> q, string key, bool descending) => null;

    /// <summary>
    /// Ordre du registre : <c>reference</c>, <c>status</c> (dans l'ordre du cycle de vie, pas de
    /// l'alphabet) ou une clé de la pratique, puis du plus récent au plus ancien ; sans clé connue,
    /// du plus récent au plus ancien.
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

    /// <summary>Rang d'un statut dans <see cref="Statuses"/>, calculé par la base (<c>CASE</c>).</summary>
    private Expression<Func<T, int>> StatusRank()
    {
        var x = Expression.Parameter(typeof(T), "x");
        var status = Expression.Property(x, nameof(Record.Status));
        Expression rank = Expression.Constant(Statuses.Length);
        for (var i = Statuses.Length - 1; i >= 0; i--)
            rank = Expression.Condition(Expression.Equal(status, Expression.Constant(Statuses[i])), Expression.Constant(i), rank);
        return Expression.Lambda<Func<T, int>>(rank, x);
    }

    /// <summary>Lignes du registre : un module allège ici ses champs volumineux (contenu, plans).</summary>
    protected virtual async Task<IEnumerable<object>> ListItems(IQueryable<T> q) => (await q.ToListAsync()).Select(e => (object)View(e)!);

    /// <summary>
    /// Registre de la pratique. F15, constat 12 : avec <c>page</c> (et <c>size</c>, 25 par défaut, 200 au
    /// plus), une page seulement et le total dans l'en-tête <c>X-Total-Count</c> ; le corps reste un
    /// tableau. Sans <c>page</c>, au plus <see cref="RecordLimits.WithoutPage"/> lignes et le même
    /// total (SOC-11) : un client qui veut tout (serveur MCP, script) pagine.
    /// <c>sort</c> choisit l'ordre (<c>reference</c>, <c>status</c>, clés de la pratique ; préfixe <c>-</c> :
    /// décroissant) ; absent ou inconnu, du plus récent au plus ancien.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? status, [FromQuery] string? q, [FromQuery] string? owner,
        [FromQuery] int? perimeter, [FromQuery] int? page, [FromQuery] int? size, [FromQuery] string? sort = null)
    {
        var query = Filter(await InScopeAsync(db.Set<T>().AsNoTracking()));
        if (perimeter is not null) query = query.Where(x => x.PerimeterId == perimeter);
        if (!string.IsNullOrEmpty(status)) query = query.Where(x => x.Status == status);
        // Insensible à la casse, comme l'annuaire (M2, M5).
        if (!string.IsNullOrWhiteSpace(q)) query = Search(query, q.Trim().ToLower());
        if (!string.IsNullOrEmpty(owner))
        {
            if (owner == "me")
            {
                // SOC-10 : « les miens » comprend ce qui est confié à l'un de mes groupes AD.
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
        // SOC-11 : sans `page`, les premières lignes jusqu'au plafond, et le total comme pour une page.
        var take = page is null ? RecordLimits.WithoutPage : Math.Clamp(size ?? 25, 1, 200);
        var skip = (Math.Max(page ?? 1, 1) - 1) * take;
        if (MemoryFilter() is { } keep)
        {
            var rows = (await ordered.ToListAsync()).Where(keep).ToList();
            Response.Headers["X-Total-Count"] = rows.Count.ToString();
            return Ok(rows.Skip(skip).Take(take).Select(e => (object)View(e)!));
        }
        Response.Headers["X-Total-Count"] = (await ordered.CountAsync()).ToString();
        return Ok(await ListItems(ordered.Skip(skip).Take(take)));
    }

    /// <summary>Graphe des transitions permises, pour proposer les seuls statuts accessibles.</summary>
    [HttpGet("transitions")]
    public IActionResult GetTransitions() => Ok(Transitions ?? StatusGraph.Free(Statuses));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TView>> Get(int id)
    {
        var e = await WithDetails(db.Set<T>().AsNoTracking()).FirstOrDefaultAsync(x => x.Id == id);
        // Hors de ses périmètres, l'enregistrement n'existe pas pour l'utilisateur (PER-05).
        if (e is null || !await VisibleAsync(e)) return NotFound();
        // #933 : la version lue, que le client renvoie en If-Match avec sa modification.
        if (await VersionAsync(id) is { } version) Response.Headers.ETag = Tag(version);
        return Ok(View(e));
    }

    /// <summary>
    /// #933 : version de la ligne, <c>xmin</c> de PostgreSQL, qui change à chaque écriture de la ligne, par
    /// quelque chemin que ce soit (aucune colonne ajoutée). <paramref name="lockRow"/> verrouille la ligne
    /// jusqu'à la fin de la transaction en cours : la version lue ne change plus avant l'enregistrement.
    /// </summary>
    private async Task<uint?> VersionAsync(int id, bool lockRow = false)
    {
        var entity = db.Model.FindEntityType(typeof(T))!;
        var table = entity.GetSchema() is { } schema ? $"\"{schema}\".\"{entity.GetTableName()}\"" : $"\"{entity.GetTableName()}\"";
        // Le nom de la table vient du modèle EF, jamais de la requête ; l'identifiant passe en paramètre.
        var sql = "SELECT xmin::text::bigint AS \"Value\" FROM " + table + " WHERE \"Id\" = {0}" + (lockRow ? " FOR UPDATE" : "");
        var rows = await db.Database.SqlQueryRaw<long>(sql, id).ToListAsync();
        return rows.Count == 0 ? null : (uint)rows[0];
    }

    private static string Tag(uint version) => $"\"{version}\"";

    /// <summary>
    /// #933 : version attendue par le client (en-tête If-Match, facultatif, décision du mainteneur du 2026-12-31) ;
    /// null sans en-tête ou avec « * ». <c>Invalid</c> : en-tête illisible.
    /// </summary>
    private (uint? Expected, bool Invalid) IfMatch()
    {
        var raw = Request.Headers.IfMatch.ToString().Trim();
        if (raw is "" or "*") return (null, false);
        if (raw.StartsWith("W/")) raw = raw[2..];
        return uint.TryParse(raw.Trim('"'), out var version) ? (version, false) : (null, true);
    }

    [HttpPost]
    public async Task<ActionResult<TView>> Create(TDto dto)
    {
        // PER-04 : périmètre obligatoire, proposé quand l'utilisateur n'en a qu'un ; on ne
        // crée que dans un périmètre où l'on est affecté.
        await ScopeAsync();
        var (perimeterId, refused, forbidden) = await Access.ChooseAsync(dto.PerimeterId);
        if (forbidden) return Forbid();
        if (refused is not null) return BadRequest(new { message = refused });
        ActOn(perimeterId!.Value);
        if (!CanCreate()) return Forbid();
        var probe = new T { PerimeterId = perimeterId.Value };
        var error = Fill(probe, dto, true) ?? await ValidateAsync(probe)
            ?? (StatusChosenAtCreation ? Allowed.Check("Statut", dto.Status, Statuses, optional: true) : null);
        if (error is not null) return StatusCode(ValidationStatus, new { message = error });
        // Les conditions du statut de création s'appliquent aussi (CI En service : propriétaire, CFG-11).
        var chosen = StatusChosenAtCreation && !string.IsNullOrEmpty(dto.Status);
        var initial = chosen ? dto.Status! : InitialStatus(probe);
        // Le statut choisi à la création n'ouvre pas ce que la transition réserve au gestionnaire
        // (CI créé d'emblée Retiré, CFG-12). Le statut initial par défaut n'est pas concerné :
        // certaines pratiques réservent toute transition (notifications réglementaires).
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
        // TRI-09 : suggestions d'une fonctionnalité optionnelle appliquées à la saisie, pour l'origine et la mesure.
        await ProposalDecisions.RecordAppliedAsync(db, Gate, LinkType, e, Request.Headers[ProposalDecisions.SuggestionsHeader], Me, MyDisplay);
        await OnCreatedAsync(e);
        await NotifyAsync(e, "", (null, null));
        return CreatedAtAction(nameof(Get), new { id = e.Id }, View(e));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TView>> Update(int id, TDto dto)
    {
        // #933 : avec If-Match, la ligne reste verrouillée jusqu'à l'enregistrement ; une version qui n'est plus
        // celle de la base est refusée (409) au lieu d'effacer la modification d'un autre. Sans l'en-tête, rien ne
        // change (client mobile, outil MCP, scripts).
        var (version, invalidVersion) = IfMatch();
        await using var transaction = version is null ? null : await db.Database.BeginTransactionAsync();
        var stored = version is null ? null : await VersionAsync(id, lockRow: true);
        var e = await db.Set<T>().FindAsync(id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        var scope = await ScopeAsync();
        // Partagé mais hors de ses périmètres (article publié d'une autre entité) : lecture seule.
        if (!scope.Sees(e.PerimeterId)) return Forbid();
        ActOn(e.PerimeterId);
        if (!CanEdit(e)) return Forbid();
        if (invalidVersion) return BadRequest(new { message = "Version invalide (en-tête If-Match)." });
        if (version is not null && stored != version)
            return Conflict(new { message = $"{e.Reference} a été modifié depuis votre lecture : rechargez la fiche, puis reprenez votre saisie." });
        // OPT-15 : cette modification applique une proposition d'une fonctionnalité optionnelle ;
        // elle passe par toutes les règles de la pratique, et le journal d'audit en garde l'origine.
        Proposal? proposal = null;
        ProposalFields.Field? proposed = null;
        if (Request.Headers.TryGetValue(ProposalDecisions.Header, out var proposalHeader))
        {
            if (!int.TryParse(proposalHeader, out var proposalId)) return BadRequest(new { message = "Proposition invalide." });
            proposal = await db.Proposals.FirstOrDefaultAsync(p => p.Id == proposalId && p.TargetType == LinkType && p.TargetId == id && p.Status == Proposal.Open);
            // RED-09 : un brouillon n'existe que pour son demandeur.
            if (proposal is null || !await Gate.IsEnabledAsync(proposal.Feature) || !ProposalDecisions.SeenBy(proposal, Me))
                return NotFound(new { message = "Proposition introuvable ou déjà décidée." });
            proposed = ProposalFields.Of(proposal.TargetType, proposal.Field);
            // Une proposition sur deux enregistrements (fusion, CMA-05) se décide par sa route propre.
            if (proposed is { Pair: true })
                return BadRequest(new { message = "Cette proposition porte sur deux enregistrements : elle se décide par sa route propre." });
            // RED-09, SCM-51 : un brouillon d'article s'accepte par la création de l'article ; un point de situation, par le
            // journal de l'opération ; un retour d'expérience, par sa route.
            if (proposed is { OwnRoute: true })
                return BadRequest(new { message = $"Ce brouillon s'accepte par sa route propre : {proposed.Route}." });
            // RED-09 : un brouillon n'est jamais périmé ; la relecture dit seulement que la fiche a changé.
            if (proposed is not { Draft: true } && e.UpdatedAt > proposal.CreatedAt)
                return Conflict(new { message = $"Proposition périmée : {e.Reference} a été modifié depuis ; elle sera recalculée." });
        }
        // Valeur du champ proposé avant la saisie : un brouillon de revue complète la description existante (RED-09).
        var current = proposed?.Read(e);
        // SOC-15 : un enregistrement terminé se modifie par un gestionnaire ; un User le rouvre.
        if (!IsManager && FinalStatuses.Contains(e.Status) && (dto.Status is null || dto.Status == e.Status))
            return StatusCode(403, new { message = $"{e.Reference} est {e.Status.ToLowerInvariant()} : seul un gestionnaire le modifie ; le rouvrir pour le reprendre, si la pratique le permet." });
        // PER-07 : changer de périmètre exige d'être gestionnaire des deux (ou Admin).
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
        if (error is not null) return StatusCode(ValidationStatus, new { message = error });
        demoted ??= StatusAfterValidation(e);
        error = await ConflictAsync(e);
        if (error is not null) return Conflict(new { message = error });

        var target = demoted ?? dto.Status ?? e.Status;
        var changing = target != e.Status;
        if (changing && demoted is null)
        {
            error = Allowed.Check("Statut", target, Statuses);
            if (error is not null) return BadRequest(new { message = error });
            var (refused, forbidden) = ForcedTransition.Apply(HttpContext,
                Transitions is null ? null : StatusGraph.Check(Transitions, e.Status, target));
            if (forbidden) return Forbid();
            if (refused is not null) return BadRequest(new { message = refused });
            if (RequiresManager(e.Status, target) && !IsManager) return Forbid();
            if (DecisionRefusal(e, e.Status, target) is { } denied) return StatusCode(403, new { message = denied });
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
            // Valeur retenue : celle proposée (acceptée), ou une autre saisie par l'utilisateur (corrigée).
            var final = proposed?.Read(e);
            var expected = proposed?.Expected?.Invoke(current, proposal.After) ?? proposal.After;
            await ProposalDecisions.DecideAsync(db, proposal, final == expected ? Proposal.Accepted : Proposal.Corrected, final, MyDisplay);
        }
        // SOC-23, PER-07 : notifications et propositions (OPT-14) se lisent sur le périmètre qu'elles ont copié ; il suit le déplacement.
        if (moveTo is not null)
        {
            await db.Notifications.Where(n => n.TargetType == LinkType && n.TargetId == id)
                .ExecuteUpdateAsync(u => u.SetProperty(n => n.PerimeterId, moveTo.Value));
            await db.Proposals.Where(p => p.TargetType == LinkType && p.TargetId == id)
                .ExecuteUpdateAsync(u => u.SetProperty(p => p.PerimeterId, moveTo.Value));
            // SCM-13, CAR-08 : une étape de plan d'exercice masque son CI selon le périmètre qu'elle en a copié.
            if (LinkType == "ci")
                await db.ExerciseSteps.Where(s => s.ConfigurationItemId == id)
                    .ExecuteUpdateAsync(u => u.SetProperty(s => s.CiPerimeterId, moveTo.Value));
        }
        await NotifyAsync(e, left, ownerBefore);
        if (await VersionAsync(id) is { } saved) Response.Headers.ETag = Tag(saved);
        if (transaction is not null) await transaction.CommitAsync();
        return Ok(View(e));
    }

    /// <summary>
    /// OPT-15 : propositions ouvertes des fonctionnalités activées sur cet enregistrement visible ;
    /// un motif ne cite que ce que l'utilisateur voit. Une proposition périmée (enregistrement modifié
    /// depuis) est signalée : elle ne s'accepte plus.
    /// </summary>
    [HttpGet("{id:int}/proposals")]
    public async Task<IActionResult> ListProposals(int id)
    {
        var e = await db.Set<T>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        var enabled = (await Gate.EnabledAsync()).ToList();
        // RED-09 : un brouillon de la rédaction assistée ne se montre qu'à son demandeur.
        var me = Me.ToLowerInvariant();
        var proposals = await db.Proposals.AsNoTracking()
            .Where(p => p.TargetType == LinkType && p.TargetId == id && p.Status == Proposal.Open && enabled.Contains(p.Feature)
                && (p.RequestedBy == null || p.RequestedBy == me))
            .OrderBy(p => p.Id).ToListAsync();
        // RED-09 : un brouillon n'est jamais périmé ; il dit si la fiche a changé depuis sa demande.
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

    /// <summary>OPT-15 : rejeter une proposition, avec le droit de modifier l'enregistrement.</summary>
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
        // RED-09 : seul le demandeur écarte son brouillon.
        if (proposal is null || !await Gate.IsEnabledAsync(proposal.Feature) || !ProposalDecisions.SeenBy(proposal, Me))
            return NotFound(new { message = "Proposition introuvable ou déjà décidée." });
        await ProposalDecisions.DecideAsync(db, proposal, Proposal.Rejected, null, MyDisplay);
        return NoContent();
    }

    /// <summary>
    /// SOC-14 : ce que la suppression emporterait — liens, commentaires, notifications et
    /// dépendants supprimés en cascade (analyses, relations, accords…) — pour la confirmation.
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
            .Prepend(new Deletion.Impact("pièces jointes", attachments))
            .Prepend(new Deletion.Impact("commentaires", comments))
            .Prepend(new Deletion.Impact("liens vers d'autres enregistrements", links))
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
        // OPT-17 : ses propositions aussi, et ses demandes de brouillon (RED-14).
        db.Proposals.RemoveRange(db.Proposals.Where(p => p.TargetType == LinkType && p.TargetId == id));
        db.AssistedDraftingRequests.RemoveRange(db.AssistedDraftingRequests.Where(r => r.TargetType == LinkType && r.TargetId == id));
        // SOC-24 : ses commentaires partent avec lui.
        db.Comments.RemoveRange(db.Comments.Where(c => c.TargetType == LinkType && c.TargetId == id));
        // SOC-25 : ses pièces jointes aussi, base puis stockage.
        var attachments = await db.Attachments.Where(a => a.TargetType == LinkType && a.TargetId == id).ToListAsync();
        db.Attachments.RemoveRange(attachments);
        // SOC-21 : ses notifications aussi (elles mèneraient à une fiche disparue).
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
    /// Réaffectation d'un enregistrement engagé (décision du 2026-11-09) : seul son responsable
    /// d'avant l'envoi (ou un membre du groupe responsable) ou un gestionnaire en change le
    /// responsable. Sans cela, un tiers se désignait d'un premier envoi, puis faisait au second
    /// la transition réservée au responsable. Sans responsable, la première désignation revient
    /// au gestionnaire (décision du 2026-11-17) : sinon le même détour restait ouvert.
    /// À appeler après <c>Fill</c>, depuis le contrôle de statut de la pratique.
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
        if (string.IsNullOrWhiteSpace(dto.Title)) return "Le titre est obligatoire.";
        var error = Allowed.Check("Type de responsable", dto.OwnerType, ["User", "Group"], optional: true);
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

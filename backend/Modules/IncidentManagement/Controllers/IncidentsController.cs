using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Audit;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Itil;
using Tafarina.Api.Core.Links;
using Tafarina.Api.Core.Records;
using Tafarina.Api.Core.Notifications;

namespace Tafarina.Api.Modules.IncidentManagement;

[Route("api/incidents")]
public class IncidentsController(AppDbContext db) : RecordController<Incident, IncidentDto, IncidentView>(db)
{
    protected override IncidentView View(Incident e) =>
        _unresolvedChildren is { Count: > 0 } left ? IncidentView.From(e) with { UnresolvedChildren = left } : IncidentView.From(e);
    protected override string Code => "INC";
    protected override string LinkType => "incident";
    protected override string[] Statuses => Incident.Statuses;
    protected override IReadOnlyDictionary<string, string[]> Transitions => Incident.Transitions;
    // INC-10 : la clôture d'un incident résolu est une décision du gestionnaire du périmètre.
    protected override bool RequiresManager(string status) => status == "Clos";

    /// <summary>F15, étape 3 : vue « Majeurs » du registre (<c>major=1</c>).</summary>
    protected override IQueryable<Incident> Filter(IQueryable<Incident> q) =>
        Request.Query["major"] == "1" ? q.Where(i => i.IsMajor) : q;

    /// <summary>Tri du registre par priorité (<c>sort=priority</c> : P1 d'abord).</summary>
    protected override IOrderedQueryable<Incident>? SortBy(IQueryable<Incident> q, string key, bool descending) =>
        key != "priority" ? null : descending ? q.OrderByDescending(i => i.Priority) : q.OrderBy(i => i.Priority);

    /// <summary>F15, étape 3 : vue « SLA en risque » (<c>sla=risque</c>) : en risque ou dépassé (INC-24).</summary>
    protected override Func<Incident, bool>? MemoryFilter()
    {
        if (Request.Query["sla"] != "risque") return null;
        var now = DateTime.UtcNow;
        return i => IncidentSla.State(i, now) is IncidentSla.AtRisk or IncidentSla.Breached;
    }

    protected override string? Apply(Incident e, IncidentDto dto, bool creating)
    {
        var error = Allowed.Check("Impact", dto.Impact, Priority.Impacts)
                    ?? Allowed.Check("Urgence", dto.Urgency, Priority.Urgencies)
                    ?? Allowed.Check("Code de résolution", dto.ResolutionCode, Incident.ResolutionCodes, optional: true)
                    ?? Allowed.Check("Motif d'attente", dto.OnHoldReason, Incident.OnHoldReasons, optional: true)
                    ?? Allowed.Check("Canal", dto.Channel, Incident.Channels, optional: true);
        if (error is not null) return error;

        // INC-13 : seul un gestionnaire déclare ou retire le caractère majeur.
        if (creating && dto.IsMajor && !IsManager)
            return "Seul un gestionnaire peut déclarer un incident majeur.";
        if (!creating && dto.IsMajor != e.IsMajor && !IsManager)
            return "Seul un gestionnaire peut déclarer ou retirer le caractère majeur d'un incident.";

        e.Impact = dto.Impact!; e.Urgency = dto.Urgency!;
        _becameMajor = dto.IsMajor && (creating || !e.IsMajor);
        e.IsMajor = dto.IsMajor;
        // INC-13 : un incident majeur a toujours priorité P1.
        e.Priority = e.IsMajor ? "P1" : Priority.Compute(e.Impact, e.Urgency);

        // INC-13 : un incident majeur a une personne pour responsable (pas un groupe),
        // désignée par un gestionnaire ; les autres champs restent modifiables par tous.
        if (e.IsMajor && e.OwnerType == "Group")
            return "Un incident majeur doit avoir un gestionnaire pour responsable (pas un groupe).";
        if (e.IsMajor && !IsManager && e.OwnerId != OriginalOwner(e, creating))
            return "Seul un gestionnaire désigne le responsable d'un incident majeur.";

        // INC-40 : tout rôle marque un incident de sécurité ; non précisé, la marque reste.
        if (dto.IsSecurity is { } security)
        {
            if (!security && e.IsSecurity && e.QualifiedAt is not null)
                return "Incident qualifié au titre des déclarations réglementaires : il reste un incident de sécurité.";
            _unmarked = !creating && !security && e.IsSecurity;
            e.IsSecurity = security;
        }
        e.Category = dto.Category ?? "";
        // La fiche n'envoie que le service du catalogue : sans lui ni libellé dans le corps, le
        // libellé hors catalogue enregistré (SLM-10) est gardé. Le libellé d'un service du
        // catalogue qu'on retire, lui, part avec lui.
        if (dto.AffectedService is not null || dto.ServiceId is not null || e.ServiceId is not null) e.AffectedService = dto.AffectedService ?? "";
        e.ServiceId = dto.ServiceId;
        e.Resolution = dto.Resolution;
        e.ResolutionCode = string.IsNullOrEmpty(dto.ResolutionCode) ? null : dto.ResolutionCode;
        e.ReopenReason = string.IsNullOrWhiteSpace(dto.ReopenReason) ? null : dto.ReopenReason.Trim();
        e.OnHoldReason = string.IsNullOrEmpty(dto.OnHoldReason) ? null : dto.OnHoldReason;
        // INC-27 : début constaté, jamais postérieur à la déclaration.
        e.OccurredAt = Dates.Utc(dto.OccurredAt);
        if (e.OccurredAt > (creating ? DateTime.UtcNow : e.CreatedAt).AddMinutes(5))
            return "Le début constaté ne peut pas être postérieur à la déclaration de l'incident.";
        // INC-23 : un changement de responsable exclut la résolution au premier contact.
        if (!creating && e.OwnerId != OriginalOwner(e, creating)) e.OwnerChanged = true;
        // INC-04, INC-05 : canal et utilisateur affecté ; INC-17 : escalade vers un autre groupe motivée.
        e.Channel = string.IsNullOrEmpty(dto.Channel) ? null : dto.Channel;
        var caller = string.IsNullOrWhiteSpace(dto.CallerId) ? null : dto.CallerId.Trim();
        (e.CallerId, e.CallerDisplayName) = (caller, caller is null ? null : dto.CallerDisplayName ?? caller);
        var reason = string.IsNullOrWhiteSpace(dto.EscalationReason) ? null : dto.EscalationReason.Trim();
        if (!creating && e.OwnerType == "Group" && e.OwnerId != OriginalOwner(e, creating))
        {
            if (reason is null || reason == Db.Entry(e).Property(x => x.EscalationReason).OriginalValue)
                return "Motiver l'escalade vers un autre groupe : le motif est tracé dans l'historique.";
        }
        e.EscalationReason = reason;
        return null;
    }

    // SLM-10, INC-20 : service du catalogue (vérifié ici, recopié avant l'écriture).
    // ADM-51 : catégorie tirée de la liste de la pratique ; SLM-10 : service du catalogue.
    protected override async Task<string?> ValidateAsync(Incident e)
    {
        var before = Db.Entry(e).State is Microsoft.EntityFrameworkCore.EntityState.Detached or Microsoft.EntityFrameworkCore.EntityState.Added ? null : Db.Entry(e).Property(x => x.Category).OriginalValue;
        var (error, value) = await Core.Itil.Category.CheckAsync(Db, "incident", e.Category, before);
        e.Category = value;
        return error ?? await ServiceCatalog.ResolveAsync(Db, e) ?? await MajorOwnerAsync(e) ?? await SecurityKeptAsync(e);
    }

    /// <summary>
    /// INC-40, INC-43 : une déclaration en cours, même créée à la main sans qualification, garde la marque « sécurité » :
    /// sans elle, l'incident se clôturait et la déclaration ne se modifiait plus.
    /// </summary>
    private async Task<string?> SecurityKeptAsync(Incident e)
    {
        if (!_unmarked) return null;
        var open = await Db.RegulatoryNotifications.AsNoTracking()
            .Where(d => d.IncidentId == e.Id && !RegulatoryNotifications.RegulatoryNotification.Done.Contains(d.Status))
            .Select(d => d.Reference).ToListAsync();
        return open.Count > 0
            ? $"Déclarations réglementaires en cours ({string.Join(", ", open)}) : l'incident reste un incident de sécurité tant qu'elles ne sont ni closes ni non requises."
            : null;
    }

    /// <summary>
    /// INC-13 : le responsable d'un incident majeur est gestionnaire du périmètre de l'incident
    /// (rôle par périmètre, PER-03 ; Admin partout). Vérifié quand il est désigné ou que
    /// l'incident devient majeur. Annuaire injoignable : la désignation passe (tracée au
    /// journal) pour ne pas bloquer la gestion d'une crise.
    /// </summary>
    private async Task<string?> MajorOwnerAsync(Incident e)
    {
        if (!e.IsMajor || e.OwnerType != "User" || string.IsNullOrWhiteSpace(e.OwnerId)) return null;
        var creating = e.Id == 0;
        var entry = Db.Entry(e);
        if (!creating && entry.Property(x => x.IsMajor).OriginalValue && OriginalOwner(e, false) == e.OwnerId) return null;
        var directory = HttpContext.RequestServices.GetRequiredService<Tafarina.Api.Core.Auth.IUserDirectory>();
        bool? manager;
        try { manager = await Tafarina.Api.Core.Perimeters.PerimeterAccess.IsManagerAsync(Db, directory, e.OwnerId, e.PerimeterId); }
        catch (Exception ex)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<IncidentsController>>()
                .LogWarning(ex, "Annuaire injoignable : rôle du responsable {Owner} de l'incident majeur non vérifié", e.OwnerId.Replace("\n", ""));
            return null;
        }
        return manager == true ? null
            : $"Le responsable d'un incident majeur doit être gestionnaire du périmètre de l'incident : {e.OwnerDisplayName ?? e.OwnerId} ne l'est pas.";
    }

    /// <summary>Responsable avant la modification (aucun à la création).</summary>
    private string? OriginalOwner(Incident e, bool creating) =>
        creating ? null : Db.Entry(e).Property(x => x.OwnerId).OriginalValue;

    protected override async Task<string?> CheckStatusAsync(Incident e, string status)
    {
        // INC-07 : l'attente est motivée (motif fermé) ; vérifié à l'entrée En attente, pour qu'un
        // incident déjà en attente avant la règle reste modifiable.
        if (status == "En attente" && e.Status != "En attente" && e.OnHoldReason is null)
            return $"Choisir le motif de l'attente : {string.Join(", ", Incident.OnHoldReasons)}.";

        // INC-13 (décision du 2026-10-26) : un majeur se déclare sans responsable, mais ne quitte
        // « Nouveau » qu'avec un gestionnaire pour responsable (vérifié à sa désignation).
        if (e.IsMajor && e.Status == "Nouveau" && status != "Nouveau" && string.IsNullOrWhiteSpace(e.OwnerId))
            return "Incident majeur : désigner un gestionnaire pour responsable avant de le sortir de « Nouveau ».";

        // INC-06 : la prise en charge suppose un responsable, utilisateur ou groupe.
        if (status == "En cours" && string.IsNullOrWhiteSpace(e.OwnerId))
            return "Désigner un responsable (utilisateur ou groupe) pour prendre l'incident en charge.";

        // INC-11 : réouverture d'un incident Résolu dans les 10 jours ouvrés, avec motif.
        if (e.Status == "Résolu" && status == "En cours")
        {
            if (e.ResolvedAt is not null && DateTime.UtcNow > Dates.AddBusinessDays(e.ResolvedAt.Value, Incident.ReopenBusinessDays))
                return $"Délai de réouverture dépassé ({Incident.ReopenBusinessDays} jours ouvrés). Créer un nouvel incident et le relier à celui-ci.";
            if (string.IsNullOrWhiteSpace(e.ReopenReason))
                return "Motiver la réouverture de l'incident.";
        }

        if (!Incident.Done.Contains(status)) return null;
        // INC-43 : un incident cyber ne se clôt qu'avec des déclarations closes ou non requises.
        if (status == "Clos" && e.IsSecurity)
        {
            var open = await Db.RegulatoryNotifications.AsNoTracking()
                .Where(d => d.IncidentId == e.Id && !RegulatoryNotifications.RegulatoryNotification.Done.Contains(d.Status))
                .Select(d => d.Reference).ToListAsync();
            if (open.Count > 0)
                return $"Déclarations réglementaires en cours ({string.Join(", ", open)}) : les clore ou les déclarer non requises avant de clore l'incident.";
        }
        if (string.IsNullOrWhiteSpace(e.Resolution))
            return "Décrire la résolution avant de résoudre ou clore l'incident.";
        // INC-15 : un incident majeur se résout relié à un problème (la revue s'y conduit).
        if (status == "Résolu" && e.Status != "Résolu" && e.IsMajor && !await ItemLinks.IsLinkedToAsync(Db, "incident", e.Id, "problem"))
            return "Incident majeur : le relier à un problème (existant, ou « Ouvrir un problème lié ») avant de le résoudre : la revue de l'incident majeur s'y conduit.";
        // INC-08 : code de résolution ; un doublon est relié à l'incident conservé.
        if (e.ResolutionCode is null)
            return $"Choisir un code de résolution : {string.Join(", ", Incident.ResolutionCodes)}.";
        if (e.ResolutionCode == "Doublon" && !await ItemLinks.IsLinkedToAsync(Db, "incident", e.Id, "incident"))
            return "Un doublon doit être relié à l'incident conservé (onglet Liens).";
        return null;
    }

    /// <summary>INC-21 : échéance recalculée à la création et quand la priorité ou le service change.</summary>
    protected override async Task BeforeSaveAsync(Incident e, bool creating)
    {
        await ServiceCatalog.ResolveAsync(Db, e);   // SLM-10, INC-20
        if (creating) e.Category = (await Core.Itil.Category.CheckAsync(Db, "incident", e.Category, null)).Value;   // ADM-51
        var entry = Db.Entry(e);
        // INC-22 : l'horloge SLA s'arrête En attente ; à la reprise, l'attente (en heures de
        // service) prolonge les échéances. Le motif ne vaut que pendant l'attente (INC-07).
        var from = creating ? null : entry.Property(x => x.Status).OriginalValue;
        var resumed = false;
        if (e.Status == "En attente" && from != "En attente") e.OnHoldSince = DateTime.UtcNow;
        else if (from == "En attente" && e.Status != "En attente")
        {
            if (e.OnHoldSince is { } since)
            {
                var held = (await IncidentSla.CalendarAsync(Db, e.ServiceId)).Between(since, DateTime.UtcNow);
                e.HeldMinutes += (int)Math.Round(held.TotalMinutes);
            }
            e.OnHoldSince = null; resumed = true;
        }
        if (e.Status != "En attente") e.OnHoldReason = null;
        if (!creating && e.Status == "Résolu" && from is not null && !Incident.Done.Contains(from)) await ResolveChildrenAsync(e);
        if (!creating && entry.Property(x => x.PerimeterId).IsModified)
        {
            // INC-16 (décision du 2026-11-10) : un enfant résolu ou clos ne se détache plus ; il suit
            // le parent déplacé, dans le même enregistrement. Chargé suivi : le journal d'audit trace
            // son changement de périmètre. Un lien hérité vers un troisième périmètre retient le parent
            // (CheckMoveAsync) : ce cas n'arrive pas ici.
            var from0 = entry.Property(x => x.PerimeterId).OriginalValue;
            var followers = await Db.Incidents.Where(c => c.ParentId == e.Id && c.PerimeterId == from0 && Incident.Done.Contains(c.Status)).ToListAsync();
            foreach (var child in followers) child.PerimeterId = e.PerimeterId;
            var children = followers.Select(c => c.Id).ToList();
            // SOC-23 : celles de l'incident lui-même suivent dans le socle ; ici, celles des enfants.
            foreach (var n in await Db.Notifications.Where(n => n.TargetType == LinkType && children.Contains(n.TargetId)).ToListAsync())
                n.PerimeterId = e.PerimeterId;
            // PER-07 : leurs propositions (OPT-14) aussi, comme celles de l'incident dans le socle.
            foreach (var p in await Db.Proposals.Where(p => p.TargetType == LinkType && children.Contains(p.TargetId)).ToListAsync())
                p.PerimeterId = e.PerimeterId;
            // PER-07, DRG-01 : la lecture des déclarations filtre sur le périmètre copié dans chacune ;
            // il suit l'incident déplacé (et ses enfants terminés), dans le même enregistrement.
            var declarations = await Db.RegulatoryNotifications.Where(d => d.IncidentId == e.Id || children.Contains(d.IncidentId)).ToListAsync();
            foreach (var declaration in declarations) declaration.PerimeterId = e.PerimeterId;
            // SOC-23 : leurs notifications (création, relances DRG-13) portent aussi une copie du
            // périmètre, lue par la cloche et les courriels ; elles suivent comme celles de l'incident.
            var ids = declarations.Select(d => d.Id).ToList();
            foreach (var n in await Db.Notifications.Where(n => n.TargetType == "notification" && ids.Contains(n.TargetId)).ToListAsync())
                n.PerimeterId = e.PerimeterId;
            // TRI-11 : une panne probable ne regroupe jamais deux périmètres. L'API la garde même conteneur
            // arrêté (TRI-07) : l'incident déplacé et ses enfants qui le suivent la quittent ici, et elle se
            // ferme sous deux incidents ouverts, comme sur un signalement.
            var leaving = children.Append(e.Id).ToList();
            var outages = await Db.ProbableOutages.Include(o => o.Members)
                .Where(o => o.ClosedAt == null && o.PerimeterId != e.PerimeterId && o.Members.Any(m => leaving.Contains(m.IncidentId))).ToListAsync();
            foreach (var outage in outages)
            {
                outage.Members.RemoveAll(m => leaving.Contains(m.IncidentId));
                var rest = outage.Members.Select(m => m.IncidentId).ToList();
                if (await Db.Incidents.CountAsync(i => rest.Contains(i.Id) && InternalOutagesController.Open.Contains(i.Status)) < ProbableOutage.MinMembers)
                    outage.ClosedAt = DateTime.UtcNow;
                outage.UpdatedAt = DateTime.UtcNow;
            }
        }
        if (creating || resumed || entry.Property(x => x.Priority).IsModified || entry.Property(x => x.AffectedService).IsModified
            || entry.Property(x => x.ServiceId).IsModified || e.ResolutionDueAt is null)
        {
            e.ResolutionDueAt = await IncidentSla.DueAsync(Db, e);
            e.ResponseDueAt = await IncidentSla.ResponseDueAsync(Db, e);
        }
    }

    /// <summary>
    /// INC-16 : résoudre le parent résout ses enfants ouverts avec la même résolution et le même
    /// code ; l'attente d'un enfant prend fin (son temps compte comme à une reprise, INC-22).
    /// Le journal d'audit trace chaque enfant ; déclarant et utilisateur affecté sont notifiés.
    /// Un enfant majeur sans problème relié reste ouvert (INC-15 sans exception, décision du
    /// 2026-10-26) ; la réponse le liste avec la raison. De même, un parent résolu en *Doublon*
    /// laisse ses enfants ouverts : un doublon est relié à l'incident conservé (INC-08), ce que
    /// la cascade ne sait pas faire (décision du 2026-11-09, #245).
    /// Seuls les enfants du périmètre du parent suivent : le rattachement exige le même
    /// périmètre, mais un changement de périmètre (PER-07) conserve le lien (PER-05, PER-06).
    /// </summary>
    private async Task ResolveChildrenAsync(Incident parent)
    {
        var now = DateTime.UtcNow;
        foreach (var child in await Db.Incidents.Where(c => c.ParentId == parent.Id && c.PerimeterId == parent.PerimeterId
                     && !Incident.Done.Contains(c.Status)).ToListAsync())
        {
            if (parent.ResolutionCode == "Doublon")
            {
                _unresolvedChildren.Add(new(child.Reference, "Parent résolu en doublon (INC-08) : relier l'enfant à l'incident conservé, puis le résoudre, ou le détacher."));
                continue;
            }
            if (child.IsMajor && !await ItemLinks.IsLinkedToAsync(Db, "incident", child.Id, "problem"))
            {
                _unresolvedChildren.Add(new(child.Reference, "Incident majeur sans problème relié (INC-15) : le relier à un problème, puis le résoudre."));
                continue;
            }
            // INC-13 : la cascade ne sort pas de « Nouveau » un majeur sans responsable.
            if (child.IsMajor && child.Status == "Nouveau" && string.IsNullOrWhiteSpace(child.OwnerId))
            {
                _unresolvedChildren.Add(new(child.Reference, "Incident majeur sans responsable (INC-13) : désigner un gestionnaire pour responsable, puis le résoudre."));
                continue;
            }
            if (child.Status == "En attente" && child.OnHoldSince is { } since)
            {
                // INC-22 : l'attente prend fin comme à une reprise, et prolonge les échéances d'autant.
                child.HeldMinutes += (int)Math.Round((await IncidentSla.CalendarAsync(Db, child.ServiceId)).Between(since, now).TotalMinutes);
                child.ResolutionDueAt = await IncidentSla.DueAsync(Db, child);
                child.ResponseDueAt = await IncidentSla.ResponseDueAsync(Db, child);
            }
            var from = child.Status;
            (child.Status, child.Resolution, child.ResolutionCode) = ("Résolu", parent.Resolution, parent.ResolutionCode);
            (child.OnHoldSince, child.OnHoldReason, child.UpdatedAt) = (null, null, now);
            OnStatusChanged(child, from);
            Notify.ToCreator(child, LinkType, "Incident résolu");
            Notify.ToUser(child, LinkType, child.CallerId, "Incident résolu");
        }
    }

    private bool _becameMajor;
    /// <summary>La marque « sécurité » est retirée par cette écriture (INC-40).</summary>
    private bool _unmarked;

    /// <summary>INC-16 : enfants que la résolution du parent a laissés ouverts.</summary>
    private readonly List<UnresolvedChildView> _unresolvedChildren = [];

    // INC-25 : incident majeur déclaré → gestionnaires ; résolution → déclarant.
    protected override void OnNotify(Incident e, string? from, Notifier n)
    {
        if (_becameMajor) n.ToManagers(e, LinkType, "Incident majeur déclaré");
        // INC-05 : l'utilisateur affecté reçoit les notifications publiques, comme le déclarant.
        if (from is not null && e.Status == "Résolu") { n.ToCreator(e, LinkType, "Incident résolu"); n.ToUser(e, LinkType, e.CallerId, "Incident résolu"); }
    }

    protected override void OnStatusChanged(Incident e, string from)
    {
        // INC-23 : fixé à la première résolution ; une réouverture l'annule.
        if (Incident.Done.Contains(e.Status) && !Incident.Done.Contains(from))
            e.FirstContactResolution = e.FirstContactResolution ?? (e.FirstResponseAt is null && !e.OwnerChanged && e.ReopenCount == 0);
        if (from == "Résolu" && e.Status == "En cours") e.FirstContactResolution = false;
        // INC-11 : réouverture d'un incident résolu incrémente ReopenCount ; le motif
        // est effacé à la résolution suivante (l'historique le garde), pour qu'une
        // nouvelle réouverture en exige un nouveau.
        if (from == "Résolu" && e.Status == "En cours")
            e.ReopenCount++;
        if (e.Status == "Résolu") e.ReopenReason = null;

        // Rouvert, un incident n'est plus résolu : ses dates sont effacées
        // pour ne pas fausser le MTTR (même règle que les problèmes, M4).
        e.ResolvedAt = Incident.Done.Contains(e.Status) ? e.ResolvedAt ?? DateTime.UtcNow : null;
        // Première prise en charge : posée une fois, jamais effacée (délai de prise en charge, INC-21).
        if (e.Status == "En cours") e.FirstResponseAt ??= DateTime.UtcNow;
        e.ClosedAt = e.Status == "Clos" ? DateTime.UtcNow : null;
    }

    /// <summary>INC-16 : parent et enfants d'un incident (enfants visibles seulement).</summary>
    /// <summary>
    /// TRI-07 : la panne probable de cet incident, pour le bandeau de sa fiche : nombre d'incidents ouverts du
    /// groupe, depuis quand, ce qui les lie, ceux que l'utilisateur voit, le parent proposé (le plus ancien, ou
    /// son parent s'il en a un, INC-16) et si l'utilisateur peut le déclarer majeur (gestionnaire, INC-13).
    /// Le tri coupé, la route n'existe pas (OPT-04) ; un incident invisible répond 404.
    /// </summary>
    [HttpGet("{id:int}/triage")]
    [Core.Features.RequiresFeature(Core.Features.FeatureCatalog.AssistedTriage)]
    public async Task<IActionResult> Triage(int id)
    {
        var e = await Db.Incidents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        ActOn(e.PerimeterId);
        var outage = await Db.ProbableOutages.AsNoTracking().Include(o => o.Members)
            .Where(o => o.ClosedAt == null && o.Members.Any(m => m.IncidentId == id)).OrderBy(o => o.Id).FirstOrDefaultAsync();
        var ids = outage?.Members.Select(m => m.IncidentId).ToList() ?? [];
        var members = await Db.Incidents.AsNoTracking().Where(i => ids.Contains(i.Id) && InternalOutagesController.Open.Contains(i.Status))
            .OrderBy(i => i.CreatedAt).ThenBy(i => i.Id)
            .Select(i => new { i.Id, i.Reference, i.Title, i.Status, i.CreatedAt, i.ParentId, i.PerimeterId }).ToListAsync();
        if (outage is null || members.Count < ProbableOutage.MinMembers) return Ok(new { Outage = (object?)null });

        var scope = await ScopeAsync();
        var parentId = members[0].ParentId ?? members[0].Id;
        var parent = await Db.Incidents.AsNoTracking().Where(i => i.Id == parentId)
            .Select(i => new { i.Id, i.Reference, i.Title, i.IsMajor, i.PerimeterId }).FirstOrDefaultAsync();
        var service = outage.ServiceId is { } serviceId
            ? await Db.Services.AsNoTracking().Where(s => s.Id == serviceId).Select(s => new { s.Id, s.Reference, s.Title }).FirstOrDefaultAsync()
            : null;
        return Ok(new
        {
            Outage = new
            {
                outage.Id, Since = members[0].CreatedAt, Count = members.Count, outage.Basis, Service = service, outage.Reasons,
                Members = members.Where(m => scope.Sees(m.PerimeterId)).Select(m => new { m.Id, m.Reference, m.Title, m.Status, m.ParentId }).ToList(),
                Parent = parent is not null && scope.Sees(parent.PerimeterId) ? new { parent.Id, parent.Reference, parent.Title, parent.IsMajor } : null,
                CanDeclareMajor = IsManager && parent is { IsMajor: false },
            },
        });
    }

    [HttpGet("{id:int}/family")]
    public async Task<IActionResult> Family(int id)
    {
        var e = await Db.Incidents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        IncidentRelative Of(Incident i) => new(i.Id, i.Reference, i.Title, i.Status, i.Priority);
        var parent = e.ParentId is int pid ? await Db.Incidents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == pid) : null;
        var children = new List<IncidentRelative>();
        foreach (var c in await Db.Incidents.AsNoTracking().Where(x => x.ParentId == id).OrderBy(x => x.CreatedAt).ToListAsync())
            if (await VisibleAsync(c)) children.Add(Of(c));
        return Ok(new { Parent = parent is not null && await VisibleAsync(parent) ? Of(parent) : null, Children = children });
    }

    /// <summary>
    /// PER-07, INC-16 (décisions du mainteneur du 2026-11-04, du 2026-11-09 et du 2026-11-10) : un
    /// enfant ne quitte pas le périmètre de son parent, ni un parent celui de ses enfants ouverts ;
    /// on détache d'abord (un enfant rattaché ne se déplace pas seul). Un enfant résolu ou clos ne
    /// se détache plus : il ne retient pas le parent, il le suit (<see cref="BeforeSaveAsync"/>) ;
    /// celui d'un troisième périmètre (lien hérité) le retient (décision du 2026-11-18).
    /// </summary>
    protected override async Task<string?> CheckMoveAsync(Incident e, int to)
    {
        if (e.ParentId is int pid)
        {
            var parent = await Db.Incidents.AsNoTracking().Where(x => x.Id == pid).Select(x => new { x.Reference, x.PerimeterId }).FirstOrDefaultAsync();
            if (parent is not null && parent.PerimeterId != to)
                return $"Rattaché à {parent.Reference}, d'un autre périmètre : détacher d'abord l'incident de son parent pour le déplacer.";
        }
        // Le nombre seul : les références des enfants d'un autre périmètre ne sont pas forcément visibles (PER-05).
        var children = await Db.Incidents.CountAsync(x => x.ParentId == e.Id && x.PerimeterId != to && !Incident.Done.Contains(x.Status));
        if (children > 0)
            return $"{e.Reference} a {children} incident(s) enfant(s) ouvert(s) qui resteraient dans un autre périmètre : les détacher d'abord pour déplacer le parent (les enfants résolus ou clos le suivent).";
        // Décision du mainteneur du 2026-11-18 (PR #308) : un enfant terminé d'un troisième périmètre
        // (lien hérité d'avant PER-07) ne se détache plus et ne suit pas ; il retient le parent, comme avant.
        var legacy = await Db.Incidents.CountAsync(x => x.ParentId == e.Id && x.PerimeterId != to && x.PerimeterId != e.PerimeterId);
        return legacy == 0 ? null
            : $"{e.Reference} a {legacy} incident(s) enfant(s) résolu(s) ou clos d'un autre périmètre, rattaché(s) avant la règle PER-07 : le parent ne peut pas changer de périmètre.";
    }

    /// <summary>
    /// INC-16 : rattacher un incident à un parent (même panne), par sa référence, ou l'en détacher.
    /// Un seul niveau : le parent n'a pas de parent, l'enfant n'a pas d'enfants ; même périmètre ;
    /// ni soi-même ni un parent résolu ou clos (#940 : la cascade ne joue qu'à la résolution du parent,
    /// un enfant rattaché après elle ne serait jamais résolu par lui) ; un incident résolu ou clos ne
    /// change plus de parent.
    /// </summary>
    [HttpPut("{id:int}/parent")]
    public async Task<IActionResult> SetParent(int id, IncidentParentDto dto)
    {
        var e = await Db.Incidents.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        await ScopeAsync();
        ActOn(e.PerimeterId);
        if (Incident.Done.Contains(e.Status)) return BadRequest(new { message = "Incident résolu ou clos : son rattachement ne change plus." });
        var before = e.ParentId;
        var reference = dto.ParentReference?.Trim();
        string? now = null;
        if (string.IsNullOrEmpty(reference)) e.ParentId = null;
        else
        {
            var parent = await Db.Incidents.FirstOrDefaultAsync(x => x.Reference.ToLower() == reference.ToLower());
            var error = parent is null || !await VisibleAsync(parent) ? (string?)$"Incident {reference} introuvable."
                : parent.Id == e.Id ? "Un incident ne peut pas être son propre parent."
                : parent.PerimeterId != e.PerimeterId ? "Le parent doit être dans le même périmètre que l'incident."
                : Incident.Done.Contains(parent.Status) ? "Le parent est résolu ou clos : rattacher à un incident ouvert."
                : parent.ParentId is not null ? $"{parent.Reference} est lui-même rattaché à un parent : rattacher à ce dernier."
                : await Db.Incidents.AnyAsync(x => x.ParentId == e.Id) ? "Cet incident a des enfants : il ne peut pas être rattaché à un parent."
                : null;
            if (error is not null) return BadRequest(new { message = error });
            e.ParentId = parent!.Id;
            now = parent.Reference;
        }
        // SOC-20 : l'audit automatique ignore les identifiants ; le rattachement se trace ici, par les références (RED-05 y lit sa date).
        if (e.ParentId != before)
            Db.AuditEntries.Add(new AuditEntry
            {
                EntityType = "incident", EntityId = e.Id, Reference = e.Reference, Action = AuditEntry.Modification, Field = Incident.ParentField,
                OldValue = before is int old ? await Db.Incidents.Where(x => x.Id == old).Select(x => x.Reference).FirstOrDefaultAsync() : null,
                NewValue = now, Author = Me, AuthorDisplayName = MyDisplay, Origin = AuditOrigin.Current,
            });
        e.UpdatedAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        return Ok(View(e));
    }

    /// <summary>
    /// INC-41, INC-42 : qualification réglementaire d'un incident cyber par un gestionnaire.
    /// Chaque régime retenu (NIS 2 si important, RGPD si violation de données) reçoit une
    /// déclaration À déclarer reliée à l'incident ; « non » sur un régime exige un motif.
    /// INC-44 : un incident important au sens NIS 2 est proposé comme incident majeur.
    /// </summary>
    [HttpPost("{id:int}/qualification")]
    public async Task<IActionResult> Qualify(int id, IncidentQualificationDto dto)
    {
        var e = await Db.Incidents.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        await ScopeAsync();
        ActOn(e.PerimeterId);
        if (!IsManager) return Forbid();
        if (!e.IsSecurity) return BadRequest(new { message = "Marquer d'abord l'incident comme incident de sécurité (cyber)." });
        if (!dto.Nis2Important && string.IsNullOrWhiteSpace(dto.Nis2Reason))
            return BadRequest(new { message = "Motiver pourquoi l'incident n'est pas important au sens de NIS 2." });
        if (!dto.PersonalDataBreach && string.IsNullOrWhiteSpace(dto.PersonalDataBreachReason))
            return BadRequest(new { message = "Motiver pourquoi l'incident n'est pas une violation de données à caractère personnel." });
        var awareAt = Dates.Utc(dto.AwareAt) ?? e.CreatedAt;
        if (awareAt > DateTime.UtcNow.AddMinutes(5)) return BadRequest(new { message = "La prise de connaissance ne peut pas être dans le futur." });

        (e.Nis2Important, e.Nis2Reason) = (dto.Nis2Important, dto.Nis2Reason?.Trim());
        (e.PersonalDataBreach, e.PersonalDataBreachReason) = (dto.PersonalDataBreach, dto.PersonalDataBreachReason?.Trim());
        (e.QualifiedAt, e.QualifiedBy) = (DateTime.UtcNow, MyDisplay);
        await Db.SaveChangesAsync();

        var regimes = new List<string>();
        if (dto.Nis2Important) regimes.Add(RegulatoryNotifications.RegulatoryNotification.Nis2);
        if (dto.PersonalDataBreach) regimes.Add(RegulatoryNotifications.RegulatoryNotification.Gdpr);
        var existing = await Db.RegulatoryNotifications.Where(d => d.IncidentId == id).Select(d => d.Regime).ToListAsync();
        var created = new List<string>();
        foreach (var regime in regimes.Except(existing))
        {
            var declaration = await References.CreateAsync(Db, "DRG", () =>
            {
                var d = new RegulatoryNotifications.RegulatoryNotification
                {
                    PerimeterId = e.PerimeterId, IncidentId = id, Regime = regime,
                    Authority = RegulatoryNotifications.RegulatoryNotification.AuthorityOf(regime), AwareAt = awareAt,
                    Title = $"{regime} — {e.Reference} {e.Title}", Status = RegulatoryNotifications.RegulatoryNotification.ToDeclare,
                    OwnerType = "User", OwnerId = Me, OwnerDisplayName = MyDisplay, CreatedBy = Me, CreatedByDisplayName = MyDisplay
                };
                d.ComputeDueDates();
                return d;
            });
            Db.ItemLinks.Add(new ItemLink { FromType = "notification", FromId = declaration.Id, ToType = "incident", ToId = id, CreatedBy = Me });
            Notify.ToManagers(declaration, "notification", "Déclaration réglementaire créée");   // DRG-13
            created.Add(declaration.Reference);
        }
        await Db.SaveChangesAsync();
        await Notify.SaveAsync();
        // #932 : requalifiée « non », une déclaration À déclarer sans envoi est proposée « Non requise »,
        // jamais passée d'office : le gestionnaire la décide et la motive sur la déclaration (DRG-04).
        var notRetained = RegulatoryNotifications.RegulatoryNotification.Regimes.Except(regimes).ToList();
        var proposeNotRequired = await Db.RegulatoryNotifications.AsNoTracking()
            .Where(d => d.IncidentId == id && notRetained.Contains(d.Regime) && d.Status == RegulatoryNotifications.RegulatoryNotification.ToDeclare
                        && d.EarlyWarningSentAt == null && d.NotificationSentAt == null && d.FinalReportSentAt == null)
            .OrderBy(d => d.Reference).Select(d => d.Reference).ToListAsync();
        return Ok(new { Incident = View(e), Created = created, ProposeMajor = dto.Nis2Important && !e.IsMajor, ProposeNotRequired = proposeNotRequired });
    }
}

/// <summary>
/// INC-10 (décision du 2026-11-24, #335) : un incident résolu sans réouverture est clos automatiquement au
/// terme de la fenêtre de réouverture d'INC-11, pour ne jamais la couper ; le déclarant et l'utilisateur
/// affecté sont prévenus. Les conditions d'une clôture manuelle tiennent : résolution décrite et codée
/// (INC-08), et, pour un incident cyber, aucune déclaration réglementaire en cours (INC-43).
/// </summary>
public static class IncidentAutoClose
{
    public static async Task<int> RunAsync(AppDbContext db, Notifier notify, DateTime now)
    {
        var due = (await db.Incidents.Where(i => i.Status == "Résolu" && i.ResolvedAt != null && i.ResolutionCode != null).ToListAsync())
            .Where(i => !string.IsNullOrWhiteSpace(i.Resolution)
                        && now > Dates.AddBusinessDays(i.ResolvedAt!.Value, Incident.ReopenBusinessDays)).ToList();
        var security = due.Where(i => i.IsSecurity).Select(i => i.Id).ToList();
        HashSet<int> declared = security.Count == 0 ? [] : (await db.RegulatoryNotifications.AsNoTracking()
                .Where(d => security.Contains(d.IncidentId) && !RegulatoryNotifications.RegulatoryNotification.Done.Contains(d.Status))
                .Select(d => d.IncidentId).ToListAsync()).ToHashSet();
        var closed = 0;
        foreach (var i in due.Where(i => !declared.Contains(i.Id)))
        {
            (i.Status, i.ClosedAt, i.UpdatedAt) = ("Clos", now, now);
            notify.ToCreator(i, "incident", "Incident clos automatiquement");
            notify.ToUser(i, "incident", i.CallerId, "Incident clos automatiquement");
            closed++;
        }
        if (closed > 0) await db.SaveChangesAsync();
        return closed;
    }
}

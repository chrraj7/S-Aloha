using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Notifications;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Registre et fiche des exercices de reprise et de crise (F20, étapes 2a et 2b : SCM-01 à SCM-04, SCM-09, SCM-12). Un exercice se crée,
/// se prépare et s'annule par un gestionnaire de son périmètre ou par son organisateur ; il se lit de qui voit son périmètre.
/// Le plan d'exécution, la réalisation et la clôture viennent avec leurs étapes.
/// </summary>
[Route("api/continuity-exercises")]
public class ContinuityExercisesController(AppDbContext db) : RecordController<ContinuityExercise, ContinuityExerciseDto, ContinuityExerciseView>(db)
{
    protected override ContinuityExerciseView View(ContinuityExercise e) => ContinuityExerciseView.From(e);
    protected override string Code => "EXE";
    protected override string LinkType => "exercise";
    protected override string[] Statuses => ContinuityExercise.Statuses;
    protected override IReadOnlyDictionary<string, string[]> Transitions => ContinuityExercise.Transitions;
    protected override IQueryable<ContinuityExercise> WithDetails(IQueryable<ContinuityExercise> q) =>
        q.Include(e => e.Participants).Include(e => e.Services).ThenInclude(s => s.Service);
    protected override async Task<IEnumerable<object>> ListItems(IQueryable<ContinuityExercise> q) =>
        (await WithDetails(q).AsSplitQuery().ToListAsync()).Select(e => (object)View(e));

    // SCM-02 : créer, c'est être gestionnaire du périmètre ; modifier, l'être ou organiser l'exercice.
    protected override bool ManagerOnly => true;
    protected override bool CanEdit(ContinuityExercise e) => IsManager || User.Designates(e.OwnerType, e.OwnerId);

    /// <summary>SCM-01 : filtres du registre — type, format, nature du scénario, année de la date prévue, service visé.</summary>
    protected override IQueryable<ContinuityExercise> Filter(IQueryable<ContinuityExercise> q)
    {
        if (Request.Query["type"].ToString() is { Length: > 0 } type) q = q.Where(e => e.Type == type);
        // « format=csv » est l'export du registre, pas un format d'exercice.
        if (Request.Query["format"].ToString() is { Length: > 0 } format && format != "csv") q = q.Where(e => e.Format == format);
        if (Request.Query["scenario"].ToString() is { Length: > 0 } scenario) q = q.Where(e => e.ScenarioKind == scenario);
        if (int.TryParse(Request.Query["year"], out var year)) q = q.Where(e => e.PlannedOn != null && e.PlannedOn.Value.Year == year);
        if (int.TryParse(Request.Query["service"], out var service)) q = q.Where(e => e.Services.Any(s => s.ServiceId == service));
        return q;
    }

    /// <summary>
    /// SCM-11 : le registre en CSV, avec les mêmes filtres que la liste (statut, périmètre, type, format, nature du scénario,
    /// année, service visé), sur les exercices que l'on voit, par date prévue.
    /// </summary>
    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? status, [FromQuery] int? perimeter)
    {
        var query = Filter(await InScopeAsync(Db.ContinuityExercises.AsNoTracking()));
        if (perimeter is not null) query = query.Where(e => e.PerimeterId == perimeter);
        if (!string.IsNullOrEmpty(status)) query = query.Where(e => e.Status == status);
        var rows = await WithDetails(query).AsSplitQuery().OrderBy(e => e.PlannedOn).ThenBy(e => e.Reference).ToListAsync();
        static string Day(DateTime? d) => d is { } day ? day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "";
        var csv = new StringBuilder().Line("Référence", "Titre", "Type", "Format", "Nature du scénario", "Statut", "Date prévue", "Réalisé le",
            "Durée (heures)", "Résultat", "Organisateur", "Services visés", "Participants");
        foreach (var e in rows)
            csv.Line(CsvExport.Cell(e.Reference), CsvExport.Cell(e.Title), CsvExport.Cell(e.Type), CsvExport.Cell(e.Format), CsvExport.Cell(e.ScenarioKind),
                CsvExport.Cell(e.Status), Day(e.PlannedOn), Day(e.PerformedOn), e.DurationHours?.ToString("0.#", CultureInfo.GetCultureInfo("fr-FR")) ?? "",
                CsvExport.Cell(e.Result), CsvExport.Cell(e.OwnerDisplayName ?? e.OwnerId),
                CsvExport.Cell(string.Join(", ", e.Services.Where(s => s.Service is not null).Select(s => s.Service!.Title).Order())),
                CsvExport.Cell(string.Join(", ", e.Participants.Select(p => p.PrincipalDisplayName).Order())));
        return File(CsvExport.Bytes(csv), CsvExport.ContentType, "tafarina-exercices.csv");
    }

    private List<int>? _services;
    private List<ExerciseParticipant>? _participants;
    /// <summary>Statut d'avant l'écriture, quand l'exercice est démarré (En cours ou Réalisé) ; null sinon.</summary>
    private string? _started;

    protected override string? Apply(ContinuityExercise e, ContinuityExerciseDto dto, bool creating)
    {
        // Tout se fige à la clôture, et un exercice annulé ne se reprend pas : un exercice à refaire est un nouvel exercice.
        if (!creating && Db.Entry(e).Property(x => x.Status).OriginalValue is "Clos" or "Annulé")
            return "Un exercice clos ou annulé ne se modifie plus.";
        var error = Allowed.Check("Type", dto.Type, ContinuityExercise.Types)
                    ?? Allowed.Check("Format", dto.Format, ContinuityExercise.Formats)
                    ?? Allowed.Check("Nature du scénario", dto.ScenarioKind, ContinuityExercise.ScenarioKinds);
        if (error is not null) return error;
        // SCM-16 : une activation réelle s'ouvre depuis un incident majeur ; ouverte, elle garde son format et n'a pas de date prévue.
        var activation = !creating && Db.Entry(e).Property(x => x.Format).OriginalValue == ContinuityExercise.RealActivation;
        if ((dto.Format == ContinuityExercise.RealActivation) != activation)
            return activation ? "Une activation réelle garde son format." : "Une activation réelle ne se planifie pas : elle s'ouvre depuis un incident majeur.";
        if (!activation && dto.PlannedOn is null) return "Donner la date prévue de l'exercice.";
        // SCM-12 : démarré, l'exercice garde ce qu'il a mis en jeu ; un autre exercice se planifie.
        var was = creating ? null : Db.Entry(e).Property(x => x.Status).OriginalValue;
        _started = was is "En cours" or "Réalisé" ? was : null;
        if (_started is not null && (dto.Type != Db.Entry(e).Property(x => x.Type).OriginalValue || dto.Format != Db.Entry(e).Property(x => x.Format).OriginalValue))
            return "Démarré, un exercice garde son type et son format : un autre exercice se planifie.";
        // SCM-02 : l'organisateur est une personne ; par défaut, qui crée l'exercice. Sans organisateur envoyé, il ne change pas.
        if (e.OwnerId is null)
        {
            var before = creating ? null : Db.Entry(e);
            (e.OwnerType, e.OwnerId, e.OwnerDisplayName) = before is null ? ("User", Me, MyDisplay)
                : (before.Property(x => x.OwnerType).OriginalValue, before.Property(x => x.OwnerId).OriginalValue,
                    before.Property(x => x.OwnerDisplayName).OriginalValue);
        }
        if (e.OwnerType != "User") return "L'organisateur d'un exercice est un utilisateur, pas un groupe.";

        (e.Type, e.Format, e.ScenarioKind) = (dto.Type!, dto.Format!, dto.ScenarioKind!);
        e.PlannedOn = dto.PlannedOn is { } planned ? DateTime.SpecifyKind(planned.Date, DateTimeKind.Utc) : null;
        e.Objectives = dto.Objectives?.Trim() ?? "";
        e.CancellationReason = string.IsNullOrWhiteSpace(dto.CancellationReason) ? null : dto.CancellationReason.Trim();

        _services = dto.ServiceIds?.Distinct().ToList();
        if (dto.Participants is { } participants)
        {
            foreach (var p in participants)
            {
                if (Allowed.Check("Type de participant", p.PrincipalType, ["User", "Group"]) is { } bad) return bad;
                if (string.IsNullOrWhiteSpace(p.PrincipalId)) return "Chaque participant est un utilisateur ou un groupe de l'annuaire.";
            }
            _participants = participants.DistinctBy(p => (p.PrincipalType, p.PrincipalId!.Trim().ToLowerInvariant())).Select(p => new ExerciseParticipant
            {
                PrincipalType = p.PrincipalType!, PrincipalId = p.PrincipalId!.Trim(),
                PrincipalDisplayName = string.IsNullOrWhiteSpace(p.PrincipalDisplayName) ? p.PrincipalId!.Trim() : p.PrincipalDisplayName.Trim(),
            }).ToList();
            if (_participants.Select(Lengths.Check).FirstOrDefault(m => m is not null) is { } tooLong) return tooLong;
        }
        return null;
    }

    private async Task<int> ServiceCountAsync(ContinuityExercise e) =>
        _services?.Count ?? (e.Id == 0 ? 0 : await Db.Set<ExerciseService>().CountAsync(s => s.ExerciseId == e.Id));
    private async Task<int> ParticipantCountAsync(ContinuityExercise e) =>
        _participants?.Count ?? (e.Id == 0 ? 0 : await Db.Set<ExerciseParticipant>().CountAsync(p => p.ExerciseId == e.Id));

    protected override async Task<string?> ValidateAsync(ContinuityExercise e)
    {
        if (_started is not null && await StartedChangeAsync(e) is { } frozen) return frozen;
        // SCM-03 : une Reprise vise au moins un service du catalogue En service ; une Crise peut n'en viser aucun.
        if (_services is { Count: > 0 } ids)
        {
            var known = await Db.Services.AsNoTracking().Where(s => ids.Contains(s.Id)).Select(s => new { s.Id, s.Reference, s.Status }).ToListAsync();
            if (known.Count != ids.Count) return "Un service visé n'existe pas au catalogue.";
            if (known.FirstOrDefault(s => s.Status != "En service") is { } off) return $"Le service {off.Reference} n'est pas En service : il ne se vise pas.";
        }
        if (e.Type == "Reprise" && await ServiceCountAsync(e) == 0) return "Une Reprise vise au moins un service du catalogue.";

        // SCM-02 : l'organisateur est gestionnaire du périmètre de l'exercice. Qui crée ou modifie l'est déjà s'il se désigne.
        // Annuaire injoignable : un exercice prévu attend son retour (503) ; une activation réelle ne bloque pas la crise,
        // la désignation passe et se trace au journal, comme le responsable d'un incident majeur (INC-13).
        if (!string.Equals(e.OwnerId, Me, StringComparison.OrdinalIgnoreCase)
            && (e.Id == 0 || !string.Equals(e.OwnerId, Db.Entry(e).Property(x => x.OwnerId).OriginalValue, StringComparison.OrdinalIgnoreCase)))
        {
            var directory = HttpContext.RequestServices.GetRequiredService<IUserDirectory>();
            bool? manager;
            try { manager = await PerimeterAccess.IsManagerAsync(Db, directory, e.OwnerId!, e.PerimeterId); }
            catch (Exception ex)
            {
                var logger = HttpContext.RequestServices.GetRequiredService<ILogger<ContinuityExercisesController>>();
                if (e.Format != ContinuityExercise.RealActivation)
                {
                    logger.LogWarning(ex, "Annuaire injoignable : organisateur {Owner} refusé, rôle non vérifié", e.OwnerId!.Replace("\n", ""));
                    ValidationStatus = StatusCodes.Status503ServiceUnavailable;
                    return "Annuaire injoignable : l'organisateur ne peut pas être vérifié pour le moment. Réessayer dans quelques minutes.";
                }
                logger.LogWarning(ex, "Annuaire injoignable : rôle de l'organisateur {Owner} non vérifié", e.OwnerId!.Replace("\n", ""));
                return null;
            }
            if (manager != true) return $"L'organisateur doit être gestionnaire du périmètre de l'exercice : {e.OwnerDisplayName ?? e.OwnerId} ne l'est pas.";
        }
        return null;
    }

    /// <summary>
    /// SCM-12 : démarré, l'exercice garde ses services visés, sauf une activation réelle En cours (SCM-16). SCM-04 : un participant
    /// dont la présence est notée ne se retire plus ; seule l'Admin la corrige, avec un motif (<c>PUT …/presences</c>).
    /// </summary>
    private async Task<string?> StartedChangeAsync(ContinuityExercise e)
    {
        var growing = _started == "En cours" && e.Format == ContinuityExercise.RealActivation;
        if (_services is not null && !growing)
        {
            var current = await Db.Set<ExerciseService>().AsNoTracking().Where(s => s.ExerciseId == e.Id).Select(s => s.ServiceId).ToListAsync();
            if (!current.ToHashSet().SetEquals(_services)) return "Démarré, un exercice garde ses services visés : son plan est figé.";
        }
        if (_participants is not null)
        {
            var noted = await Db.Set<ExerciseParticipant>().AsNoTracking().Where(p => p.ExerciseId == e.Id && p.Present != null).ToListAsync();
            if (noted.FirstOrDefault(p => !_participants.Any(w => w.PrincipalType == p.PrincipalType
                    && string.Equals(w.PrincipalId, p.PrincipalId, StringComparison.OrdinalIgnoreCase))) is { } gone)
                return $"La présence de {gone.PrincipalDisplayName} est notée : il reste participant de l'exercice.";
        }
        return null;
    }

    /// <summary>SCM-23 : exercice Préparé → participants.</summary>
    protected override void OnNotify(ContinuityExercise e, string? from, Notifier n)
    {
        if (from is null or "" || e.Status != "Préparé") return;
        if (!Db.Entry(e).Collection(x => x.Participants).IsLoaded) Db.Entry(e).Collection(x => x.Participants).Load();
        ExerciseNotifications.Participants(n, e, "Exercice préparé : vous y participez");
    }

    protected override async Task<string?> CheckStatusAsync(ContinuityExercise e, string status)
    {
        // Chacune de ces étapes a sa propre action, avec ses données : elle ne se pose pas en modifiant la fiche.
        if (e.Status != status && status is "En cours" or "Réalisé" or "Clos")
            return $"« {status} » ne se pose pas en modifiant la fiche : l'opération se démarre, sa réalisation s'enregistre et l'exercice se clôt par leurs actions.";
        if (status == "Préparé")
        {
            if (string.IsNullOrWhiteSpace(e.Description) || string.IsNullOrWhiteSpace(e.Objectives))
                return "Renseigner le scénario et les objectifs pour préparer l'exercice.";
            if (await ParticipantCountAsync(e) == 0) return "Désigner au moins un participant pour préparer l'exercice.";
            // SCM-12 : une Reprise mesurée se prépare avec son plan d'exécution.
            if (e.Measured && (e.Id == 0 || !await Db.ExerciseSteps.AnyAsync(s => s.ExerciseId == e.Id)))
                return "Dresser le plan d'exécution pour préparer une Reprise à un format mesuré.";
        }
        // SCM-09 : un exercice s'annule avec un motif.
        if (status == "Annulé" && e.CancellationReason is null) return "Donner le motif de l'annulation.";
        return null;
    }

    /// <summary>
    /// Services visés et participants : les listes envoyées remplacent celles de l'exercice. Les deux listes sont chargées,
    /// services compris : la réponse de l'écriture les porte.
    /// </summary>
    protected override async Task BeforeSaveAsync(ContinuityExercise e, bool creating)
    {
        if (!creating)
        {
            await Db.Entry(e).Collection(x => x.Services).Query().Include(s => s.Service).LoadAsync();
            await Db.Entry(e).Collection(x => x.Participants).LoadAsync();
        }
        if (_services is not null)
        {
            var before = e.Services.Select(s => s.ServiceId).ToHashSet();
            e.Services.RemoveAll(s => !_services.Contains(s.ServiceId));
            var added = _services.Where(id => e.Services.All(s => s.ServiceId != id)).ToList();
            var catalogue = await Db.Services.Where(s => added.Contains(s.Id)).ToDictionaryAsync(s => s.Id);
            e.Services.AddRange(added.Select(id => new ExerciseService { ServiceId = id, Service = catalogue[id] }));
            // SCM-12 : les services visés changent, le plan déjà dressé se redresse sur les nouvelles cartes.
            if (!creating && !before.SetEquals(_services) && await Db.ExerciseSteps.AnyAsync(s => s.ExerciseId == e.Id))
                await ExercisePlan.DressAsync(Db, e.Id, _services);
        }
        // Un format qui n'est plus mesuré n'a plus de plan.
        if (!creating && !e.Measured) Db.ExerciseSteps.RemoveRange(Db.ExerciseSteps.Where(s => s.ExerciseId == e.Id));
        if (_participants is not null)
        {
            static string Key(ExerciseParticipant p) => $"{p.PrincipalType}:{p.PrincipalId.ToLowerInvariant()}";
            var wanted = _participants.ToDictionary(Key);
            e.Participants.RemoveAll(p => !wanted.ContainsKey(Key(p)));
            e.Participants.AddRange(wanted.Where(w => e.Participants.All(p => Key(p) != w.Key)).Select(w => w.Value));
        }
        if (e.Status != "Annulé") e.CancellationReason = null;
    }
}

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Audit;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Search;
using Tafarina.Api.Modules.ServiceConfigurationManagement;
using Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace Tafarina.Api.Core.Administration;

/// <summary>Administration (SOC-26, Admin) : santé de la plateforme et journal d'audit global.</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Policy = "Admin")]
public class AdminController(AppDbContext db, LdapService directory, IDirectoryRoster roster, IEmbeddingClient embeddings, CredentialVault vault,
    Heartbeats heartbeats, IConfiguration config, IHostEnvironment env, Features.FeatureStatus features, Features.IFeatureGate gate,
    Organisation.OrganisationClock clock) : ControllerBase
{
    public const string Healthy = "OK", Degraded = "Dégradé", Down = "Hors service";
    public record Component(string Name, string State, string Message, double DurationMs);

    private static readonly DateTime StartedAt = Process.GetCurrentProcess().StartTime.ToUniversalTime();

    private static async Task<Component> CheckAsync(string name, Func<Task<(string State, string Message)>> check)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            var (state, message) = await check();
            return new Component(name, state, message, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
        catch (Exception ex)
        {
            // Le message d'une exception d'infrastructure ne contient ni secret ni chaîne de connexion
            // (Npgsql et le client LDAP les masquent) ; on n'en garde que la première ligne.
            return new Component(name, Down, ex.Message.Split('\n')[0], Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }

    /// <summary>ADM-20, ADM-21 : état des composants et version déployée.</summary>
    [HttpGet("health")]
    public async Task<IActionResult> Health()
    {
        var components = new List<Component>
        {
            await CheckAsync("Base de données", async () =>
            {
                if (!await db.Database.CanConnectAsync()) return (Down, "Connexion impossible.");
                var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
                return pending.Count == 0 ? (Healthy, "Connectée, schéma à jour.")
                    : (Degraded, $"{pending.Count} migration(s) en attente : {string.Join(", ", pending)}.");
            }),
            await CheckAsync("Annuaire", async () =>
            {
                await directory.ProbeAsync();
                return (Healthy, "Compte de service accepté.");
            }),
            // Jugé sur la requête de l'Admin elle-même : elle a suivi le même chemin que celles des utilisateurs.
            TrustedProxies.Undeclared(HttpContext) is { } proxy
                ? new Component("HTTPS et proxy", Degraded, $"Le proxy {proxy} annonce HTTPS sans être déclaré : le cookie de session est posé sans Secure. "
                    + "Déclarer son adresse (ForwardedHeaders:KnownProxies) ou son réseau (ForwardedHeaders:KnownNetworks).", 0)
                : new Component("HTTPS et proxy", Healthy, Request.IsHttps ? "Page reçue en HTTPS : cookie de session Secure."
                    : "Page reçue en HTTP : cookie de session sans Secure, pour un essai seulement.", 0),
            await CheckAsync("Embeddings (recherche sémantique)", async () =>
                !embeddings.Enabled ? (Healthy, "Non configuré : recherche par les mots seulement.")
                : await embeddings.EmbedAsync(["test"], TimeSpan.FromSeconds(5)) is not null ? (Healthy, $"Modèle {embeddings.Model} joignable.")
                : (Degraded, $"Modèle {embeddings.Model} injoignable : recherche par les mots seulement.")),
            await CheckAsync("Heure de l'organisation", () => Task.FromResult(clock.Problem is { } problem ? (Degraded, problem)
                : (Healthy, $"Fuseau {clock.ZoneId} : il est {clock.LocalNow:HH:mm} pour l'organisation."))),
            await CheckAsync("Coffre de la découverte", async () =>
                vault.Configured ? (Healthy, "Clé configurée.")
                : await db.DiscoveryCredentials.AnyAsync() ? (Down, "Clé absente alors que des identifiants sont enregistrés : ils sont illisibles.")
                : (Degraded, "Clé non configurée : aucun identifiant ne peut être enregistré.")),
            // ADM-60, ADM-61 : réglés dans la console ; l'essai de connexion est sur la page Messagerie et stockage.
            await CheckAsync("Messagerie (SMTP)", async () => await db.MailSettings.AsNoTracking().FirstOrDefaultAsync() switch
            {
                { Enabled: true, EncryptedPassword: not null } when !vault.Configured => (Down, "Clé du coffre absente : le mot de passe SMTP est illisible."),
                { Enabled: true } m when Platform.MailSender.Ready(m) => (Healthy, $"Activée : {m.Host}:{m.Port}, expéditeur {m.FromAddress}."),
                _ => (Healthy, "Non activée : notifications dans l'application seulement."),
            }),
            await CheckAsync("Stockage des pièces jointes (S3)", async () => await db.StorageSettings.AsNoTracking().FirstOrDefaultAsync() switch
            {
                { Enabled: true } s when Platform.ObjectStorage.Ready(s) && !vault.Configured => (Down, "Clé du coffre absente : la clé secrète est illisible."),
                { Enabled: true } s when Platform.ObjectStorage.Ready(s) => (Healthy, $"Activé : {s.Endpoint}, bucket {s.Bucket}."),
                _ => (Healthy, "Non activé : pas de pièces jointes."),
            }),
            // O1 : rattrapage des échéances SLA, une fois après le démarrage.
            heartbeats.Last(Modules.IncidentManagement.SlaBackfill.Task) switch
            {
                null => new Component("Rattrapage des échéances SLA", Healthy, "En cours depuis le démarrage.", 0),
                { Ok: false } b => new Component("Rattrapage des échéances SLA", Degraded, $"En échec : {b.Message}", 0),
                var b => new Component("Rattrapage des échéances SLA", Healthy, $"Fait le {b.At:dd/MM/yyyy HH:mm} UTC : {b.Message}", 0),
            },
            Background("Notifications datées", "notifications", TimeSpan.FromMinutes(3 * config.GetValue("Notifications:IntervalMinutes", 15)),
                config.GetValue("Notifications:IntervalMinutes", 15) <= 0),
            Background("Planificateur de la découverte", "discovery", TimeSpan.FromMinutes(3 * config.GetValue("Discovery:IntervalMinutes", 5)),
                config.GetValue("Discovery:IntervalMinutes", 5) <= 0),
            // SCM-32 : la tâche passe chaque heure et fige la semaine en cours si elle ne l'est pas.
            Background("Relevé de la capacité de reconstruction", Modules.ServiceContinuityManagement.CapacitySnapshotWorker.Task,
                TimeSpan.FromMinutes(3 * config.GetValue(Modules.ServiceContinuityManagement.CapacitySnapshotWorker.IntervalKey, 60)), config.GetValue(Modules.ServiceContinuityManagement.CapacitySnapshotWorker.IntervalKey, 60) <= 0),
            // #824 : un index partiel ne se voit pas à la recherche, qui répond normalement sur ce qu'il contient.
            await CheckAsync(SearchIndexName, async () => SearchIndexState(await SearchSources.CoverageAsync(db))),
            await CheckAsync("Tâches de découverte", async () =>
            {
                var failed = await db.DiscoveryJobs.AsNoTracking().Where(j => j.IsActive && j.LastStatus == DiscoveryJob.Failed)
                    .Select(j => j.Name).ToListAsync();
                return failed.Count == 0 ? (Healthy, "Aucune tâche active en échec.")
                    : (Degraded, $"En échec : {string.Join(", ", failed.Select(n => $"« {n} »"))}.");
            }),
        };
        components.AddRange(await FeatureComponentsAsync());
        var assembly = Assembly.GetExecutingAssembly();
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        var (version, commit) = informational.Split('+') is var parts ? (parts[0], parts.Length > 1 ? parts[1] : null) : ("", null);
        return Ok(new
        {
            State = components.Any(c => c.State == Down) ? Down : components.Any(c => c.State == Degraded) ? Degraded : Healthy,
            Components = components,
            Version = version, Commit = commit is { Length: > 12 } ? commit[..12] : commit,
            StartedAt, Environment = env.EnvironmentName, CheckedAt = DateTime.UtcNow,
        });
    }

    public const string SearchIndexName = "Index de recherche";

    /// <summary>
    /// ADM-20, #824 : indexés sur attendus (RAG-01). Un manque est « Dégradé » : la recherche ne trouve pas ces
    /// enregistrements, sans rien en dire. Il est passager après un enregistrement (la file le traite) ; il dure quand une
    /// indexation a été interrompue, et le démarrage suivant le reprend (RAG-03).
    /// </summary>
    public static (string State, string Message) SearchIndexState((int Expected, int Missing) coverage)
    {
        var (expected, missing) = coverage;
        var indexed = expected - missing;
        var count = $"{indexed} {(indexed > 1 ? "enregistrements indexés" : "enregistrement indexé")} sur {expected} {(expected > 1 ? "attendus" : "attendu")}";
        return missing == 0
            ? (Healthy, $"{count}.")
            : (Degraded, $"{count} : {missing} {(missing > 1 ? "introuvables" : "introuvable")} par la recherche pour le moment. "
                         + "L'indexation en tâche de fond les reprend, sinon le prochain démarrage ; Administration › Index de recherche permet de le reconstruire.");
    }

    /// <summary>
    /// OPT-05, OPT-07 : chaque conteneur configuré ou porteur d'une fonctionnalité activée, puis chaque
    /// fonctionnalité activée. Un conteneur perdu rend ses fonctionnalités « Dégradé », sans les couper.
    /// </summary>
    private async Task<List<Component>> FeatureComponentsAsync()
    {
        var enabled = await gate.EnabledAsync();
        var containers = await features.ContainersAsync();
        var list = new List<Component>();
        foreach (var (name, state) in containers)
        {
            var onIt = Features.FeatureCatalog.All.Where(f => f.Container == name && enabled.Contains(f.Key)).Select(f => f.Name).ToList();
            if (!state.Configured && onIt.Count == 0) continue;
            var label = $"Conteneur « {name} »";
            list.Add(state.Reachable && state.TokenAccepted
                ? new Component(label, Healthy, $"{state.Message} Propose : {(state.Features.Length == 0 ? "aucune fonctionnalité" : string.Join(", ", state.Features))}.", 0)
                : new Component(label, Degraded, onIt.Count == 0 ? state.Message : $"{state.Message} Suspendues : {string.Join(", ", onIt)}.", 0));
        }
        foreach (var feature in Features.FeatureCatalog.All.Where(f => enabled.Contains(f.Key)))
        {
            var label = $"Fonctionnalité : {feature.Name}";
            var container = containers[feature.Container];
            var dependencies = await features.DependenciesAsync(feature);
            var missing = dependencies.Where(d => d.Required && !d.Ok).Select(d => $"{d.Name} — {d.Message}").ToList();
            var optional = dependencies.Where(d => !d.Required && !d.Ok).Select(d => $"{d.Name} — {d.Message}").ToList();
            list.Add(!container.Declares(feature.Key)
                    ? new Component(label, Degraded, $"Activée, conteneur « {feature.Container} » indisponible : {container.Message}", 0)
                : missing.Count > 0 ? new Component(label, Degraded, $"Activée, dépendance manquante : {string.Join(" ; ", missing)}.", 0)
                : new Component(label, Healthy, optional.Count == 0 ? "Activée." : $"Activée ; {string.Join(" ; ", optional)}", 0));
        }
        return list;
    }

    /// <summary>Tâche de fond : dernier passage récent, ou désactivée par la configuration.</summary>
    private Component Background(string name, string task, TimeSpan late, bool disabled)
    {
        if (disabled) return new Component(name, Healthy, "Désactivée par la configuration.", 0);
        var beat = heartbeats.Last(task);
        if (beat is null)
            return DateTime.UtcNow - StartedAt > late
                ? new Component(name, Degraded, "Aucun passage depuis le démarrage.", 0)
                : new Component(name, Healthy, "Pas encore passée depuis le démarrage.", 0);
        var when = $"dernier passage le {beat.At:dd/MM/yyyy HH:mm} UTC";
        if (!beat.Ok) return new Component(name, Degraded, $"En échec ({when}) : {beat.Message}", 0);
        return DateTime.UtcNow - beat.At > late
            ? new Component(name, Degraded, $"En retard ({when}).", 0)
            : new Component(name, Healthy, $"À l'heure ({when}).", 0);
    }

    /// <summary>
    /// ADM-10, ADM-11 : membres des groupes AD de rôle, avec leur rôle effectif par périmètre
    /// (même calcul que les droits, PER-03), leur dernière connexion (ADM-12), et les affectations
    /// de comptes absents des groupes de rôle (« sans accès »).
    /// </summary>
    [HttpGet("users")]
    public async Task<IActionResult> Users([FromQuery] string? q, [FromQuery] string? role)
    {
        List<RosterEntry> members;
        try { members = await roster.RoleMembersAsync(); }
        catch (DirectoryUnavailableException)
        {
            // ADM-13 : pas de liste partielle.
            return StatusCode(503, new { message = "Annuaire injoignable : la liste des utilisateurs est indisponible pour le moment." });
        }
        var perimeters = await db.Perimeters.AsNoTracking().Where(p => p.DeletedAt == null).ToDictionaryAsync(p => p.Id, p => p.Name);
        var assignments = await db.PerimeterAssignments.AsNoTracking().Where(a => perimeters.Keys.Contains(a.PerimeterId)).ToListAsync();
        var logins = await db.LastLogins.AsNoTracking().ToDictionaryAsync(l => l.Username, l => l.At);
        var users = new List<object>();
        foreach (var m in members)
        {
            if (!string.IsNullOrEmpty(role) && m.Role != role) continue;
            if (!string.IsNullOrWhiteSpace(q) && !m.Username.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase)
                && !m.DisplayName.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            var key = m.Username.ToLowerInvariant();
            var groups = m.Groups.Select(g => g.ToLowerInvariant()).ToList();
            var effective = m.Role == "Admin" ? null
                : Perimeters.PerimeterAccess.RolesFromAssignments(assignments, key, groups, m.Role == "Manager" ? "Manager" : "User");
            users.Add(new
            {
                m.Username, m.DisplayName, m.Role, m.RoleGroups,
                // Admin : portée globale, jamais affecté (PER-03).
                Perimeters = effective?.Where(p => perimeters.ContainsKey(p.Key)).Select(p => new
                {
                    Id = p.Key, Name = perimeters[p.Key], Role = p.Value,
                    Via = assignments.Where(a => a.PerimeterId == p.Key && (a.PrincipalType == "User"
                            ? a.PrincipalId.ToLower() == key : groups.Contains(a.PrincipalId.ToLower())))
                        .Select(a => a.PrincipalType == "User" ? "affectation directe" : $"groupe {a.PrincipalDisplayName}").Distinct().ToList()
                }).OrderBy(p => p.Name).ToList(),
                LastLoginAt = logins.TryGetValue(key, out var at) ? at : (DateTime?)null
            });
        }
        var known = members.Select(m => m.Username.ToLowerInvariant()).ToHashSet();
        var orphans = assignments.Where(a => a.PrincipalType == "User" && !known.Contains(a.PrincipalId.ToLower()))
            .Select(a => new { a.Id, Perimeter = perimeters[a.PerimeterId], a.PrincipalId, a.PrincipalDisplayName, a.Role }).ToList();
        return Ok(new
        {
            Mapping = new[] { "Admin", "Manager", "User" }.Select(r => new { Role = r, Group = config[$"Ldap:Groups:{r}"] }),
            Users = users, WithoutAccess = orphans
        });
    }

    /// <summary>ADM-40 : doublons probables, avec ce qui serait reporté (liens, commentaires).</summary>
    [HttpGet("duplicates")]
    public async Task<IActionResult> Duplicates([FromServices] Duplicates duplicates)
    {
        var pairs = await duplicates.FindAsync();
        // Liens et commentaires comptés par pratique, pour tous les côtés à la fois (#1013) : trois requêtes par
        // pratique présente au lieu de deux par côté, soit jusqu'à 800 pour 200 paires.
        var links = new Dictionary<(string, int), int>();
        var comments = new Dictionary<(string, int), int>();
        foreach (var group in pairs.GroupBy(p => p.Type))
        {
            var type = group.Key;
            var ids = group.SelectMany(p => new[] { p.First.Id, p.Second.Id }).Distinct().ToList();
            var outgoing = await db.ItemLinks.Where(l => l.FromType == type && ids.Contains(l.FromId))
                .GroupBy(l => l.FromId).Select(g => new { Id = g.Key, Count = g.Count() }).ToListAsync();
            // Un lien d'un côté vers lui-même n'est compté qu'une fois, comme par le filtre « de ou vers » d'avant.
            var incoming = await db.ItemLinks.Where(l => l.ToType == type && ids.Contains(l.ToId) && !(l.FromType == type && l.FromId == l.ToId))
                .GroupBy(l => l.ToId).Select(g => new { Id = g.Key, Count = g.Count() }).ToListAsync();
            foreach (var c in outgoing.Concat(incoming)) links[(type, c.Id)] = links.GetValueOrDefault((type, c.Id)) + c.Count;
            foreach (var c in await db.Comments.Where(x => x.TargetType == type && ids.Contains(x.TargetId))
                .GroupBy(c => c.TargetId).Select(g => new { Id = g.Key, Count = g.Count() }).ToListAsync())
                comments[(type, c.Id)] = c.Count;
        }
        object Describe(string type, Duplicates.Side s) => new
        {
            s.Id, s.Reference, s.Title, s.Status, s.CreatedAt,
            Links = links.GetValueOrDefault((type, s.Id)),
            Comments = comments.GetValueOrDefault((type, s.Id)),
        };
        return Ok(pairs.Select(p => new { p.Type, First = Describe(p.Type, p.First), Second = Describe(p.Type, p.Second) }).ToList());
    }

    public record MergeDto(string Type, int KeepId, int RemoveId);
    public record DismissDto(string Type, int FirstId, int SecondId);

    /// <summary>ADM-41 : fusion du doublon dans l'enregistrement conservé.</summary>
    [HttpPost("duplicates/merge")]
    public async Task<IActionResult> Merge(MergeDto dto, [FromServices] Duplicates duplicates)
    {
        if (!Administration.Duplicates.Supports(dto.Type)) return BadRequest(new { message = $"Pratique non prise en charge : « {dto.Type} »." });
        var me = User.Identity?.Name ?? "";
        var result = await duplicates.MergeAsync(dto.Type, dto.KeepId, dto.RemoveId, me, User.FindFirst("displayName")?.Value ?? me);
        return result.Error is not null ? BadRequest(new { message = result.Error }) : Ok(new { result.LinksMoved, result.CommentsMoved, result.ChildrenMoved });
    }

    /// <summary>ADM-42 : « pas un doublon », la paire n'est plus proposée.</summary>
    [HttpPost("duplicates/dismiss")]
    public async Task<IActionResult> Dismiss(DismissDto dto, [FromServices] Duplicates duplicates)
    {
        if (!Administration.Duplicates.Supports(dto.Type)) return BadRequest(new { message = $"Pratique non prise en charge : « {dto.Type} »." });
        await duplicates.DismissAsync(dto.Type, dto.FirstId, dto.SecondId, User.Identity?.Name ?? "");
        return NoContent();
    }

    public record AuditQuery(string? Author, string? Type, string? Action, string? Reference, DateTime? From, DateTime? To, string? Origin = null);

    private IQueryable<AuditEntry> Filter(AuditQuery f)
    {
        // ORG-12 : des jours du calendrier, bornés à minuit heure de l'organisation.
        var last = (Records.Dates.Utc(f.To)?.Date ?? clock.Today).AddDays(1);
        var first = Records.Dates.Utc(f.From)?.Date ?? last.AddDays(-30);
        var (from, to) = (clock.StartOfDayUtc(first), clock.StartOfDayUtc(last));
        var q = db.AuditEntries.AsNoTracking().Where(a => a.At >= from && a.At < to);
        if (!string.IsNullOrWhiteSpace(f.Author))
        {
            var key = f.Author.Trim().ToLower();
            q = q.Where(a => a.Author.ToLower().Contains(key) || a.AuthorDisplayName.ToLower().Contains(key));
        }
        if (!string.IsNullOrWhiteSpace(f.Type)) q = q.Where(a => a.EntityType == f.Type);
        if (!string.IsNullOrWhiteSpace(f.Action)) q = q.Where(a => a.Action == f.Action);
        if (!string.IsNullOrWhiteSpace(f.Origin)) q = q.Where(a => a.Origin == f.Origin);   // OPT-08
        if (!string.IsNullOrWhiteSpace(f.Reference))
        {
            // Sans égard à la casse : « inc-2026 » comme « Organisation » (réglages, ORG-01).
            var key = f.Reference.Trim().ToUpper();
            q = q.Where(a => a.Reference.ToUpper().Contains(key));
        }
        return q.OrderByDescending(a => a.At).ThenByDescending(a => a.Id);
    }

    public const int PageSize = 100, ExportLimit = 10_000;

    /// <summary>ADM-30 : journal d'audit global, filtré, par pages de 100.</summary>
    [HttpGet("audit")]
    public async Task<IActionResult> Audit([FromQuery] AuditQuery f, [FromQuery] int page = 1)
    {
        var q = Filter(f);
        page = Math.Max(1, page);
        return Ok(new
        {
            Total = await q.CountAsync(), Page = page, PageSize,
            Items = await q.Skip((page - 1) * PageSize).Take(PageSize).Select(a => AuditEntryView.From(a)).ToListAsync()
        });
    }

    /// <summary>ADM-31 : export CSV des lignes filtrées (10 000 au plus), ouvert tel quel par Excel.</summary>
    [HttpGet("audit/export")]
    public async Task<IActionResult> AuditExport([FromQuery] AuditQuery f)
    {
        var rows = await Filter(f).Take(ExportLimit).ToListAsync();
        // Un texte qui commence par = + - @, tabulation ou retour chariot serait évalué comme une formule
        // par le tableur (OWASP « CSV Injection ») : l'apostrophe le garde en texte. Un nombre (« -3,5 ») reste un nombre.
        static string Cell(string? v)
        {
            if (v is null) return "";
            if (v.Length > 0 && "=+-@\t\r".Contains(v[0]) && !Regex.IsMatch(v, @"^[+-]?\d+([.,]\d+)?$")) v = "'" + v;
            return v.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
        }
        // ORG-13 : l'heure de l'organisation, dont l'en-tête nomme le fuseau.
        var csv = new StringBuilder($"Date ({clock.ZoneId});Auteur;Type;Référence;Action;Champ;Ancienne valeur;Nouvelle valeur;Motif;Origine\r\n");
        foreach (var a in rows)
            csv.Append(string.Join(';', new[]
            {
                clock.Local(a.At).ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture), Cell(a.AuthorDisplayName), a.EntityType, Cell(a.Reference), Cell(a.Action),
                Cell(a.Field), Cell(a.OldValue), Cell(a.NewValue), Cell(a.Reason), Cell(a.Origin)
            })).Append("\r\n");
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),
            "text/csv; charset=utf-8", $"tafarina-journal-{clock.Today:yyyy-MM-dd}.csv");
    }
}

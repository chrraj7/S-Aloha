using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>SCM-42 : une production du dossier de reconstruction hors ligne — le périmètre, l'instant, l'auteur. Jamais le fichier.</summary>
public class OfflineKitExport
{
    public int Id { get; set; }
    public int PerimeterId { get; set; }
    public DateTime ProducedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(100)] public string ProducedBy { get; set; } = "";
    [MaxLength(200)] public string ProducedByDisplayName { get; set; } = "";
}

public record KitCi(int Wave, string Reference, string Title, string CiType, decimal? RebuildHours, string? RecoverySite, string? Procedure, string? Owner,
    bool InCycle = false);
public record KitService(string Reference, string Title, string Criticality, int? RtoHours, int? RpoHours, string? Owner, decimal? EstimatedHours,
    IReadOnlyList<string> Cycle, IReadOnlyList<KitCi> Items);
public record KitArticle(string Reference, string Title, string Content);
public record KitPoint(string Reference, string Theme, string Title, string Description, string Origin, string State, string? Reason, string? Owner,
    IReadOnlyList<string> Articles, string? Note);

/// <summary>Le contenu du dossier : ce qui s'imprime, et ce que l'archive range en fichiers.</summary>
public record OfflineKitContent(string Perimeter, DateTime ProducedAt, string ProducedBy, string Reminder, PreparationSource Source, string PreparationHolder,
    bool NotesIncluded, IReadOnlyList<KitService> Services, IReadOnlyList<KitArticle> Procedures, IReadOnlyList<KitPoint> Points, IReadOnlyList<KitArticle> PreparationArticles);

/// <summary>Le dernier dossier d'un périmètre et son âge, en jours du calendrier ; en retard au-delà de l'âge réglé (SCM-27).</summary>
public record OfflineKitAge(DateTime? ProducedAt, string? ProducedBy, int? AgeDays, int MaxDays, bool Overdue);

public static class OfflineKit
{
    public const string Reminder = "À conserver hors du système d'information, en lieu sûr : imprimé, ou sur un support déconnecté. "
        + "Ce dossier ne contient aucun secret ; il dit où se trouve ce qu'il faut et comment s'en servir.";

    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    private static string Hours(decimal? h) => h?.ToString("0.#", Fr) ?? "";

    public static OfflineKitAge Age(OfflineKitExport? last, DateTime today, TimeZoneInfo zone, int maxDays)
    {
        int? age = last is null ? null : Math.Max(0, (int)(today - OrganisationClock.TodayIn(zone, last.ProducedAt)).TotalDays);
        return new OfflineKitAge(last?.ProducedAt, last?.ProducedByDisplayName, age, maxDays, age > maxDays);
    }

    public static async Task<OfflineKitAge> AgeAsync(AppDbContext db, int perimeterId, DateTime today, TimeZoneInfo zone)
    {
        var last = await db.OfflineKitExports.AsNoTracking().Where(x => x.PerimeterId == perimeterId).OrderByDescending(x => x.ProducedAt).FirstOrDefaultAsync();
        return Age(last, today, zone, (await ContinuitySettings.ReadAsync(db)).OfflineKitDays);
    }

    /// <summary>
    /// Le dossier d'un périmètre, lu avec les droits de qui le produit : les services En service du périmètre ou supportés par
    /// l'un de ses CI, leur plan de reconstruction (un CI d'un périmètre qu'il ne voit pas y reste masqué, CAR-08), le texte
    /// des procédures qu'il voit, les points de préparation que le périmètre tient ou suit — leurs mentions seulement pour
    /// qui gère le périmètre qui tient l'état.
    /// </summary>
    public static async Task<OfflineKitContent> BuildAsync(AppDbContext db, PerimeterScope scope, int perimeterId, DateTime today, DateTime now, string author)
    {
        var perimeter = await db.Perimeters.AsNoTracking().Where(p => p.Id == perimeterId).Select(p => p.Name).FirstAsync();
        var rows = await ReconstructionCapacity.RowsAsync(db, scope, [perimeterId], today);
        var ids = rows.Select(r => r.Id).ToList();
        var entities = await db.Services.AsNoTracking().Where(s => ids.Contains(s.Id)).OrderBy(s => s.Title).ToListAsync();
        // Un cycle de dépendances ne vide pas le plan : ses CI partagent une vague, signalée, et le reste du service suit. La
        // CMDB est lue une fois pour tous les services (#1014).
        var plans = entities.Zip(await Resilience.PlansAsync(db, scope, entities, groupCycles: true))
            .Select(x => (Service: x.First, Plan: x.Second)).ToList();

        var items = plans.SelectMany(p => p.Plan.Waves).SelectMany(w => w.Items).Where(i => !i.Hidden).ToList();
        var ciIds = items.Select(i => i.Id).Distinct().ToList();
        var owners = await db.ConfigurationItems.AsNoTracking().Where(c => ciIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.OwnerDisplayName);
        var procedureIds = items.Where(i => i.Procedure is { Hidden: false }).Select(i => i.Procedure!.Id).Distinct().ToList();

        var settings = await ContinuitySettings.ReadAsync(db);
        var holder = PreparationStates.Holder(perimeterId, settings);
        var withNotes = scope.ManagerOn(holder);
        var points = await PreparationStates.ReadAsync(db, holder, today, withNotes, scope);
        var holderName = holder == perimeterId ? perimeter : await db.Perimeters.AsNoTracking().Where(p => p.Id == holder).Select(p => p.Name).FirstAsync();
        var preparationIds = points.SelectMany(p => p.Articles).Where(a => a.Status == "Publié").Select(a => a.Id).Distinct().ToList();

        var wanted = procedureIds.Concat(preparationIds).Distinct().ToList();
        var articles = wanted.Count == 0 ? [] : await db.KnowledgeArticles.AsNoTracking().Where(a => wanted.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => new KitArticle(a.Reference, a.Title, a.Content));
        List<KitArticle> Texts(IEnumerable<int> which) => which.Where(articles.ContainsKey).Select(id => articles[id]).OrderBy(a => a.Reference).ToList();

        return new OfflineKitContent(perimeter, now, author, Reminder, PreparationPoints.Source, holderName, withNotes,
            plans.Select(p => new KitService(p.Service.Reference, p.Service.Title, p.Service.Criticality, p.Service.RtoHours, p.Service.RpoHours, p.Service.OwnerDisplayName,
                p.Plan.EstimatedHours, p.Plan.Cycle,
                p.Plan.Waves.SelectMany(w => w.Items.Select(i => new KitCi(w.Number, i.Reference, i.Title, i.CiType, i.RebuildHours, i.RecoverySite,
                    i.Procedure is { Hidden: false } proc ? proc.Reference : null, i.Hidden ? null : owners.GetValueOrDefault(i.Id), i.InCycle))).ToList())).ToList(),
            Texts(procedureIds),
            points.Select(p => new KitPoint(p.Reference, p.Theme, p.Title, p.Description, p.Origin, p.Effective, p.Reason, p.OwnerDisplayName,
                p.Articles.Where(a => !a.Hidden).Select(a => a.Reference).ToList(), p.Note)).ToList(),
            Texts(preparationIds));
    }

    /// <summary>L'archive : un LISEZ-MOI, puis des CSV ouverts tels quels par Excel et le texte des articles.</summary>
    public static byte[] Zip(OfflineKitContent kit, TimeZoneInfo zone)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            void Add(string name, byte[] bytes)
            {
                using var entry = zip.CreateEntry(name, CompressionLevel.Optimal).Open();
                entry.Write(bytes);
            }
            static byte[] Text(string text) => Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(text.ReplaceLineEndings("\r\n"))).ToArray();
            static string Safe(string reference) => string.Concat(reference.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));

            var produced = TimeZoneInfo.ConvertTimeFromUtc(kit.ProducedAt, zone).ToString("dd/MM/yyyy HH:mm", Fr);
            var s = kit.Source;
            Add("LISEZ-MOI.txt", Text($"""
                Dossier de reconstruction hors ligne — périmètre « {kit.Perimeter} »
                Produit le {produced} ({zone.Id}) par {kit.ProducedBy}, depuis Tafarina.

                {kit.Reminder}

                Contenu
                - services.csv : les services en service, leur criticité, leurs RTO et RPO cibles, leur responsable.
                - reconstruction/ : le plan de reconstruction de chaque service (vagues, CI, durées, procédures, sites de secours, propriétaires).
                - procedures/ : le texte des procédures reliées aux CI.
                - preparation.csv : les points de préparation, tenus sur « {kit.PreparationHolder} », leur état, leur responsable, leurs articles{(kit.NotesIncluded ? " et leurs mentions" : "")}.
                - preparation/ : le texte des articles reliés aux points de préparation.

                Points de préparation marqués « Guide de l'ANSSI » : {s.Publisher}, « {s.Title} », collection « {s.Collection} », {s.Version}, sous {s.Licence}.
                {s.Url}
                {s.Notice}

                """));

            var services = new StringBuilder().Line("Référence", "Service", "Criticité", "RTO cible (heures)", "RPO cible (heures)", "Responsable", "Durée estimée (heures)");
            foreach (var x in kit.Services)
                services.Line(CsvExport.Cell(x.Reference), CsvExport.Cell(x.Title), CsvExport.Cell(x.Criticality), x.RtoHours?.ToString(CultureInfo.InvariantCulture) ?? "",
                    x.RpoHours?.ToString(CultureInfo.InvariantCulture) ?? "", CsvExport.Cell(x.Owner), x.EstimatedHours is null ? "incomplète" : Hours(x.EstimatedHours));
            Add("services.csv", CsvExport.Bytes(services));

            foreach (var x in kit.Services)
            {
                var plan = new StringBuilder().Line("Plan de reconstruction", CsvExport.Cell(x.Reference), CsvExport.Cell(x.Title));
                if (x.Items.FirstOrDefault(i => i.InCycle) is { } cycle)
                    plan.Line($"Cycle de dépendances : ces CI partagent la vague {cycle.Wave}, sans ordre entre eux", CsvExport.Cell(string.Join(", ", x.Cycle)));
                plan.Line("Vague", "Référence", "CI", "Type", "Durée (heures)", "Procédure", "Site de secours", "Propriétaire");
                foreach (var i in x.Items)
                    plan.Line(i.Wave.ToString(CultureInfo.InvariantCulture), CsvExport.Cell(i.Reference), CsvExport.Cell(i.Title), CsvExport.Cell(i.CiType), Hours(i.RebuildHours),
                        CsvExport.Cell(i.Procedure), CsvExport.Cell(i.RecoverySite), CsvExport.Cell(i.Owner));
                Add($"reconstruction/{Safe(x.Reference)}.csv", CsvExport.Bytes(plan));
            }
            foreach (var a in kit.Procedures) Add($"procedures/{Safe(a.Reference)}.txt", Text($"{a.Reference} — {a.Title}\n\n{a.Content}\n"));

            var points = new StringBuilder().Line("Référence", "Thème", "Point", "Origine", "État", "Motif", "Responsable", "Articles", "Mention", "Description");
            foreach (var p in kit.Points)
                points.Line(CsvExport.Cell(p.Reference), CsvExport.Cell(p.Theme), CsvExport.Cell(p.Title), CsvExport.Cell(p.Origin), CsvExport.Cell(p.State), CsvExport.Cell(p.Reason),
                    CsvExport.Cell(p.Owner), CsvExport.Cell(string.Join(", ", p.Articles)), CsvExport.Cell(p.Note), CsvExport.Cell(p.Description));
            Add("preparation.csv", CsvExport.Bytes(points));
            foreach (var a in kit.PreparationArticles) Add($"preparation/{Safe(a.Reference)}.txt", Text($"{a.Reference} — {a.Title}\n\n{a.Content}\n"));
        }
        return stream.ToArray();
    }
}

/// <summary>
/// SCM-42 : le dossier de reconstruction hors ligne d'un périmètre, pour ses gestionnaires. Le produire le trace ; le
/// lire donne la date du dernier et son âge.
/// </summary>
[ApiController]
[Route("api/continuity/offline-kit")]
[Authorize(Policy = "User")]
public class OfflineKitController(AppDbContext db, PerimeterAccess access, OrganisationClock clock) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;

    private async Task<(PerimeterScope Scope, IActionResult? Refusal)> FieldAsync(int? perimeter)
    {
        var scope = await access.GetAsync();
        if (perimeter is not { } id) return (scope, BadRequest(new { message = "Nommer le périmètre du dossier (perimeter)." }));
        if (!await db.Perimeters.AnyAsync(p => p.Id == id && p.DeletedAt == null)) return (scope, NotFound());
        return (scope, scope.ManagerOn(id) ? null : Forbid());
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? perimeter)
    {
        var (_, refusal) = await FieldAsync(perimeter);
        if (refusal is not null) return refusal;
        return Ok(new { Last = await OfflineKit.AgeAsync(db, perimeter!.Value, clock.Today, clock.Zone), OfflineKit.Reminder });
    }

    /// <summary>Produit le dossier et le trace : l'archive (CSV et textes), ou son contenu à imprimer avec <c>?format=json</c>.</summary>
    [HttpPost]
    public async Task<IActionResult> Produce([FromQuery] int? perimeter, [FromQuery] string? format)
    {
        var (scope, refusal) = await FieldAsync(perimeter);
        if (refusal is not null) return refusal;
        var now = clock.UtcNow;
        var kit = await OfflineKit.BuildAsync(db, scope, perimeter!.Value, clock.Today, now, MyDisplay);
        db.OfflineKitExports.Add(new OfflineKitExport { PerimeterId = perimeter.Value, ProducedAt = now, ProducedBy = Me, ProducedByDisplayName = MyDisplay });
        await db.SaveChangesAsync();
        if (format == "json") return Ok(kit);
        return File(OfflineKit.Zip(kit, clock.Zone), "application/zip", $"tafarina-dossier-hors-ligne-{perimeter.Value}-{clock.Today:yyyy-MM-dd}.zip");
    }
}

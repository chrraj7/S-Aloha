using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Audit;
using Tafarina.Api.Core.Data;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// SCM-40 : un point de préparation, ce qui se prépare à froid pour reconstruire. Les 27 points embarqués reprennent la
/// structure du guide de l'ANSSI « Préparer la remédiation » — référence, thème, intitulé —, sans son texte ; l'organisation
/// rédige ses descriptions, ajoute, renomme et désactive des points. Un point ne se supprime pas : désactivé, il garde ses états.
/// </summary>
public class PreparationPoint
{
    public const string FromGuide = "Guide de l'ANSSI";
    public const string FromOrganisation = "Organisation";

    public int Id { get; set; }
    /// <summary>Ordre d'affichage : celui du guide, puis les points ajoutés.</summary>
    public int Position { get; set; }
    /// <summary>Référence : la sous-partie du guide pour un point embarqué, libre pour un point de l'organisation.</summary>
    [MaxLength(20)] public string Reference { get; set; } = "";
    [MaxLength(100)] public string Theme { get; set; } = "";
    [MaxLength(200)] public string Title { get; set; } = "";
    /// <summary>La description de l'organisation : ce qu'elle prépare, chez elle. Jamais le texte du guide.</summary>
    [MaxLength(2000)] public string Description { get; set; } = "";
    /// <summary>Guide de l'ANSSI tant que la référence, le thème et l'intitulé sont ceux du guide ; Organisation pour un point ajouté ou renommé.</summary>
    [MaxLength(20)] public string Origin { get; set; } = FromOrganisation;
    /// <summary>Sensible : sa preuve ne se publie pas, elle se dit par une mention lue des seuls gestionnaires (SCM-41).</summary>
    public bool Sensitive { get; set; }
    public bool Active { get; set; } = true;
}

/// <summary>La source des points embarqués, nommée partout où ils s'affichent (SCM-40).</summary>
public record PreparationSource(string Publisher, string Title, string Collection, string Version, string Licence, string Url, string Notice);

public record PreparationPointDto(int? Id, string? Reference, string? Theme, string? Title, string? Description, bool? Sensitive, bool? Active);
public record PreparationPointsDto(List<PreparationPointDto>? Points);
public record PreparationPointView(int Id, int Position, string Reference, string Theme, string Title, string Description, string Origin, bool Sensitive, bool Active)
{
    public static PreparationPointView From(PreparationPoint p) => new(p.Id, p.Position, p.Reference, p.Theme, p.Title, p.Description, p.Origin, p.Sensitive, p.Active);
}

public static class PreparationPoints
{
    public static readonly PreparationSource Source = new("ANSSI", "Préparer la remédiation", "Cyberattaques et remédiation", "version 1.0, janvier 2026",
        "Licence Ouverte / Open Licence 2.0 (Etalab)", "https://cyber.gouv.fr/piloter-la-remediation-dun-incident-cyber",
        "Références, thèmes et intitulés repris du guide, sans son texte. Cette reprise n'a aucun caractère officiel et n'engage pas l'ANSSI.");

    private const string Situation = "La situation", Plans = "Les plans", Communication = "Communication",
        Knowledge = "La connaissance du SI et des actifs métier", Coordination = "Les moyens de coordination dans la crise",
        External = "Les parties prenantes externes à l'organisation", Access = "Les moyens d'accès", Technical = "Les indispensables techniques",
        Human = "La dimension humaine";

    /// <summary>La structure embarquée : référence dans le guide, thème, intitulé, sensible par défaut.</summary>
    public static readonly (string Reference, string Theme, string Title, bool Sensitive)[] Catalog =
    [
        ("II.c", Situation, "Pilotage", false),
        ("II.d", Situation, "Moyens de supervision", false),
        ("III.a", Plans, "Plans de continuité et de reprise d'activité", false),
        ("III.b", Plans, "Plans de restauration de données", false),
        ("III.c", Plans, "Kits de continuité", false),
        ("IV.a", Communication, "Posture de discrétion", true),
        ("IV.b", Communication, "La communication avec l'écosystème de l'organisation", false),
        ("V.a", Knowledge, "Cartographies métiers", false),
        ("V.b", Knowledge, "Cartographies techniques", false),
        ("V.c", Knowledge, "Localisation", false),
        ("V.d", Knowledge, "Interconnexions et accès partenaires", false),
        ("VI.a", Coordination, "Moyens de communication", false),
        ("VI.b", Coordination, "Moyens de chiffrement", true),
        ("VI.c", Coordination, "Accès Internet", false),
        ("VI.d", Coordination, "Carnet d'adresses des intervenants de crise", false),
        ("VII.a", External, "Assurance", false),
        ("VII.b", External, "Prestataires", false),
        ("VII.c", External, "Contacts externes", false),
        ("VIII.a", Access, "Accès physiques", false),
        ("VIII.b", Access, "Accès logiques", true),
        ("VIII.c", Access, "Cas des identifiants « bris de glace »", true),
        ("IX.a", Technical, "Médias d'installation", false),
        ("IX.b", Technical, "Licences", false),
        ("IX.c", Technical, "Matériel informatique", false),
        ("X.a", Human, "Identification des acteurs", false),
        ("X.b", Human, "Préparation des ressources humaines", false),
        ("X.c", Human, "Logistique des personnes", false),
    ];

    /// <summary>Les points semés à la migration : identifiants 1 à 27, dans l'ordre du guide.</summary>
    public static IEnumerable<PreparationPoint> Seed() => Catalog.Select((c, i) => new PreparationPoint
    {
        Id = i + 1, Position = i + 1, Reference = c.Reference, Theme = c.Theme, Title = c.Title, Origin = PreparationPoint.FromGuide, Sensitive = c.Sensitive,
    });

    /// <summary>Un point porte la mention du guide tant que sa référence, son thème et son intitulé sont ceux du guide.</summary>
    public static string OriginOf(string reference, string theme, string title) =>
        Catalog.Any(c => c.Reference == reference && c.Theme == theme && c.Title == title) ? PreparationPoint.FromGuide : PreparationPoint.FromOrganisation;
}

/// <summary>SCM-40 : Réglages › Paramétrage › Continuité, le référentiel des points de préparation, tenu par l'Admin.</summary>
[ApiController]
[Route("api/settings/preparation-points")]
[Authorize(Policy = "Admin")]
public class PreparationPointsController(AppDbContext db) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;

    private async Task<object> ListAsync() => new
    {
        PreparationPoints.Source,
        Points = (await db.PreparationPoints.AsNoTracking().OrderBy(p => p.Position).ThenBy(p => p.Id).ToListAsync()).Select(PreparationPointView.From),
    };

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await ListAsync());

    /// <summary>
    /// Chaque point donné est modifié (avec son <c>id</c>) ou ajouté (sans) ; un champ absent ne change pas, un point absent
    /// de la liste non plus. Rien ne s'enregistre si un point est refusé. Chaque changement est au journal d'audit.
    /// </summary>
    [HttpPut]
    public async Task<IActionResult> Put(PreparationPointsDto dto)
    {
        if (dto.Points is not { Count: > 0 }) return BadRequest(new { message = "Donner au moins un point à ajouter ou à modifier." });
        var points = await db.PreparationPoints.ToListAsync();
        var position = points.Count == 0 ? 0 : points.Max(p => p.Position);
        var now = DateTime.UtcNow;
        foreach (var d in dto.Points)
        {
            var p = d.Id is { } id ? points.FirstOrDefault(x => x.Id == id) : null;
            if (d.Id is not null && p is null) return NotFound(new { message = $"Le point {d.Id} n'existe pas." });
            var creating = p is null;
            p ??= new PreparationPoint { Position = ++position };
            var before = (p.Reference, p.Theme, p.Title, p.Description, p.Sensitive, p.Active);
            (p.Reference, p.Theme, p.Title) = ((d.Reference ?? p.Reference).Trim(), (d.Theme ?? p.Theme).Trim(), (d.Title ?? p.Title).Trim());
            (p.Description, p.Sensitive, p.Active) = ((d.Description ?? p.Description).Trim(), d.Sensitive ?? p.Sensitive, d.Active ?? p.Active);
            if (p.Theme == "" || p.Title == "") return BadRequest(new { message = "Un point de préparation porte un thème et un intitulé." });
            if (Core.Records.Lengths.Check(p) is { } tooLong) return BadRequest(new { message = tooLong });
            p.Origin = PreparationPoints.OriginOf(p.Reference, p.Theme, p.Title);
            var name = p.Reference == "" ? p.Title : $"{p.Reference} {p.Title}";
            if (creating)
            {
                db.PreparationPoints.Add(p);
                points.Add(p);
                Audit(name, "point", null, p.Title, now);
                continue;
            }
            void Changed(string field, string old, string @new) { if (old != @new) Audit(name, field, old, @new, now); }
            Changed("reference", before.Reference, p.Reference);
            Changed("theme", before.Theme, p.Theme);
            Changed("title", before.Title, p.Title);
            Changed("description", before.Description, p.Description);
            Changed("sensitive", before.Sensitive ? "oui" : "non", p.Sensitive ? "oui" : "non");
            Changed("active", before.Active ? "oui" : "non", p.Active ? "oui" : "non");
        }
        await db.SaveChangesAsync();
        return Ok(await ListAsync());
    }

    private void Audit(string point, string field, string? old, string? @new, DateTime at) => db.AuditEntries.Add(new AuditEntry
    {
        EntityType = Core.Organisation.OrganisationController.AuditType, EntityId = 1, Reference = "Continuité", Action = AuditEntry.Modification,
        Field = $"preparationPoint.{field} ({(point.Length > 60 ? point[..60] : point)})", OldValue = Cut(old), NewValue = Cut(@new), Author = Me, AuthorDisplayName = MyDisplay, At = at,
    });

    private static string? Cut(string? v) => v is { Length: > 500 } ? v[..500] : v;
}

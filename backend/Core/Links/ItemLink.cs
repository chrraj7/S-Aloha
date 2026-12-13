using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Modules.ChangeEnablement;
using SAloha.Api.Modules.ComplianceAssessment;
using SAloha.Api.Modules.ContinualImprovement;
using SAloha.Api.Modules.IncidentManagement;
using SAloha.Api.Modules.KnowledgeManagement;
using SAloha.Api.Modules.ProblemManagement;
using SAloha.Api.Modules.ProjectManagement;
using SAloha.Api.Modules.ServiceConfigurationManagement;
using SAloha.Api.Modules.ServiceLevelManagement;
using SAloha.Api.Modules.ServiceRequestManagement;

namespace SAloha.Api.Core.Links;

/// <summary>
/// Link between two practice records (incident → problem, change → CI…). The modules do not know each other: the
/// link lives in the base and names each end by its type and identifier.
/// </summary>
public class ItemLink
{
    public int Id { get; set; }
    [MaxLength(20)] public string FromType { get; set; } = "";
    public int FromId { get; set; }
    [MaxLength(20)] public string ToType { get; set; } = "";
    public int ToId { get; set; }
    [MaxLength(100)] public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>End of a link, as displayed.</summary>
public class LinkTarget
{
    public int Id { get; set; }
    public string Reference { get; set; } = "";
    public string Title { get; set; } = "";
    public string Status { get; set; } = "";
    /// <summary>Perimeter of the record (PER-05).</summary>
    public int PerimeterId { get; set; }
    /// <summary>Shared reference data, readable by everyone (ADR-0014 D2: services, published articles).</summary>
    public bool Shared { get; set; }
}

/// <summary>
/// Registry of the linkable types: reference code and access to the records. With Core/Pilotage, the only place of
/// the base that knows the modules.
/// </summary>
public static class ItemLinks
{
    public record Kind(string Type, string Code, Func<AppDbContext, IQueryable<LinkTarget>> Query);

    private static IQueryable<LinkTarget> Of<T>(DbSet<T> set) where T : Records.Record =>
        set.Select(x => new LinkTarget { Id = x.Id, Reference = x.Reference, Title = x.Title, Status = x.Status, PerimeterId = x.PerimeterId });

    public static readonly Kind[] Kinds =
    [
        new("incident", "INC", db => Of(db.Incidents)),
        new("request", "REQ", db => Of(db.ServiceRequests)),
        new("problem", "PRB", db => Of(db.Problems)),
        new("change", "CHG", db => Of(db.Changes)),
        new("ci", "CI", db => Of(db.ConfigurationItems)),
        new("service", "SVC", db => db.Services.Select(x => new LinkTarget
            { Id = x.Id, Reference = x.Reference, Title = x.Title, Status = x.Status, PerimeterId = x.PerimeterId, Shared = true })),
        new("agreement", "SLA", db => Of(db.Agreements)),
        new("article", "KB", db => db.KnowledgeArticles.Select(x => new LinkTarget
            { Id = x.Id, Reference = x.Reference, Title = x.Title, Status = x.Status, PerimeterId = x.PerimeterId, Shared = x.Status == "Published" })),
        new("improvement", "AMI", db => Of(db.Improvements)),
        new("assessment", "EVA", db => Of(db.Assessments)),
        new("project", "PRJ", db => Of(db.Projects)),
        new("notification", "DRG", db => Of(db.RegulatoryNotifications)),
    ];

    public static Kind? ByType(string type) => Kinds.FirstOrDefault(k => k.Type == type);

    /// <summary>Base records of a type (comments, SOC-24); null for an unknown type.</summary>
    public static IQueryable<Records.Record>? Records(AppDbContext db, string type) => type switch
    {
        "incident" => db.Incidents,
        "request" => db.ServiceRequests,
        "problem" => db.Problems,
        "change" => db.Changes,
        "ci" => db.ConfigurationItems,
        "service" => db.Services,
        "agreement" => db.Agreements,
        "article" => db.KnowledgeArticles,
        "improvement" => db.Improvements,
        "assessment" => db.Assessments,
        "project" => db.Projects,
        "notification" => db.RegulatoryNotifications,
        _ => null
    };

    /// <summary>Type named by a reference XXX-YYYY-NNNN.</summary>
    public static Kind? ByReference(string reference)
    {
        var code = reference.Split('-')[0];
        return Kinds.FirstOrDefault(k => k.Code == code);
    }

    /// <summary>
    /// True if (type, id) is linked, one way or the other, to another record of the type <paramref name="otherType"/>
    /// (e.g. duplicate linked to the incident kept, INC-08, PRB-13).
    /// </summary>
    public static Task<bool> IsLinkedToAsync(AppDbContext db, string type, int id, string otherType) =>
        db.ItemLinks.AnyAsync(l =>
            (l.FromType == type && l.FromId == id && l.ToType == otherType && !(l.ToType == type && l.ToId == id)) ||
            (l.ToType == type && l.ToId == id && l.FromType == otherType && !(l.FromType == type && l.FromId == id)));

    /// <summary>Removes the links of a deleted record (to be saved by the caller).</summary>
    public static void RemoveFor(AppDbContext db, string type, int id) =>
        db.ItemLinks.RemoveRange(db.ItemLinks.Where(l =>
            (l.FromType == type && l.FromId == id) || (l.ToType == type && l.ToId == id)));
}

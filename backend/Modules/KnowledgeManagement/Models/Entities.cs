using System.ComponentModel.DataAnnotations;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.KnowledgeManagement;

/// <summary>
/// Knowledge article (ITIL, knowledge management): solution, procedure,
/// documented known error or FAQ. The description carries the summary.
/// </summary>
public class KnowledgeArticle : Record
{
    public static readonly string[] Statuses = ["Draft", "Published", "Archived"];
    /// <summary>Allowed transitions (SOC-05, § 4 of the practice); empty list: final status.</summary>
    public static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["Draft"] = ["Published", "Archived"],
        ["Published"] = ["Archived"],   // back to Draft: automatic, on editing (StatusAfterEdit)
        ["Archived"] = ["Draft"],
    };
    public static readonly string[] Types = ["Solution", "Procedure", "Known error", "FAQ"];

    [MaxLength(20)] public string ArticleType { get; set; } = "Solution";
    public string Content { get; set; } = "";
    [MaxLength(300)] public string Keywords { get; set; } = "";
    public DateTime? ReviewDate { get; set; }
    [MaxLength(200)] public string? PublishedBy { get; set; }
    public DateTime? PublishedAt { get; set; }
    /// <summary>KB-21: draft submitted for publication ("ready"), cleared on publication.</summary>
    public DateTime? SubmittedAt { get; set; }
    [MaxLength(200)] public string? SubmittedBy { get; set; }
    /// <summary>KB-17: last review confirmed by the owner or a manager.</summary>
    public DateTime? LastReviewedAt { get; set; }
    [MaxLength(200)] public string? LastReviewedBy { get; set; }
    /// <summary>KB-17: archiving requested at the review, waiting for a manager.</summary>
    public DateTime? ArchiveRequestedAt { get; set; }
    [MaxLength(200)] public string? ArchiveRequestedBy { get; set; }
    [MaxLength(500)] public string? ArchiveRequestReason { get; set; }
    /// <summary>KB-15: number of the published version, incremented at each publication (0: never published).</summary>
    public int Version { get; set; }
    /// <summary>KB-13: readers' feedback on the published version (one vote per user).</summary>
    public int HelpfulCount { get; set; }
    public int NotHelpfulCount { get; set; }

    /// <summary>KB-13: margin of "not helpful" over "helpful" from which the article is flagged.</summary>
    public const int UnhelpfulMargin = 3;
    /// <summary>KB-13: published article judged not very helpful, to be reviewed by its owner.</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool FlaggedUnhelpful => Status == "Published" && NotHelpfulCount - HelpfulCount >= UnhelpfulMargin;
}

/// <summary>KB-15: published version of an article (content, authors, publication), kept at each publication.</summary>
public class KnowledgeArticleVersion
{
    public int Id { get; set; }
    public int ArticleId { get; set; }
    public int Version { get; set; }
    [MaxLength(200)] public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    [MaxLength(20)] public string ArticleType { get; set; } = "";
    public string Content { get; set; } = "";
    /// <summary>Authors of the version (accounts), separated by commas.</summary>
    [MaxLength(1000)] public string Authors { get; set; } = "";
    [MaxLength(200)] public string PublishedBy { get; set; } = "";
    public DateTime PublishedAt { get; set; }
}

/// <summary>KB-13: a reader's vote ("helpful" or not) on the published version of an article.</summary>
public class KnowledgeFeedback
{
    public int Id { get; set; }
    public int ArticleId { get; set; }
    [MaxLength(200)] public string Username { get; set; } = "";
    public bool Helpful { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public record FeedbackDto(bool Helpful);

public record ReviewDto(DateTime? NextReviewDate);
public record ArchiveRequestDto(string? Reason);

public record KnowledgeArticleDto(string Title, string? Description, string? Status,
    string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    string? ArticleType, string? Content, string? Keywords, DateTime? ReviewDate, int? PerimeterId = null) : IRecordDto;

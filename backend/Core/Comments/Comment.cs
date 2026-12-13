using System.ComponentModel.DataAnnotations;

namespace SAloha.Api.Core.Comments;

/// <summary>
/// Comment on a practice record (SOC-24): public, or work note reserved to those who handle the
/// record. Names its record like a link: type and identifier (the modules do not know each other).
/// </summary>
public class Comment
{
    public const string Public = "Public";
    public const string WorkNote = "Note";
    public static readonly string[] Visibilities = [Public, WorkNote];
    public const int MaxBody = 4000;

    public int Id { get; set; }
    [MaxLength(20)] public string TargetType { get; set; } = "";
    public int TargetId { get; set; }
    [MaxLength(10)] public string Visibility { get; set; } = Public;
    [MaxLength(MaxBody)] public string Body { get; set; } = "";
    [MaxLength(100)] public string Author { get; set; } = "";
    [MaxLength(200)] public string AuthorDisplayName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public record CommentDto(string Type, int Id, string? Visibility, string Body);

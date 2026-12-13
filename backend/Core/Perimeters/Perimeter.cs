using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SAloha.Api.Core.Perimeters;

/// <summary>
/// Perimeter: a part of the organisation (department, site, entity) to which the records and the rights of the
/// managers and the agents are attached (docs/reference/perimeters.md, ADR-0014). Soft deletion (PER-01).
/// </summary>
public class Perimeter
{
    /// <summary>Takeover perimeter: it receives all the existing records (PER-10).</summary>
    public const int DefaultId = 1;
    public const string DefaultName = "Organisation";

    public int Id { get; set; }
    [MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(500)] public string Description { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(100)] public string CreatedBy { get; set; } = "";
    public DateTime? DeletedAt { get; set; }
    [MaxLength(100)] public string? DeletedBy { get; set; }
    /// <summary>CFG-61: sending interval of the perimeter's inventory agents, 1 to 168 hours.</summary>
    public int AgentIntervalHours { get; set; } = 24;
}

/// <summary>
/// Assignment of a user or an AD group to a perimeter, with the role Manager or User (PER-02). Never Admin: its
/// scope is global.
/// </summary>
public class PerimeterAssignment
{
    public static readonly string[] Roles = ["Manager", "User"];
    public static readonly string[] PrincipalTypes = ["User", "Group"];

    public int Id { get; set; }
    public int PerimeterId { get; set; }
    [JsonIgnore] public Perimeter? Perimeter { get; set; }
    [MaxLength(10)] public string PrincipalType { get; set; } = "User";     // User | Group
    [MaxLength(200)] public string PrincipalId { get; set; } = "";          // sAMAccountName or CN of the group
    [MaxLength(250)] public string PrincipalDisplayName { get; set; } = "";
    [MaxLength(10)] public string Role { get; set; } = "User";              // Manager | User
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(100)] public string CreatedBy { get; set; } = "";
}

/// <summary>Record attached to a perimeter (PER-04).</summary>
public interface IHasPerimeter
{
    int PerimeterId { get; set; }
}

public record PerimeterDto(string Name, string? Description);
public record AssignmentDto(string PrincipalType, string PrincipalId, string? PrincipalDisplayName, string Role);

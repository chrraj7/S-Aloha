namespace SAloha.Api.Core.Perimeters;

// API responses (A2, ADR-0016): explicit DTOs, field names unchanged for the frontend.
// A field added to an entity is only exposed by adding it here.

public record PerimeterView(
    int Id,
    string? Name,
    string? Description,
    DateTime CreatedAt,
    string? CreatedBy,
    DateTime? DeletedAt,
    string? DeletedBy)
{
    public static PerimeterView From(Perimeter e) => new(
        e.Id,
        e.Name,
        e.Description,
        e.CreatedAt,
        e.CreatedBy,
        e.DeletedAt,
        e.DeletedBy);
}

public record PerimeterAssignmentView(
    int Id,
    int PerimeterId,
    string? PrincipalType,
    string? PrincipalId,
    string? PrincipalDisplayName,
    string? Role,
    DateTime CreatedAt,
    string? CreatedBy)
{
    public static PerimeterAssignmentView From(PerimeterAssignment e) => new(
        e.Id,
        e.PerimeterId,
        e.PrincipalType,
        e.PrincipalId,
        e.PrincipalDisplayName,
        e.Role,
        e.CreatedAt,
        e.CreatedBy);
}

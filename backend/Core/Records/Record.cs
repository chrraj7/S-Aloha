using System.ComponentModel.DataAnnotations;
using System.Reflection;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Core.Records;

/// <summary>
/// Common base of the practice records (incident, request, change, CI…): reference, title, status, AD owner and
/// traceability. Unmapped class: each practice has its own table.
/// </summary>
public abstract class Record : IHasReference, IHasPerimeter
{
    public int Id { get; set; }
    /// <summary>Perimeter of the record (PER-04); "Organisation" by default (PER-10).</summary>
    public int PerimeterId { get; set; } = Perimeter.DefaultId;
    [MaxLength(20)] public string Reference { get; set; } = "";
    [MaxLength(200)] public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    [MaxLength(30)] public string Status { get; set; } = "";
    // Owner (assignee, owner…): user or AD group.
    [MaxLength(10)] public string? OwnerType { get; set; }          // User | Group
    [MaxLength(200)] public string? OwnerId { get; set; }           // sAMAccountName or name of the group
    [MaxLength(250)] public string? OwnerDisplayName { get; set; }
    [MaxLength(100)] public string CreatedBy { get; set; } = "";
    [MaxLength(200)] public string CreatedByDisplayName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Common fields of the creation and update DTOs.</summary>
public interface IRecordDto
{
    string Title { get; }
    string? Description { get; }
    string? Status { get; }
    string? OwnerType { get; }
    string? OwnerId { get; }
    string? OwnerDisplayName { get; }
    /// <summary>Chosen perimeter (PER-04); null: the user's if they only have one, or unchanged.</summary>
    int? PerimeterId { get; }
}

/// <summary>Check of the closed values (statuses, types…): error message or null.</summary>
public static class Allowed
{
    public static string? Check(string label, string? value, IReadOnlyCollection<string> allowed, bool optional = false) =>
        (optional && string.IsNullOrEmpty(value)) || (value is not null && allowed.Contains(value))
            ? null
            : $"Invalid value for {label}: “{value}”. Allowed values: {string.Join(", ", allowed)}.";
}

/// <summary>
/// The date columns are <c>timestamptz</c>: Npgsql refuses a date without a time zone. A date received without a time
/// zone ("2026-10-12") is read as UTC.
/// </summary>
public static class Dates
{
    public static DateTime? Utc(DateTime? d) => d?.Kind switch
    {
        null => null,
        DateTimeKind.Utc => d,
        DateTimeKind.Local => d.Value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(d.Value, DateTimeKind.Utc)
    };

    /// <summary>Date shifted by <paramref name="businessDays"/> working days (Saturday and Sunday excluded).</summary>
    public static DateTime AddBusinessDays(DateTime start, int businessDays)
    {
        var cur = start;
        while (businessDays > 0)
        {
            cur = cur.AddDays(1);
            if (cur.DayOfWeek != DayOfWeek.Saturday && cur.DayOfWeek != DayOfWeek.Sunday)
                businessDays--;
        }
        return cur;
    }
}

/// <summary>
/// Maximum lengths ([MaxLength]) checked before saving: without this, PostgreSQL refuses the row and the client
/// receives a 500 without a reason.
/// </summary>
public static class Lengths
{
    public static string? Check(object entity)
    {
        foreach (var prop in entity.GetType().GetProperties())
        {
            var max = prop.GetCustomAttribute<MaxLengthAttribute>()?.Length;
            if (max is null || prop.PropertyType != typeof(string)) continue;
            if (prop.GetValue(entity) is string v && v.Length > max)
                return $"The field “{char.ToLowerInvariant(prop.Name[0])}{prop.Name[1..]}” exceeds {max} characters ({v.Length}).";
        }
        return null;
    }
}

/// <summary>
/// Constrained transitions (SOC-05): the graph of a practice lists, for each status, the statuses reachable; a status
/// without a successor is final.
/// </summary>
public static class StatusGraph
{
    public static string? Check(IReadOnlyDictionary<string, string[]> graph, string from, string to)
    {
        if (from == to || (graph.TryGetValue(from, out var next) && next.Contains(to))) return null;
        var allowed = graph.GetValueOrDefault(from, []);
        return $"Transition from “{from}” to “{to}” not allowed. " + (allowed.Length == 0
            ? $"“{from}” is a final status."
            : $"From “{from}”: {string.Join(", ", allowed.Select(s => $"“{s}”"))}.");
    }

    /// <summary>Unconstrained graph: each status leads to all the others (SOC-04).</summary>
    public static Dictionary<string, string[]> Free(string[] statuses) =>
        statuses.ToDictionary(s => s, s => statuses.Where(o => o != s).ToArray());
}
